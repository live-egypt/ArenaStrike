# Wire Protocol v1 (frozen)

One WebSocket text frame = one JSON object. Integers only. Fixed field
order. The protocol is **frozen**: any change requires a new major version
(`"v": 2`) and a new `ProtocolVersion` in `GameConfig`. The server rejects
any message whose `"v"` is not `1`.

## Messages

### Client -> Server

| Message | JSON | Notes |
| --- | --- | --- |
| `hello` | `{"v":1,"type":"hello","name":"Player_1"}` | First message. Name must pass `Validation.IsValidName`: `[A-Za-z0-9_-]{1,16}`. |
| `input` | `{"v":1,"type":"input","t":123,"x":-1,"y":0,"f":1}` | `t` = client tick. `x`,`y` in `{-1,0,1}`. `f` is `0` or `1`. |
| `ping` | `{"v":1,"type":"ping","t":123}` | `t` echoes back in `pong`. |

### Server -> Client

| Message | JSON | Notes |
| --- | --- | --- |
| `welcome` | `{"v":1,"type":"welcome","id":3,"t":123}` | Sent once, after join. `id` is the player id. Sent before the next snapshot (never dropped by backpressure). |
| `snap` | `{"v":1,"type":"snap","t":123,"p":[...],"j":[...],"e":[...]}` | One per tick (30 Hz). See below. |
| `pong` | `{"v":1,"type":"pong","t":123}` | Echo of `ping`. |
| `error` | `{"v":1,"type":"error","msg":"full"}` | `msg` is `full` (arena full). Other v1 failures (invalid name, malformed input) drop the message or close the connection without an error frame. |

### Snapshot (`snap`) fields

- `t` - server tick.
- `p` - players: `{"i":id,"x":cm,"y":cm,"h":health,"a":0|1,"k":kills,"d":deaths}`.
  `x`,`y` are centimetres. `a` is alive (1) or dead (0).
- `j` - projectiles: `{"i":id,"o":ownerId,"x":cm,"y":cm,"vx":cm/tick,"vy":cm/tick}`.
- `e` - events this tick: `{"t":type,"p":playerId,"o":otherId}`.
  Types: `1` = kill (`p` died, `o` killed them), `2` = respawn (`p` respawned).

## Rules

- **Client sends intent only.** The server decides everything else.
- **Server ignores unknown message types.** A future client may send types
  this server does not know; they are not errors.
- **Server rejects malformed messages** (bad `v`, bad `x`/`y`/`f`, oversize
  frames). Oversize frames close the connection; malformed `input` is dropped.
- **Size limits** (enforced before parsing): `hello` <= 256 bytes before
  join, `input` <= 256 bytes after join, snapshots <= 65536 bytes (enforced
  client-side). Oversize frames close the connection.
- **Rate limits:** 60 inputs/sec per connection. Flooders are dropped
  (connection closed).
- **Tick plausibility:** inputs more than 30 ticks in the future or more
  than 300 ticks stale are dropped (`Validation.IsTickPlausible`).
- **Latest input wins** per player per tick. The server does not queue
  inputs across ticks; it applies the latest input per player on each tick.

## Example exchange

```
C -> S: {"v":1,"type":"hello","name":"Aya"}
S -> C: {"v":1,"type":"welcome","id":1,"t":0}
C -> S: {"v":1,"type":"input","t":1,"x":1,"y":0,"f":0}
S -> C: {"v":1,"type":"snap","t":1,"p":[{"i":1,"x":1020,"y":1000,"h":5,"a":1,"k":0,"d":0}],"j":[],"e":[]}
C -> S: {"v":1,"type":"ping","t":42}
S -> C: {"v":1,"type":"pong","t":42}
```

## Compatibility

- The client and server both check `"v"`. A v2 client talking to a v1
  server (or vice versa) fails fast with a rejected message, not a silent
  desync. The server logs nothing sensitive about the failure.
- Field order is fixed by the encoder (`Wire.EncodeSnapshot`). Decoders
  scan by key, so field order is not load-bearing on decode - but do not
  rely on it. Keep the encoder order stable for snapshot diffing in tests.

## Optional v1.1 tactical fields (backward-compatible)

- In `input`: optional `"s"` (stance `0..2`), `"l"` (lean `-1..1`), `"sp"` (sprint `0|1`), `"r"` (reload `0|1`), `"w"` (weapon `0|1`). Older v1 clients omitting these default to `Stand`, `Lean=0`, `Sprint=0`, `Reload=0`, `Weapon=0`.
- In `snap` player objects: optional `"s"` (stance), `"l"` (lean), `"m"` (ammo), `"w"` (weapon).
