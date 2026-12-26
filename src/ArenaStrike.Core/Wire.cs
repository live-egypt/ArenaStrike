using System;
using System.Globalization;
using System.Text;

namespace ArenaStrike.Core
{
    /// <summary>
    /// Wire protocol v1 (extended with optional stance/lean/sprint/reload/weapon fields).
    /// Hand-written JSON, fixed field order, integers only, zero dependencies.
    /// </summary>
    public static class Wire
    {
        // ---------- Encoding ----------

        public static string EncodeHello(string name)
        {
            return "{\"v\":1,\"type\":\"hello\",\"name\":\"" + EscapeJsonString(name) + "\"}";
        }

        public static string EncodeInput(InputCommand input)
        {
            StringBuilder sb = new StringBuilder(96);
            sb.Append("{\"v\":1,\"type\":\"input\",\"t\":");
            AppendInvariant(sb, input.Tick);
            sb.Append(",\"x\":");
            AppendInvariant(sb, input.MoveX);
            sb.Append(",\"y\":");
            AppendInvariant(sb, input.MoveY);
            sb.Append(",\"f\":").Append(input.Fire ? "1" : "0");
            sb.Append(",\"s\":");
            AppendInvariant(sb, input.Stance);
            sb.Append(",\"l\":");
            AppendInvariant(sb, input.Lean);
            sb.Append(",\"sp\":").Append(input.Sprint ? "1" : "0");
            sb.Append(",\"r\":").Append(input.Reload ? "1" : "0");
            sb.Append(",\"w\":");
            AppendInvariant(sb, input.Weapon);
            sb.Append('}');
            return sb.ToString();
        }

        public static string EncodePing(uint tick)
        {
            StringBuilder sb = new StringBuilder(48);
            sb.Append("{\"v\":1,\"type\":\"ping\",\"t\":");
            AppendInvariant(sb, tick);
            sb.Append('}');
            return sb.ToString();
        }

        public static string EncodePong(uint tick)
        {
            StringBuilder sb = new StringBuilder(48);
            sb.Append("{\"v\":1,\"type\":\"pong\",\"t\":");
            AppendInvariant(sb, tick);
            sb.Append('}');
            return sb.ToString();
        }

        public static string EncodeWelcome(int playerId, uint tick)
        {
            StringBuilder sb = new StringBuilder(64);
            sb.Append("{\"v\":1,\"type\":\"welcome\",\"id\":");
            AppendInvariant(sb, playerId);
            sb.Append(",\"t\":");
            AppendInvariant(sb, tick);
            sb.Append('}');
            return sb.ToString();
        }

        public static string EncodeError(string msg)
        {
            return "{\"v\":1,\"type\":\"error\",\"msg\":\"" + EscapeJsonString(msg) + "\"}";
        }

        /// <summary>
        /// Escapes a raw string for safe inclusion in a JSON string literal.
        /// Encoders must never concatenate untrusted text without escaping.
        /// </summary>
        public static string EscapeJsonString(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            StringBuilder sb = new StringBuilder(value.Length + 8);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            return sb.ToString();
        }

        public static string EncodeSnapshot(GameState state)
        {
            StringBuilder sb = new StringBuilder(1024);
            sb.Append("{\"v\":1,\"type\":\"snap\",\"t\":");
            AppendInvariant(sb, state.Tick);
            sb.Append(",\"p\":[");
            for (int i = 0; i < state.PlayerCount; i++)
            {
                PlayerState p = state.Players[i];
                if (i > 0) sb.Append(',');
                sb.Append("{\"i\":");
                AppendInvariant(sb, p.Id);
                sb.Append(",\"x\":");
                AppendInvariant(sb, p.X);
                sb.Append(",\"y\":");
                AppendInvariant(sb, p.Y);
                sb.Append(",\"h\":");
                AppendInvariant(sb, p.Health);
                sb.Append(",\"a\":").Append(p.Alive ? "1" : "0");
                sb.Append(",\"k\":");
                AppendInvariant(sb, p.Kills);
                sb.Append(",\"d\":");
                AppendInvariant(sb, p.Deaths);
                sb.Append(",\"s\":");
                AppendInvariant(sb, p.Stance);
                sb.Append(",\"l\":");
                AppendInvariant(sb, p.Lean);
                sb.Append(",\"m\":");
                AppendInvariant(sb, p.Ammo);
                sb.Append(",\"w\":");
                AppendInvariant(sb, p.Weapon);
                sb.Append('}');
            }
            sb.Append("],\"j\":[");
            for (int i = 0; i < state.ProjectileCount; i++)
            {
                ProjectileState pr = state.Projectiles[i];
                if (i > 0) sb.Append(',');
                sb.Append("{\"i\":");
                AppendInvariant(sb, pr.Id);
                sb.Append(",\"o\":");
                AppendInvariant(sb, pr.OwnerId);
                sb.Append(",\"x\":");
                AppendInvariant(sb, pr.X);
                sb.Append(",\"y\":");
                AppendInvariant(sb, pr.Y);
                sb.Append(",\"vx\":");
                AppendInvariant(sb, pr.VelX);
                sb.Append(",\"vy\":");
                AppendInvariant(sb, pr.VelY);
                sb.Append('}');
            }
            sb.Append("],\"e\":[");
            for (int i = 0; i < state.EventCount; i++)
            {
                GameEvent ev = state.Events[i];
                if (i > 0) sb.Append(',');
                sb.Append("{\"t\":");
                AppendInvariant(sb, ev.Type);
                sb.Append(",\"p\":");
                AppendInvariant(sb, ev.PlayerId);
                sb.Append(",\"o\":");
                AppendInvariant(sb, ev.OtherId);
                sb.Append('}');
            }
            sb.Append("]}");
            return sb.ToString();
        }

        // netstandard2.0 has no span-based numeric formatting API. Append
        // ASCII decimal digits directly to the builder to keep wire encoding
        // culture-invariant without allocating a temporary string per number.
        private static void AppendInvariant(StringBuilder sb, int value)
        {
            if (value == int.MinValue)
            {
                sb.Append("-2147483648");
                return;
            }
            if (value < 0)
            {
                sb.Append('-');
                AppendInvariant(sb, (uint)(-value));
                return;
            }
            AppendInvariant(sb, (uint)value);
        }

        private static void AppendInvariant(StringBuilder sb, uint value)
        {
            if (value == 0)
            {
                sb.Append('0');
                return;
            }

            uint divisor = 1;
            while (divisor <= 100000000u && value / divisor >= 10u)
                divisor *= 10u;

            while (divisor > 0)
            {
                uint digit = value / divisor;
                sb.Append((char)('0' + digit));
                value %= divisor;
                divisor /= 10u;
            }
        }

        // ---------- Decoding ----------

        public static bool TryGetMessageType(string json, out string type)
        {
            type = "";
            if (!IsSingleJsonObject(json)) return false;
            return TryFindString(json, "type", out type);
        }

        public static bool TryDecodeHello(string json, out string name)
        {
            name = "";
            if (json == null || json.Length > GameConfig.MaxHelloMessageBytes) return false;
            if (!IsSingleJsonObject(json)) return false;
            if (!TryFindInt(json, "v", out int v) || v != GameConfig.ProtocolVersion) return false;
            if (!TryFindString(json, "type", out string t) || t != "hello") return false;
            if (!TryFindString(json, "name", out name)) return false;
            return Validation.IsValidName(name);
        }

        public static bool TryDecodeInput(string json, out InputCommand input)
        {
            input = default(InputCommand);
            if (json == null || json.Length > GameConfig.MaxInputMessageBytes) return false;
            if (!IsSingleJsonObject(json)) return false;
            if (!TryFindInt(json, "v", out int v) || v != GameConfig.ProtocolVersion) return false;
            if (!TryFindString(json, "type", out string t) || t != "input") return false;
            if (!TryFindUInt(json, "t", out uint tick)) return false;
            if (!TryFindInt(json, "x", out int x)) return false;
            if (!TryFindInt(json, "y", out int y)) return false;
            if (!TryFindInt(json, "f", out int f)) return false;
            if (x < -1 || x > 1) return false;
            if (y < -1 || y > 1) return false;
            if (f != 0 && f != 1) return false;

            if (!TryFindOptionalInt(json, "s", 0, out int stance)) return false;
            if (stance < 0 || stance > GameConfig.StanceProne) return false;
            if (!TryFindOptionalInt(json, "l", 0, out int lean)) return false;
            if (lean < -1 || lean > 1) return false;

            if (!TryFindOptionalInt(json, "sp", 0, out int sprintValue)) return false;
            if (sprintValue != 0 && sprintValue != 1) return false;
            if (!TryFindOptionalInt(json, "r", 0, out int reloadValue)) return false;
            if (reloadValue != 0 && reloadValue != 1) return false;
            if (!TryFindOptionalInt(json, "w", GameConfig.WeaponRifle, out int weapon)) return false;
            if (weapon != GameConfig.WeaponRifle && weapon != GameConfig.WeaponBurst) return false;

            input = new InputCommand(tick, x, y, f == 1, stance, lean, sprintValue == 1, reloadValue == 1, weapon);
            return true;
        }

        public static bool TryDecodePing(string json, out uint tick)
        {
            tick = 0;
            if (json == null || json.Length > GameConfig.MaxInputMessageBytes) return false;
            if (!IsSingleJsonObject(json)) return false;
            if (!TryFindInt(json, "v", out int ver) || ver != GameConfig.ProtocolVersion) return false;
            if (!TryFindString(json, "type", out string t) || t != "ping") return false;
            if (!TryFindUInt(json, "t", out tick)) return false;
            return true;
        }

        public static bool TryDecodeWelcome(string json, out int playerId, out uint tick)
        {
            playerId = 0;
            tick = 0;
            if (json == null || json.Length > GameConfig.MaxInputMessageBytes) return false;
            if (!IsSingleJsonObject(json)) return false;
            if (!TryFindInt(json, "v", out int ver) || ver != GameConfig.ProtocolVersion) return false;
            if (!TryFindString(json, "type", out string t) || t != "welcome") return false;
            if (!TryFindInt(json, "id", out playerId) || playerId <= 0) return false;
            if (!TryFindUInt(json, "t", out tick)) return false;
            return true;
        }

        public static bool TryDecodeSnapshot(string json, GameState state)
        {
            if (json == null || json.Length > GameConfig.MaxSnapshotMessageBytes) return false;
            if (!IsSingleJsonObject(json)) return false;
            if (!TryFindInt(json, "v", out int v) || v != GameConfig.ProtocolVersion) return false;
            if (!TryFindString(json, "type", out string t) || t != "snap") return false;
            if (!TryFindUInt(json, "t", out uint tick)) return false;

            if (!TryFindArrayObjects(json, "p", out string[] playerObjs)) return false;
            if (playerObjs.Length > GameConfig.MaxPlayers) return false;
            if (!TryFindArrayObjects(json, "j", out string[] projObjs)) return false;
            if (projObjs.Length > GameConfig.MaxProjectiles) return false;
            if (!TryFindArrayObjects(json, "e", out string[] eventObjs)) return false;
            if (eventObjs.Length > GameConfig.MaxEventsPerTick) return false;

            PlayerState[] players = new PlayerState[playerObjs.Length];
            for (int i = 0; i < playerObjs.Length; i++)
            {
                string o = playerObjs[i];
                if (!TryFindInt(o, "i", out players[i].Id)) return false;
                if (!TryFindInt(o, "x", out players[i].X)) return false;
                if (!TryFindInt(o, "y", out players[i].Y)) return false;
                if (!TryFindInt(o, "h", out players[i].Health)) return false;
                if (!TryFindInt(o, "a", out int alive)) return false;
                players[i].Alive = alive == 1;
                if (!TryFindInt(o, "k", out players[i].Kills)) return false;
                if (!TryFindInt(o, "d", out players[i].Deaths)) return false;
                if (!TryFindOptionalInt(o, "s", 0, out players[i].Stance)) return false;
                if (!TryFindOptionalInt(o, "l", 0, out players[i].Lean)) return false;
                if (!TryFindOptionalInt(o, "m", GameConfig.MagazineSize, out players[i].Ammo)) return false;
                if (!TryFindOptionalInt(o, "w", GameConfig.WeaponRifle, out players[i].Weapon)) return false;
                players[i].Stamina = GameConfig.MaxStamina;
                players[i].FireCooldown = 0;
                players[i].FacingX = 1;
                players[i].FacingY = 0;
                players[i].RespawnTick = 0;
                if (!IsValidSnapshotPlayer(players[i], alive)) return false;
            }
            ProjectileState[] projs = new ProjectileState[projObjs.Length];
            for (int i = 0; i < projObjs.Length; i++)
            {
                string o = projObjs[i];
                if (!TryFindInt(o, "i", out projs[i].Id)) return false;
                if (!TryFindInt(o, "o", out projs[i].OwnerId)) return false;
                if (!TryFindInt(o, "x", out projs[i].X)) return false;
                if (!TryFindInt(o, "y", out projs[i].Y)) return false;
                if (!TryFindInt(o, "vx", out projs[i].VelX)) return false;
                if (!TryFindInt(o, "vy", out projs[i].VelY)) return false;
                projs[i].LifeTicks = GameConfig.ProjectileLifeTicks;
                if (!IsValidSnapshotProjectile(projs[i])) return false;
            }
            GameEvent[] events = new GameEvent[eventObjs.Length];
            for (int i = 0; i < eventObjs.Length; i++)
            {
                string o = eventObjs[i];
                if (!TryFindInt(o, "t", out events[i].Type)) return false;
                if (!TryFindInt(o, "p", out events[i].PlayerId)) return false;
                if (!TryFindInt(o, "o", out events[i].OtherId)) return false;
                events[i].Tick = (uint)tick;
                if (events[i].Type != GameEvent.Kill && events[i].Type != GameEvent.Respawn) return false;
                if (events[i].PlayerId <= 0 || events[i].OtherId < 0) return false;
            }

            state.Tick = (uint)tick;
            state.PlayerCount = players.Length;
            state.ProjectileCount = projs.Length;
            state.EventCount = events.Length;
            Array.Copy(players, state.Players, players.Length);
            Array.Copy(projs, state.Projectiles, projs.Length);
            Array.Copy(events, state.Events, events.Length);
            return true;
        }

        /// <summary>
        /// Range validation for snapshot player fields arriving from the
        /// network. The server is authoritative, but a compromised or buggy
        /// peer must never inject impossible states into the client.
        /// </summary>
        private static bool IsValidSnapshotPlayer(PlayerState p, int alive)
        {
            if (p.Id <= 0) return false;
            if (alive != 0 && alive != 1) return false;
            if (p.X < 0 || p.X >= GameConfig.ArenaWidthCm) return false;
            if (p.Y < 0 || p.Y >= GameConfig.ArenaHeightCm) return false;
            if (p.Health < 0 || p.Health > GameConfig.PlayerMaxHealth) return false;
            if (p.Kills < 0 || p.Deaths < 0) return false;
            if (p.Stance < 0 || p.Stance > GameConfig.StanceProne) return false;
            if (p.Lean < -1 || p.Lean > 1) return false;
            if (p.Ammo < 0 || p.Ammo > GameConfig.MagazineSize) return false;
            if (p.Weapon != GameConfig.WeaponRifle && p.Weapon != GameConfig.WeaponBurst) return false;
            return true;
        }

        private static bool IsValidSnapshotProjectile(ProjectileState pr)
        {
            if (pr.Id <= 0 || pr.OwnerId <= 0) return false;
            if (pr.X < 0 || pr.X >= GameConfig.ArenaWidthCm) return false;
            if (pr.Y < 0 || pr.Y >= GameConfig.ArenaHeightCm) return false;
            int speedCap = GameConfig.ProjectileSpeedCmPerTick * 2;
            if (pr.VelX < -speedCap || pr.VelX > speedCap) return false;
            if (pr.VelY < -speedCap || pr.VelY > speedCap) return false;
            return true;
        }

        // ---------- Small JSON helpers ----------

        private const int MaxJsonNestingDepth = 64;

        /// <summary>
        /// Validates exactly one complete JSON object. The bounded recursive
        /// descent parser validates JSON grammar, matching container types,
        /// strings/escapes, numbers, literals and trailing input. Depth is capped
        /// so untrusted input cannot cause unbounded stack growth.
        /// </summary>
        private static bool IsSingleJsonObject(string json)
        {
            if (string.IsNullOrEmpty(json)) return false;
            int pos = 0;
            SkipJsonWhitespace(json, ref pos);
            if (pos >= json.Length || json[pos] != '{') return false;
            if (!TrySkipJsonValue(json, ref pos, 0)) return false;
            SkipJsonWhitespace(json, ref pos);
            return pos == json.Length;
        }

        private static bool TrySkipJsonValue(string json, ref int pos, int depth)
        {
            SkipJsonWhitespace(json, ref pos);
            if (pos >= json.Length) return false;

            char c = json[pos];
            if (c == '{') return TrySkipJsonObject(json, ref pos, depth);
            if (c == '[') return TrySkipJsonArray(json, ref pos, depth);
            if (c == '"') return TrySkipJsonString(json, ref pos);
            if (c == 't') return TrySkipJsonLiteral(json, ref pos, "true");
            if (c == 'f') return TrySkipJsonLiteral(json, ref pos, "false");
            if (c == 'n') return TrySkipJsonLiteral(json, ref pos, "null");
            if (c == '-' || (c >= '0' && c <= '9'))
                return TrySkipJsonNumber(json, ref pos);
            return false;
        }

        private static bool TrySkipJsonObject(string json, ref int pos, int depth)
        {
            if (depth >= MaxJsonNestingDepth) return false;
            pos++; // {
            SkipJsonWhitespace(json, ref pos);
            if (pos < json.Length && json[pos] == '}')
            {
                pos++;
                return true;
            }

            while (pos < json.Length)
            {
                if (!TrySkipJsonString(json, ref pos)) return false;
                SkipJsonWhitespace(json, ref pos);
                if (pos >= json.Length || json[pos] != ':') return false;
                pos++;
                if (!TrySkipJsonValue(json, ref pos, depth + 1)) return false;
                SkipJsonWhitespace(json, ref pos);

                if (pos < json.Length && json[pos] == '}')
                {
                    pos++;
                    return true;
                }
                if (pos >= json.Length || json[pos] != ',') return false;
                pos++;
                SkipJsonWhitespace(json, ref pos);
                // The next iteration requires a quoted property name, so a
                // trailing comma is rejected.
            }
            return false;
        }

        private static bool TrySkipJsonArray(string json, ref int pos, int depth)
        {
            if (depth >= MaxJsonNestingDepth) return false;
            pos++; // [
            SkipJsonWhitespace(json, ref pos);
            if (pos < json.Length && json[pos] == ']')
            {
                pos++;
                return true;
            }

            while (pos < json.Length)
            {
                if (!TrySkipJsonValue(json, ref pos, depth + 1)) return false;
                SkipJsonWhitespace(json, ref pos);
                if (pos < json.Length && json[pos] == ']')
                {
                    pos++;
                    return true;
                }
                if (pos >= json.Length || json[pos] != ',') return false;
                pos++;
                SkipJsonWhitespace(json, ref pos);
                // The next iteration requires a value, so a trailing comma
                // is rejected.
            }
            return false;
        }

        private static bool TrySkipJsonString(string json, ref int pos)
        {
            if (pos >= json.Length || json[pos] != '"') return false;
            pos++;
            while (pos < json.Length)
            {
                char c = json[pos++];
                if (c == '"') return true;
                if (c < 0x20) return false;
                if (c != '\\') continue;
                if (pos >= json.Length) return false;

                char escape = json[pos++];
                if (escape == '"' || escape == '\\' || escape == '/' ||
                    escape == 'b' || escape == 'f' || escape == 'n' ||
                    escape == 'r' || escape == 't')
                    continue;
                if (escape != 'u' || pos + 4 > json.Length) return false;
                for (int i = 0; i < 4; i++)
                {
                    if (HexValue(json[pos + i]) < 0) return false;
                }
                pos += 4;
            }
            return false;
        }

        private static bool TrySkipJsonNumber(string json, ref int pos)
        {
            if (pos < json.Length && json[pos] == '-') pos++;
            return TrySkipJsonIntegerPart(json, ref pos)
                && TrySkipJsonFraction(json, ref pos)
                && TrySkipJsonExponent(json, ref pos);
        }

        private static bool TrySkipJsonIntegerPart(string json, ref int pos)
        {
            if (pos >= json.Length) return false;
            if (json[pos] == '0')
            {
                pos++;
                return pos >= json.Length || json[pos] < '0' || json[pos] > '9';
            }
            if (json[pos] < '1' || json[pos] > '9') return false;
            while (pos < json.Length && json[pos] >= '0' && json[pos] <= '9')
                pos++;
            return true;
        }

        private static bool TrySkipJsonFraction(string json, ref int pos)
        {
            if (pos >= json.Length || json[pos] != '.') return true;
            pos++;
            int fractionStart = pos;
            while (pos < json.Length && json[pos] >= '0' && json[pos] <= '9')
                pos++;
            return pos > fractionStart;
        }

        private static bool TrySkipJsonExponent(string json, ref int pos)
        {
            if (pos >= json.Length || (json[pos] != 'e' && json[pos] != 'E')) return true;
            pos++;
            if (pos < json.Length && (json[pos] == '+' || json[pos] == '-'))
                pos++;
            int exponentStart = pos;
            while (pos < json.Length && json[pos] >= '0' && json[pos] <= '9')
                pos++;
            return pos > exponentStart;
        }

        private static bool TrySkipJsonLiteral(string json, ref int pos, string literal)
        {
            if (pos + literal.Length > json.Length ||
                string.CompareOrdinal(json, pos, literal, 0, literal.Length) != 0)
                return false;
            pos += literal.Length;
            return true;
        }

        private static void SkipJsonWhitespace(string json, ref int pos)
        {
            while (pos < json.Length && IsJsonWhitespace(json[pos])) pos++;
        }

        private static bool TryFindInt(string json, string key, out int value)
        {
            value = 0;
            if (!TryFindValueStart(json, key, out int pos)) return false;
            return TryParseIntAt(json, pos, out value);
        }

        private static bool TryFindUInt(string json, string key, out uint value)
        {
            value = 0;
            if (!TryFindValueStart(json, key, out int pos)) return false;
            return TryParseUIntAt(json, pos, out value);
        }

        private static bool TryFindOptionalInt(string json, string key, int defaultValue, out int value)
        {
            value = defaultValue;
            if (!TryFindOptionalValueStart(json, key, out bool found, out int pos)) return false;
            if (!found) return true;
            return TryParseIntAt(json, pos, out value);
        }

        private static bool TryParseIntAt(string json, int pos, out int value)
        {
            value = 0;
            bool neg = false;
            if (pos < json.Length && json[pos] == '-') { neg = true; pos++; }
            long limit = neg ? 2147483648L : 2147483647L;
            long acc = 0;
            int digits = 0;
            while (pos < json.Length && json[pos] >= '0' && json[pos] <= '9')
            {
                int digit = json[pos] - '0';
                // Check before multiplying so arbitrarily long input cannot overflow Int64.
                if (acc > (limit - digit) / 10L) return false;
                acc = acc * 10L + digit;
                pos++;
                digits++;
            }
            if (digits == 0 || !IsJsonValueTerminator(json, pos)) return false;

            if (neg) acc = -acc;
            value = (int)acc;
            return true;
        }

        private static bool TryParseUIntAt(string json, int pos, out uint value)
        {
            value = 0;
            if (pos >= json.Length || json[pos] < '0' || json[pos] > '9') return false;

            const ulong limit = uint.MaxValue;
            ulong acc = 0;
            int digits = 0;
            while (pos < json.Length && json[pos] >= '0' && json[pos] <= '9')
            {
                uint digit = (uint)(json[pos] - '0');
                // Check before multiplying so arbitrary-length input cannot overflow.
                if (acc > (limit - digit) / 10UL) return false;
                acc = acc * 10UL + digit;
                pos++;
                digits++;
            }
            if (digits == 0 || !IsJsonValueTerminator(json, pos)) return false;

            value = (uint)acc;
            return true;
        }

        private static bool TryFindString(string json, string key, out string value)
        {
            value = "";
            if (!TryFindValueStart(json, key, out int pos)) return false;
            if (!TryReadJsonString(json, ref pos, out value)) return false;
            return IsJsonValueTerminator(json, pos);
        }

        private static bool TryReadJsonString(string json, ref int pos, out string value)
        {
            value = "";
            if (pos >= json.Length || json[pos] != '"') return false;
            pos++;
            StringBuilder decoded = new StringBuilder();
            while (pos < json.Length)
            {
                char c = json[pos++];
                if (c == '"')
                {
                    value = decoded.ToString();
                    return true;
                }
                if (c < 0x20) return false;
                if (c != '\\')
                {
                    decoded.Append(c);
                    continue;
                }
                if (pos >= json.Length) return false;

                char escape = json[pos++];
                switch (escape)
                {
                    case '"': decoded.Append('"'); break;
                    case '\\': decoded.Append('\\'); break;
                    case '/': decoded.Append('/'); break;
                    case 'b': decoded.Append('\b'); break;
                    case 'f': decoded.Append('\f'); break;
                    case 'n': decoded.Append('\n'); break;
                    case 'r': decoded.Append('\r'); break;
                    case 't': decoded.Append('\t'); break;
                    case 'u':
                        if (pos + 4 > json.Length) return false;
                        int code = 0;
                        for (int i = 0; i < 4; i++)
                        {
                            int digit = HexValue(json[pos + i]);
                            if (digit < 0) return false;
                            code = (code << 4) | digit;
                        }
                        pos += 4;
                        decoded.Append((char)code);
                        break;
                    default:
                        return false;
                }
            }
            return false;
        }

        private static int HexValue(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return -1;
        }

        private static bool TryFindValueStart(string json, string key, out int valueStart)
        {
            valueStart = 0;
            if (!TryFindOptionalValueStart(json, key, out bool found, out int optionalValueStart))
                return false;
            if (!found) return false;
            valueStart = optionalValueStart;
            return true;
        }

        /// <summary>
        /// Finds a root property while distinguishing an absent optional field
        /// from a malformed or duplicate one. The full root object is parsed so
        /// duplicate keys cannot be hidden after the first occurrence.
        /// </summary>
        private static bool TryFindOptionalValueStart(string json, string key, out bool found, out int valueStart)
        {
            found = false;
            valueStart = 0;
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(key)) return false;

            int pos = 0;
            SkipJsonWhitespace(json, ref pos);
            if (pos >= json.Length || json[pos] != '{') return false;
            pos++;
            SkipJsonWhitespace(json, ref pos);
            if (pos < json.Length && json[pos] == '}')
            {
                return true;
            }

            while (pos < json.Length && json[pos] != '}')
            {
                if (!TryReadJsonString(json, ref pos, out string propertyName))
                    return false;
                SkipJsonWhitespace(json, ref pos);
                if (pos >= json.Length || json[pos] != ':') return false;
                pos++;
                SkipJsonWhitespace(json, ref pos);

                if (string.Equals(propertyName, key, StringComparison.Ordinal))
                {
                    // Duplicate root keys are ambiguous and invalid for all
                    // consumed fields, including fields that are optional.
                    if (found) return false;
                    found = true;
                    valueStart = pos;
                }

                if (!TrySkipJsonValue(json, ref pos, 1)) return false;
                SkipJsonWhitespace(json, ref pos);
                if (pos >= json.Length) return false;
                if (json[pos] == '}')
                {
                    pos++;
                    return true;
                }
                if (json[pos] != ',') return false;
                pos++;
                SkipJsonWhitespace(json, ref pos);
            }
            return false;
        }

        private static bool IsJsonWhitespace(char c)
        {
            return c == ' ' || c == '\t' || c == '\r' || c == '\n';
        }

        private static bool IsJsonValueTerminator(string json, int pos)
        {
            while (pos < json.Length && IsJsonWhitespace(json[pos])) pos++;
            if (pos >= json.Length) return true;
            char c = json[pos];
            return c == ',' || c == '}' || c == ']';
        }

        private static bool TryFindArrayObjects(string json, string key, out string[] objects)
        {
            objects = new string[0];
            if (!TryFindValueStart(json, key, out int pos)) return false;
            if (pos >= json.Length || json[pos] != '[') return false;
            pos++;

            while (pos < json.Length && IsJsonWhitespace(json[pos])) pos++;
            if (pos < json.Length && json[pos] == ']')
            {
                return IsJsonValueTerminator(json, pos + 1);
            }

            System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
            while (pos < json.Length)
            {
                while (pos < json.Length && IsJsonWhitespace(json[pos])) pos++;
                if (pos >= json.Length || json[pos] != '{') return false;

                int objectStart = pos;
                int depth = 0;
                bool inString = false;
                bool escaped = false;
                bool closed = false;

                for (; pos < json.Length; pos++)
                {
                    char current = json[pos];
                    if (inString)
                    {
                        if (escaped) escaped = false;
                        else if (current == '\\') escaped = true;
                        else if (current == '"') inString = false;
                        continue;
                    }

                    if (current == '"')
                    {
                        inString = true;
                    }
                    else if (current == '{')
                    {
                        depth++;
                    }
                    else if (current == '}')
                    {
                        depth--;
                        if (depth < 0) return false;
                        if (depth == 0)
                        {
                            pos++;
                            closed = true;
                            break;
                        }
                    }
                }

                if (!closed || inString || escaped) return false;
                list.Add(json.Substring(objectStart, pos - objectStart));

                while (pos < json.Length && IsJsonWhitespace(json[pos])) pos++;
                if (pos >= json.Length) return false;
                if (json[pos] == ']')
                {
                    objects = list.ToArray();
                    return IsJsonValueTerminator(json, pos + 1);
                }
                if (json[pos] != ',') return false;
                pos++;
            }
            return false;
        }
    }
}
