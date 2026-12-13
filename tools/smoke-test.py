#!/usr/bin/env python3
"""Live smoke test: speak the real wire protocol to a running server.

No third-party packages: stdlib only (socket, base64, hashlib, json).
Steps:
  1. GET /health -> 200, GET /api/info -> JSON with protocol 1.
  2. WebSocket handshake to /ws, send hello, expect welcome with an id.
  3. Send an input, expect a snapshot (type snap) within 5 s.
  4. Send ping, expect pong with the same tick.
Exit 0 on success, 1 on any failure.
"""
import base64
import hashlib
import http.client
import json
import os
import socket
import struct
import sys
import time

HOST = os.environ.get("SMOKE_HOST", "localhost")
PORT = int(os.environ.get("SMOKE_PORT", "8080"))

def fail(msg):
    print(f"SMOKE FAIL: {msg}")
    sys.exit(1)

def check_http():
    conn = http.client.HTTPConnection(HOST, PORT, timeout=5)
    conn.request("GET", "/health")
    r = conn.getresponse()
    body = r.read()
    if r.status != 200:
        fail(f"/health returned {r.status}")
    conn.request("GET", "/api/info")
    r = conn.getresponse()
    info = json.loads(r.read().decode())
    if info.get("protocol") != 1:
        fail(f"/api/info protocol != 1: {info}")
    print(f"SMOKE: /health ok, /api/info ok: {info}")
    conn.close()

def ws_handshake(sock):
    key = base64.b64encode(os.urandom(16)).decode()
    req = (
        f"GET /ws HTTP/1.1\r\n"
        f"Host: {HOST}:{PORT}\r\n"
        f"Upgrade: websocket\r\n"
        f"Connection: Upgrade\r\n"
        f"Sec-WebSocket-Key: {key}\r\n"
        f"Sec-WebSocket-Version: 13\r\n\r\n"
    )
    sock.sendall(req.encode())
    resp = b""
    sock.settimeout(5)
    while b"\r\n\r\n" not in resp:
        chunk = sock.recv(4096)
        if not chunk:
            fail("WebSocket handshake: connection closed")
        resp += chunk
    if b"101" not in resp.split(b"\r\n")[0]:
        fail(f"WebSocket handshake failed: {resp[:200]}")
    print("SMOKE: WebSocket handshake ok")

def ws_send_frame(sock, opcode, payload, fin=True):
    """Send one masked client frame; used for text, continuation, binary and close probes."""
    payload = bytes(payload)
    first = (0x80 if fin else 0) | opcode
    length = len(payload)
    if length < 126:
        header = bytes([first, 0x80 | length])
    elif length <= 0xFFFF:
        header = bytes([first, 0x80 | 126]) + struct.pack(">H", length)
    else:
        header = bytes([first, 0x80 | 127]) + struct.pack(">Q", length)
    mask = os.urandom(4)
    masked = bytes(value ^ mask[i % 4] for i, value in enumerate(payload))
    sock.sendall(header + mask + masked)

def ws_send(sock, text):
    ws_send_frame(sock, 0x1, text.encode("utf-8"))

def recv_exact(sock, length):
    data = bytearray()
    while len(data) < length:
        chunk = sock.recv(length - len(data))
        if not chunk:
            raise EOFError("WebSocket peer closed during frame")
        data.extend(chunk)
    return bytes(data)

def ws_recv_frame(sock, timeout=5):
    sock.settimeout(timeout)
    b1, b2 = recv_exact(sock, 2)
    opcode = b1 & 0x0F
    length = b2 & 0x7F
    if length == 126:
        length = struct.unpack(">H", recv_exact(sock, 2))[0]
    elif length == 127:
        length = struct.unpack(">Q", recv_exact(sock, 8))[0]
    mask = recv_exact(sock, 4) if b2 & 0x80 else None
    payload = recv_exact(sock, length)
    if mask is not None:
        payload = bytes(value ^ mask[i % 4] for i, value in enumerate(payload))
    return opcode, payload

def ws_expect_close(sock, label):
    # A joined client may already have queued world snapshots when it starts
    # closing. Those text frames are valid in-flight data, not a failed
    # handshake; consume them until the server's close response arrives.
    deadline = time.monotonic() + 3
    while True:
        remaining = deadline - time.monotonic()
        if remaining <= 0:
            fail(f"{label}: timed out waiting for close frame")
        try:
            opcode, payload = ws_recv_frame(sock, timeout=remaining)
        except (EOFError, ConnectionResetError, socket.timeout) as exc:
            fail(f"{label}: connection ended or timed out before close frame: {exc}")
        if opcode == 0x8:
            return
        if opcode == 0x1:
            try:
                payload.decode("utf-8")
            except UnicodeDecodeError as exc:
                fail(f"{label}: server sent invalid UTF-8 before close: {exc}")
            continue
        fail(f"{label}: expected text data or close frame, got opcode {opcode}")

def ws_expect_rejected(sock, label, allow_text_before_close=False):
    # RFC 6455 implementations may send a close frame or abort an invalid
    # message. A joined client can also have valid snapshots already queued;
    # drain those only for probes that joined before sending the invalid frame.
    deadline = time.monotonic() + 3
    while True:
        remaining = deadline - time.monotonic()
        if remaining <= 0:
            fail(f"{label}: timed out waiting for rejection")
        try:
            opcode, payload = ws_recv_frame(sock, timeout=remaining)
        except (EOFError, ConnectionResetError):
            return
        if opcode == 0x8:
            return
        if allow_text_before_close and opcode == 0x1:
            try:
                payload.decode("utf-8")
            except UnicodeDecodeError as exc:
                fail(f"{label}: server sent invalid UTF-8 before close: {exc}")
            continue
        fail(f"{label}: expected connection rejection, got opcode {opcode}")

def ws_close(sock):
    ws_send_frame(sock, 0x8, struct.pack(">H", 1000))
    ws_expect_close(sock, "close handshake")

def ws_recv(sock, timeout=5):
    try:
        opcode, payload = ws_recv_frame(sock, timeout)
    except (EOFError, ConnectionResetError) as exc:
        fail(f"WebSocket recv: connection closed: {exc}")
    if opcode == 8:
        fail("WebSocket: server closed the connection")
    if opcode != 1:
        fail(f"WebSocket: expected text frame, got opcode {opcode}")
    try:
        return payload.decode("utf-8")
    except UnicodeDecodeError as exc:
        fail(f"WebSocket server sent invalid UTF-8: {exc}")

def check_protocol_frames():
    # A text JSON message fragmented across a text frame and continuation
    # frame must be reassembled before UTF-8 and protocol decoding.
    fragmented = socket.create_connection((HOST, PORT), timeout=5)
    try:
        ws_handshake(fragmented)
        hello = json.dumps({"v": 1, "type": "hello", "name": "Fragmented"}).encode("utf-8")
        split = len(hello) // 2
        ws_send_frame(fragmented, 0x1, hello[:split], fin=False)
        ws_send_frame(fragmented, 0x0, hello[split:], fin=True)
        welcome = json.loads(ws_recv(fragmented))
        if welcome.get("type") != "welcome":
            fail(f"Fragmented hello did not produce welcome: {welcome}")
        ws_close(fragmented)
    finally:
        fragmented.close()
    time.sleep(0.25)
    if get_info().get("players", 0) != 0:
        fail(f"Fragmented-frame client left a ghost player: {get_info()}")
    print("SMOKE: fragmented text hello is reassembled and disconnect is clean")

    # Invalid UTF-8 in a text message and binary frames are protocol violations.
    for label, opcode, payload in (
        ("invalid UTF-8", 0x1, b"\xff"),
        ("binary frame", 0x2, b'{"v":1,"type":"hello","name":"Binary"}'),
    ):
        probe = socket.create_connection((HOST, PORT), timeout=5)
        try:
            ws_handshake(probe)
            ws_send_frame(probe, opcode, payload)
            ws_expect_rejected(probe, label)
        finally:
            probe.close()
        print(f"SMOKE: {label} frame is rejected")


def check_oversized_messages():
    # The server's hello and input limits are both 256 bytes. Exercise the
    # real receive loop with both a single oversized frame and a fragmented
    # message whose cumulative size crosses the limit.
    oversized_hello = (
        b'{"v":1,"type":"hello","name":"'
        + b"A" * 320
        + b'"}'
    )
    probes = (
        ("oversized single-frame hello", False),
        ("oversized fragmented hello", True),
    )
    for label, fragmented in probes:
        probe = socket.create_connection((HOST, PORT), timeout=5)
        try:
            ws_handshake(probe)
            if fragmented:
                split = 128
                ws_send_frame(probe, 0x1, oversized_hello[:split], fin=False)
                ws_send_frame(probe, 0x0, oversized_hello[split:], fin=True)
            else:
                ws_send_frame(probe, 0x1, oversized_hello)
            ws_expect_rejected(probe, label)
        finally:
            probe.close()
        time.sleep(0.25)
        if get_info().get("players", 0) != 0:
            fail(f"{label}: rejected message left a player behind: {get_info()}")
        print(f"SMOKE: {label} is rejected without creating a player")

    # Join once, then exceed the input-message cap using trailing JSON
    # whitespace. The server must enforce the byte limit before parsing.
    probe = socket.create_connection((HOST, PORT), timeout=5)
    try:
        ws_handshake(probe)
        ws_send(probe, json.dumps({"v": 1, "type": "hello", "name": "OversizeInput"}))
        welcome = json.loads(ws_recv(probe))
        if welcome.get("type") != "welcome":
            fail(f"oversized input setup did not join: {welcome}")
        input_message = json.dumps({
            "v": 1, "type": "input", "t": welcome.get("t", 0) + 1,
            "x": 0, "y": 0, "f": 0,
        }) + (" " * 300)
        if len(input_message.encode("utf-8")) <= 256:
            fail("oversized input fixture did not exceed 256 bytes")
        ws_send(probe, input_message)
        ws_expect_rejected(probe, "oversized input", allow_text_before_close=True)
    finally:
        probe.close()
    time.sleep(0.25)
    if get_info().get("players", 0) != 0:
        fail(f"oversized input: disconnect left a player behind: {get_info()}")
    print("SMOKE: oversized input is rejected and disconnect cleans up the player")


def get_info():
    conn = http.client.HTTPConnection(HOST, PORT, timeout=5)
    conn.request("GET", "/api/info")
    response = conn.getresponse()
    info = json.loads(response.read().decode())
    conn.close()
    return info

def main():
    check_http()
    check_protocol_frames()
    check_oversized_messages()

    # A socket that has not completed hello must not receive world snapshots.
    unjoined_sock = socket.create_connection((HOST, PORT), timeout=5)
    try:
        ws_handshake(unjoined_sock)
        unjoined_sock.settimeout(0.25)
        try:
            unexpected = unjoined_sock.recv(1024)
            if unexpected:
                fail(f"Unjoined socket received data before hello: {unexpected[:80]}")
        except socket.timeout:
            print("SMOKE: unjoined socket receives no snapshots")
    finally:
        unjoined_sock.close()

    # Disconnect immediately after hello to exercise the pending-join race.
    pending_sock = socket.create_connection((HOST, PORT), timeout=5)
    try:
        ws_handshake(pending_sock)
        ws_send(pending_sock, json.dumps({"v": 1, "type": "hello", "name": "PendingClose"}))
    finally:
        pending_sock.close()
    time.sleep(0.25)
    if get_info().get("players", 0) != 0:
        fail(f"Disconnected pending join left a ghost player: {get_info()}")
    print("SMOKE: pending-join disconnect leaves no ghost player")

    sock = socket.create_connection((HOST, PORT), timeout=5)
    try:
        ws_handshake(sock)
        hello = json.dumps({"v": 1, "type": "hello", "name": "SmokeTest"})
        ws_send(sock, hello)
        ws_send(sock, hello)  # A duplicate hello must not create a second player.
        welcome = json.loads(ws_recv(sock))
        if welcome.get("type") != "welcome" or "id" not in welcome:
            fail(f"Expected welcome, got: {welcome}")
        print(f"SMOKE: welcome ok: {welcome}")
        time.sleep(0.15)
        if get_info().get("humans") != 1:
            fail(f"Repeated hello created more than one human player: {get_info()}")
        print("SMOKE: repeated hello creates exactly one player")
        ws_send(sock, json.dumps({"v": 1, "type": "input", "t": welcome.get("t", 0) + 1, "x": 1, "y": 0, "f": 1}))
        deadline = time.time() + 5
        got_snap = False
        while time.time() < deadline:
            msg = json.loads(ws_recv(sock, timeout=5))
            if msg.get("type") == "snap":
                got_snap = True
                print(f"SMOKE: snapshot ok: tick={msg.get('t')} players={len(msg.get('p', []))}")
                break
        if not got_snap:
            fail("No snapshot within 5 s")
        ws_send(sock, json.dumps({"v": 1, "type": "ping", "t": 12345}))
        deadline = time.time() + 5
        got_pong = False
        while time.time() < deadline:
            msg = json.loads(ws_recv(sock, timeout=5))
            if msg.get("type") == "pong" and msg.get("t") == 12345:
                got_pong = True
                print("SMOKE: pong ok")
                break
        if not got_pong:
            fail("No pong within 5 s")
    finally:
        sock.close()
    # Verify invalid hello name is rejected (connection closed)
    bad_sock = socket.create_connection((HOST, PORT), timeout=5)
    try:
        ws_handshake(bad_sock)
        ws_send(bad_sock, json.dumps({"v": 1, "type": "hello", "name": "bad name!"}))
        bad_sock.settimeout(3)
        data = bad_sock.recv(1024)
        if data and not (data[0] & 0x0F == 8):
            fail(f"Expected close on bad name, got: {data}")
        print("SMOKE: bad-name rejection ok")
    finally:
        bad_sock.close()

    # Verify rate limit (>60 inputs/sec) disconnects flooder
    flood_sock = socket.create_connection((HOST, PORT), timeout=5)
    try:
        ws_handshake(flood_sock)
        ws_send(flood_sock, json.dumps({"v": 1, "type": "hello", "name": "FloodCheck"}))
        w = json.loads(ws_recv(flood_sock))
        base_t = w.get("t", 0) + 1
        for k in range(70):
            ws_send(flood_sock, json.dumps({"v": 1, "type": "input", "t": base_t + k, "x": 1, "y": 0, "f": 0}))
        flood_sock.settimeout(3)
        closed = False
        try:
            while True:
                pkt = flood_sock.recv(1024)
                if not pkt or (pkt[0] & 0x0F == 8):
                    closed = True
                    break
        except (ConnectionResetError, BrokenPipeError, socket.timeout):
            closed = True
        if not closed:
            fail("Expected flooder connection to be closed")
        print("SMOKE: rate-limit enforcement ok")
    finally:
        flood_sock.close()

    print("SMOKE: all checks passed")

if __name__ == "__main__":
    main()
