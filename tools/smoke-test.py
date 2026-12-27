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

def ws_encode_text_frame(text):
    data = text.encode()
    if len(data) >= 126:
        fail(f"Smoke text frame unexpectedly exceeds short-frame limit: {len(data)}")
    # FIN + text opcode 0x81, masked, len < 126
    frame = bytearray([0x81, 0x80 | len(data)])
    mask = os.urandom(4)
    frame += mask
    frame += bytes(value ^ mask[index % 4] for index, value in enumerate(data))
    return bytes(frame)

def ws_send(sock, text):
    sock.sendall(ws_encode_text_frame(text))

def ws_send_control(sock, opcode, payload=b""):
    if opcode < 8 or opcode > 10 or len(payload) > 125:
        fail(f"Invalid WebSocket control frame: opcode={opcode}, length={len(payload)}")
    frame = bytearray([0x80 | opcode, 0x80 | len(payload)])
    mask = os.urandom(4)
    frame += mask
    frame += bytes(value ^ mask[index % 4] for index, value in enumerate(payload))
    sock.sendall(bytes(frame))

def recv_exact(sock, size):
    data = bytearray()
    while len(data) < size:
        chunk = sock.recv(size - len(data))
        if not chunk:
            return None
        data.extend(chunk)
    return bytes(data)

def ws_recv(sock, timeout=5):
    sock.settimeout(timeout)
    hdr = recv_exact(sock, 2)
    if hdr is None:
        fail("WebSocket recv: connection closed")
    b1, b2 = hdr[0], hdr[1]
    opcode = b1 & 0x0F
    length = b2 & 0x7F
    if length == 126:
        ext = recv_exact(sock, 2)
        if ext is None:
            fail("WebSocket recv: connection closed in extended length")
        length = struct.unpack(">H", ext)[0]
    elif length == 127:
        ext = recv_exact(sock, 8)
        if ext is None:
            fail("WebSocket recv: connection closed in extended length")
        length = struct.unpack(">Q", ext)[0]
    # Server frames are not masked.
    payload = recv_exact(sock, length)
    if payload is None:
        fail("WebSocket recv: connection closed mid-frame")
    if opcode == 8:
        fail("WebSocket: server closed the connection")
    return payload.decode()

def raw_ws_recv(sock, timeout=5):
    """Return (opcode, payload) or None on timeout/reset. Tolerates close frames."""
    sock.settimeout(timeout)
    try:
        hdr = recv_exact(sock, 2)
    except (socket.timeout, ConnectionResetError, OSError):
        return None
    if hdr is None:
        return None
    b1, b2 = hdr[0], hdr[1]
    opcode = b1 & 0x0F
    length = b2 & 0x7F
    try:
        if length == 126:
            ext = recv_exact(sock, 2)
            if ext is None:
                return None
            length = struct.unpack(">H", ext)[0]
        elif length == 127:
            ext = recv_exact(sock, 8)
            if ext is None:
                return None
            length = struct.unpack(">Q", ext)[0]
        payload = recv_exact(sock, length)
    except (socket.timeout, ConnectionResetError, OSError):
        return None
    if payload is None:
        return None
    return (opcode, payload)

def ws_ack_server_close(sock, timeout=5):
    deadline = time.monotonic() + timeout
    while time.monotonic() < deadline:
        pkt = raw_ws_recv(sock, timeout=max(0.1, deadline - time.monotonic()))
        if pkt is None:
            return False
        opcode, payload = pkt
        if opcode == 8:
            ws_send_control(sock, 8, payload)
            return True
    return False

def ws_close_gracefully(sock, timeout=5):
    """Initiate a client close and acknowledge the server's close response."""
    try:
        ws_send_control(sock, 8)
    except (OSError, socket.timeout):
        return False
    return ws_ack_server_close(sock, timeout)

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
    # Exercise monotonic PlayerIds beyond the concurrent-player slot limit.
    # Wait for the arena to become idle after each disconnect so bot cleanup
    # and the next PlayerId allocation are deterministic.
    for churn_index in range(20):
        churn_sock = socket.create_connection((HOST, PORT), timeout=5)
        try:
            ws_handshake(churn_sock)
            ws_send(churn_sock, json.dumps({
                "v": 1, "type": "hello", "name": f"Churn{churn_index}"
            }))
            churn_welcome = json.loads(ws_recv(churn_sock))
            if churn_welcome.get("type") != "welcome":
                fail(f"Player churn {churn_index}: expected welcome, got {churn_welcome}")
        finally:
            if not ws_close_gracefully(churn_sock):
                print(f"SMOKE WARNING: churn cycle {churn_index} close handshake was not acknowledged")
            churn_sock.close()

        idle_deadline = time.time() + 5
        while time.time() < idle_deadline:
            if get_info().get("players", 0) == 0:
                break
            time.sleep(0.05)
        if get_info().get("players", 0) != 0:
            fail(f"Player churn {churn_index}: server did not return to idle: {get_info()}")

    high_id_sock = socket.create_connection((HOST, PORT), timeout=5)
    try:
        ws_handshake(high_id_sock)
        ws_send(high_id_sock, json.dumps({
            "v": 1, "type": "hello", "name": "HighPlayerId"
        }))
        high_id_welcome = json.loads(ws_recv(high_id_sock))
        high_player_id = high_id_welcome.get("id", 0)
        if high_id_welcome.get("type") != "welcome" or high_player_id <= 16:
            fail(f"Expected monotonic PlayerId above MaxPlayers after churn, got {high_id_welcome}")

        baseline_player = None
        last_snapshot_tick = -1
        baseline_deadline = time.time() + 5
        while time.time() < baseline_deadline:
            msg = json.loads(ws_recv(high_id_sock, timeout=5))
            if msg.get("type") != "snap":
                continue
            last_snapshot_tick = msg.get("t", last_snapshot_tick)
            baseline_player = next(
                (player for player in msg.get("p", []) if player.get("i") == high_player_id),
                None,
            )
            if baseline_player is not None:
                break
        if baseline_player is None:
            fail(f"High PlayerId {high_player_id} was not present in authoritative snapshots")

        initial_position = (baseline_player.get("x"), baseline_player.get("y"))
        moved_player = None
        directions = [
            (1, 0), (-1, 0), (0, 1), (0, -1),
            (1, 1), (1, -1), (-1, 1), (-1, -1),
        ]
        for move_x, move_y in directions:
            direction_deadline = time.time() + 0.6
            while time.time() < direction_deadline:
                ws_send(high_id_sock, json.dumps({
                    "v": 1, "type": "input",
                    "t": last_snapshot_tick + 1,
                    "x": move_x, "y": move_y, "f": 0
                }))
                try:
                    msg = json.loads(ws_recv(
                        high_id_sock,
                        timeout=max(0.1, direction_deadline - time.time()),
                    ))
                except socket.timeout:
                    break
                if msg.get("type") != "snap":
                    continue
                last_snapshot_tick = max(last_snapshot_tick, msg.get("t", last_snapshot_tick))
                player = next(
                    (item for item in msg.get("p", []) if item.get("i") == high_player_id),
                    None,
                )
                if player is None:
                    fail(f"High PlayerId {high_player_id} disappeared from authoritative snapshots")
                if (player.get("x"), player.get("y")) != initial_position:
                    moved_player = player
                    break
            if moved_player is not None:
                break

        if moved_player is None:
            fail(
                f"High PlayerId {high_player_id} remained visible but did not move after "
                "authoritative inputs; PlayerInputSlots -> GameHost routing may be broken"
            )
        print(
            f"SMOKE: monotonic PlayerId {high_player_id} above MaxPlayers "
            f"accepted input and moved from {initial_position} to "
            f"({moved_player.get('x')}, {moved_player.get('y')})"
        )
    finally:
        if not ws_close_gracefully(high_id_sock):
            print("SMOKE WARNING: high-PlayerId client close handshake was not acknowledged")
        high_id_sock.close()

    idle_deadline = time.time() + 5
    while time.time() < idle_deadline:
        if get_info().get("players", 0) == 0:
            break
        time.sleep(0.05)
    if get_info().get("players", 0) != 0:
        fail(f"High PlayerId disconnect left ghost players: {get_info()}")

    # Fill the arena and verify the reject path delivers the "full" error
    # frame before the close handshake. Regression guard: the reject path
    # used to cancel a pending ReceiveAsync, hard-aborting the socket and
    # leaving clients with a bare TCP reset and no error frame.
    filler_socks = []
    reject_sock = None
    try:
        for i in range(16):
            s = socket.create_connection((HOST, PORT), timeout=5)
            ws_handshake(s)
            ws_send(s, json.dumps({"v": 1, "type": "hello", "name": f"Filler{i}"}))
            filler_socks.append(s)
            time.sleep(0.02)
        deadline = time.time() + 5
        while time.time() < deadline:
            if get_info().get("players", 0) >= 16:
                break
            time.sleep(0.1)
        if get_info().get("players", 0) < 16:
            fail(f"Arena did not fill to 16 players: {get_info()}")
        print("SMOKE: arena filled to 16 players")

        reject_sock = socket.create_connection((HOST, PORT), timeout=5)
        ws_handshake(reject_sock)
        ws_send(reject_sock, json.dumps({"v": 1, "type": "hello", "name": "RejectedOne"}))
        got_full_error = False
        deadline = time.time() + 5
        while time.time() < deadline:
            pkt = raw_ws_recv(reject_sock, timeout=2)
            if pkt is None:
                break
            opcode, payload = pkt
            if opcode == 0x1 and b'"full"' in payload:
                got_full_error = True
                break
            if opcode == 0x8:
                break
        if not got_full_error:
            fail("Rejected join did not receive the 'full' error frame before close")
        got_close = False
        close_deadline = time.time() + 5
        while time.time() < close_deadline:
            pkt = raw_ws_recv(reject_sock, timeout=max(0.1, close_deadline - time.time()))
            if pkt is None:
                break
            opcode, payload = pkt
            if opcode == 8:
                ws_send_control(reject_sock, 8, payload)
                got_close = True
                break
        if not got_close:
            fail("Rejected join did not complete its WebSocket close handshake")
        print("SMOKE: arena-full rejection delivers 'full' error then completes close handshake")
    finally:
        for s in filler_socks:
            try:
                s.close()
            except OSError:
                pass
        if reject_sock is not None:
            reject_sock.close()
    # Fillers disconnecting must leave no ghost players behind.
    time.sleep(0.5)
    if get_info().get("players", 0) != 0:
        fail(f"Disconnected fillers left ghost players: {get_info()}")
    print("SMOKE: filler disconnect leaves no ghost players")

    # Verify rate limit (>60 inputs/sec) disconnects flooder
    flood_sock = socket.create_connection((HOST, PORT), timeout=5)
    try:
        ws_handshake(flood_sock)
        ws_send(flood_sock, json.dumps({"v": 1, "type": "hello", "name": "FloodCheck"}))
        w = json.loads(ws_recv(flood_sock))
        base_t = w.get("t", 0) + 1
        input_burst = b"".join(
            ws_encode_text_frame(json.dumps({
                "v": 1, "type": "input",
                "t": base_t + index, "x": 1, "y": 0, "f": 0
            }))
            for index in range(70)
        )
        flood_sock.sendall(input_burst)
        if not ws_ack_server_close(flood_sock, timeout=5):
            fail("Expected input-rate enforcement with a completed WebSocket close handshake")
        print("SMOKE: input rate-limit enforcement and close handshake ok")
    finally:
        flood_sock.close()

    # Bound non-input traffic too: unknown text messages remain compatible
    # at normal rates, but cannot be used as an unbounded parser/CPU flood.
    frame_flood_sock = socket.create_connection((HOST, PORT), timeout=5)
    try:
        ws_handshake(frame_flood_sock)
        ws_send(frame_flood_sock, json.dumps({"v": 1, "type": "hello", "name": "FrameFlood"}))
        ws_recv(frame_flood_sock)
        frame_burst = b"".join(
            ws_encode_text_frame(json.dumps({
                "v": 1, "type": "future-noop", "n": index
            }))
            for index in range(150)
        )
        frame_flood_sock.sendall(frame_burst)
        if not ws_ack_server_close(frame_flood_sock, timeout=5):
            fail("Expected per-connection WebSocket frame-rate enforcement")
        print("SMOKE: general WebSocket frame-rate limit ok")
    finally:
        frame_flood_sock.close()

    # JSON pings are control traffic, so enforce a tighter application limit.
    ping_flood_sock = socket.create_connection((HOST, PORT), timeout=5)
    try:
        ws_handshake(ping_flood_sock)
        ws_send(ping_flood_sock, json.dumps({"v": 1, "type": "hello", "name": "PingFlood"}))
        ws_recv(ping_flood_sock)
        # Concatenate individually valid masked text frames into one TCP
        # write so the test is a deterministic burst, not 20 scheduler-paced
        # socket.sendall calls that may refill the token bucket between pings.
        ping_burst = b"".join(
            ws_encode_text_frame(json.dumps({
                "v": 1, "type": "ping", "t": tick
            }))
            for tick in range(20)
        )
        ping_flood_sock.sendall(ping_burst)
        if not ws_ack_server_close(ping_flood_sock, timeout=5):
            fail("Expected per-connection JSON ping-rate enforcement")
        print("SMOKE: JSON ping-rate limit ok")
    finally:
        ping_flood_sock.close()

    print("SMOKE: all checks passed")

if __name__ == "__main__":
    main()
