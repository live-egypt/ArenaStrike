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

def ws_send_frame(sock, opcode, payload):
    payload = bytes(payload)
    if opcode >= 8 and len(payload) > 125:
        raise ValueError("WebSocket control frames cannot exceed 125 bytes")

    frame = bytearray([0x80 | (opcode & 0x0F)])
    length = len(payload)
    if length < 126:
        frame.append(0x80 | length)
    elif length < 65536:
        frame.append(0x80 | 126)
        frame += struct.pack(">H", length)
    else:
        frame.append(0x80 | 127)
        frame += struct.pack(">Q", length)

    mask = os.urandom(4)
    frame += mask
    frame += bytes(value ^ mask[index % 4] for index, value in enumerate(payload))
    sock.sendall(bytes(frame))

def ws_send(sock, text):
    ws_send_frame(sock, 1, text.encode())

def ws_recv_exact(sock, count):
    chunks = bytearray()
    while len(chunks) < count:
        part = sock.recv(count - len(chunks))
        if not part:
            return None
        chunks += part
    return bytes(chunks)

def ws_recv_frame(sock, timeout=5):
    sock.settimeout(timeout)
    header = ws_recv_exact(sock, 2)
    if header is None:
        return None

    first, second = header
    opcode = first & 0x0F
    masked = (second & 0x80) != 0
    length = second & 0x7F
    if length == 126:
        extended = ws_recv_exact(sock, 2)
        if extended is None:
            raise ConnectionError("WebSocket frame ended in its 16-bit length")
        length = struct.unpack(">H", extended)[0]
    elif length == 127:
        extended = ws_recv_exact(sock, 8)
        if extended is None:
            raise ConnectionError("WebSocket frame ended in its 64-bit length")
        length = struct.unpack(">Q", extended)[0]

    if length > 65536:
        raise ValueError(f"WebSocket control/smoke frame is too large: {length}")

    mask = b""
    if masked:
        mask = ws_recv_exact(sock, 4)
        if mask is None:
            raise ConnectionError("WebSocket frame ended before its mask")
    payload = ws_recv_exact(sock, length)
    if payload is None:
        raise ConnectionError("WebSocket frame ended before its payload")
    if masked:
        payload = bytes(value ^ mask[index % 4] for index, value in enumerate(payload))
    return opcode, payload

def ws_wait_for_close(sock, timeout=3, acknowledge_server_close=False):
    deadline = time.monotonic() + timeout
    while time.monotonic() < deadline:
        remaining = max(0.1, deadline - time.monotonic())
        frame = ws_recv_frame(sock, timeout=remaining)
        if frame is None:
            return False

        opcode, payload = frame
        if opcode == 8:
            if acknowledge_server_close:
                ws_send_frame(sock, 8, payload)
            return True
        if opcode == 9:
            ws_send_frame(sock, 10, payload)
    return False

def ws_close_gracefully(sock, timeout=3):
    try:
        ws_send_frame(sock, 8, struct.pack(">H", 1000))
        return ws_wait_for_close(sock, timeout=timeout)
    except (OSError, ValueError, ConnectionError, socket.timeout):
        return False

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
        if not ws_close_gracefully(sock):
            print("SMOKE WARNING: primary client close handshake was not acknowledged")
        sock.close()
    # Exercise monotonic PlayerIds beyond the concurrent-player slot limit.
    # The server may create bots while a human is present; wait for the arena
    # to become fully idle after every disconnect so each cycle is deterministic.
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

        # Establish a position baseline first. Merely seeing the high ID in a
        # snapshot proves join/snapshot visibility, not that GameHost routed its
        # input through PlayerInputSlots into the authoritative simulation.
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

        # Try clear movement directions in bounded intervals. Re-send once per
        # received snapshot so the one-input-per-tick server queue has a fresh
        # command to consume. A direction blocked by cover or the arena edge
        # must not make the test flaky; at least one of the eight directions
        # should be available from a valid spawn.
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

    # Verify invalid hello name is rejected (connection closed)
    bad_sock = socket.create_connection((HOST, PORT), timeout=5)
    try:
        ws_handshake(bad_sock)
        ws_send(bad_sock, json.dumps({"v": 1, "type": "hello", "name": "bad name!"}))
        if not ws_wait_for_close(bad_sock, timeout=3, acknowledge_server_close=True):
            fail("Expected server close handshake for invalid hello name")
        print("SMOKE: bad-name rejection and close handshake ok")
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
        if not ws_wait_for_close(flood_sock, timeout=3, acknowledge_server_close=True):
            fail("Expected server close handshake after input-rate limit")
        print("SMOKE: rate-limit enforcement and close handshake ok")
    finally:
        flood_sock.close()

    print("SMOKE: all checks passed")

if __name__ == "__main__":
    main()
