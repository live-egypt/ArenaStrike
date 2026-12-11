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

def ws_handshake(sock, origin=None, expected_status=101):
    key = base64.b64encode(os.urandom(16)).decode()
    origin_header = f"Origin: {origin}\r\n" if origin is not None else ""
    req = (
        f"GET /ws HTTP/1.1\r\n"
        f"Host: {HOST}:{PORT}\r\n"
        f"Upgrade: websocket\r\n"
        f"Connection: Upgrade\r\n"
        f"Sec-WebSocket-Key: {key}\r\n"
        f"Sec-WebSocket-Version: 13\r\n"
        f"{origin_header}\r\n"
    )
    sock.sendall(req.encode())
    resp = b""
    sock.settimeout(5)
    while b"\r\n\r\n" not in resp:
        chunk = sock.recv(4096)
        if not chunk:
            fail("WebSocket handshake: connection closed")
        resp += chunk
    status_line = resp.split(b"\r\n", 1)[0]
    parts = status_line.split()
    status = int(parts[1]) if len(parts) > 1 else 0
    if status != expected_status:
        fail(f"WebSocket handshake expected HTTP {expected_status}, got: {resp[:200]}")
    if expected_status == 101:
        print("SMOKE: WebSocket handshake ok")
    else:
        print(f"SMOKE: WebSocket Origin rejection ok (HTTP {status})")

def check_origin_policy():
    denied = socket.create_connection((HOST, PORT), timeout=5)
    try:
        ws_handshake(denied, origin="https://evil.example", expected_status=403)
    finally:
        denied.close()

    # Origin is a serialized origin tuple, not a general URI. Reject
    # credentials, fragments and queries before the WebSocket upgrade.
    for malformed_origin in (
        "https://user:pass@allowed.example",
        "https://allowed.example#fragment",
        "https://allowed.example?query=1",
        "",
        "   ",
    ):
        malformed = socket.create_connection((HOST, PORT), timeout=5)
        try:
            ws_handshake(malformed, origin=malformed_origin, expected_status=403)
        finally:
            malformed.close()

    allowed = socket.create_connection((HOST, PORT), timeout=5)
    try:
        ws_handshake(allowed, origin="https://allowed.example", expected_status=101)
    finally:
        allowed.close()

    native = socket.create_connection((HOST, PORT), timeout=5)
    try:
        ws_handshake(native, expected_status=101)
    finally:
        native.close()
    print("SMOKE: allowed browser origin and native no-Origin policy ok")

def ws_send(sock, text):
    data = text.encode()
    # FIN + text opcode 0x81, masked, len < 126
    frame = bytearray([0x81, 0x80 | len(data)])
    mask = os.urandom(4)
    frame += mask
    masked = bytes(b ^ mask[i % 4] for i, b in enumerate(data))
    frame += masked
    sock.sendall(bytes(frame))

def ws_recv(sock, timeout=5):
    sock.settimeout(timeout)
    hdr = sock.recv(2)
    if len(hdr) < 2:
        fail("WebSocket recv: connection closed")
    b1, b2 = hdr[0], hdr[1]
    opcode = b1 & 0x0F
    length = b2 & 0x7F
    if length == 126:
        length = struct.unpack(">H", sock.recv(2))[0]
    elif length == 127:
        length = struct.unpack(">Q", sock.recv(8))[0]
    # Server frames are not masked.
    payload = b""
    while len(payload) < length:
        chunk = sock.recv(length - len(payload))
        if not chunk:
            fail("WebSocket recv: connection closed mid-frame")
        payload += chunk
    if opcode == 8:
        fail("WebSocket: server closed the connection")
    return payload.decode()

def get_info():
    conn = http.client.HTTPConnection(HOST, PORT, timeout=5)
    conn.request("GET", "/api/info")
    response = conn.getresponse()
    info = json.loads(response.read().decode())
    conn.close()
    return info

def main():
    check_http()
    check_origin_policy()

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
