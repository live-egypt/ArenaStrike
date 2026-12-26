using System;
using System.Collections.Generic;
using ArenaStrike.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaStrike.Client
{
    /// <summary>
    /// Unity entry point with Multi-Layer / Multi-Agent support:
    ///   - Online mode (authoritative server) or Offline AI Trial mode (local Simulation + 3 BotBrain agents).
    ///   - On-device AI Autopilot toggle so testers can stress-test on mobile hands-free.
    ///   - Built-in ClientWatchdog for early bug detection (FPS, stalls, bounds, divergence).
    /// </summary>
    public sealed class ClientBootstrap : MonoBehaviour
    {
        private const string PrefServerUrl = "ArenaStrike.ServerUrl";
        private const string PrefPlayerName = "ArenaStrike.PlayerName";

        [Header("Connection")]
        public string serverUrl = string.Empty;
        public string playerName = "Player";

        [Header("Startup")]
        [Tooltip("Start the local deterministic AI trial on any platform instead of connecting to a server.")]
        public bool startOfflineTrialOnAwake;

        public bool IsOfflineTrialActive { get { return _offlineTrialMode; } }
        public uint CurrentClientTick { get { return _clientTick; } }
        public int OfflinePlayerCount { get { return _offlineState == null ? 0 : _offlineState.PlayerCount; } }

        private UnityWebSocketClient _net;
        private InputCollector _input;
        private PredictionBuffer _prediction;
        private GameState _latestSnapshot;
        private GameState _previousSnapshot;
        private GameState _offlineState;
        private ClientWatchdog _watchdog;
        private ProceduralAudio _audio;
        private VfxManager _vfx;
        private TouchControlsOverlay _touchOverlay;
        private MinimapOverlay _minimap;
        private Font _arabicFont;
        private readonly List<string> _killFeed = new List<string>();
        private readonly Dictionary<int, PlayerView> _views = new Dictionary<int, PlayerView>();
        private readonly Dictionary<int, GameObject> _projectiles = new Dictionary<int, GameObject>();
        private readonly List<InputCommand> _pendingInputs = new List<InputCommand>();
        private readonly List<int> _pendingIds = new List<int>();
        private readonly List<int> _offlineBotIds = new List<int>();
        private readonly HashSet<int> _seenBuffer = new HashSet<int>();
        private readonly List<int> _removeBuffer = new List<int>();
        private readonly InputCommand[] _offlineInputs = new InputCommand[4];
        private readonly int[] _offlineInputIds = new int[4];

        private int _localPlayerId;
        private uint _clientTick;
        private float _tickAccumulator;
        private float _lastSnapshotTime;
        private string _statusKey = "connecting";
        private string _statusSuffix = "";
        private bool _showConnectionPanel;
        private bool _offlineTrialMode;
        private bool _aiAutopilot;
        private bool _showLangRestartDialog;

        private async void Start()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Loc.LoadSavedLanguage();
            if (PlayerPrefs.HasKey(PrefServerUrl))
            {
                string savedUrl = PlayerPrefs.GetString(PrefServerUrl);
                if (!string.IsNullOrWhiteSpace(savedUrl)) serverUrl = savedUrl;
            }
            if (PlayerPrefs.HasKey(PrefPlayerName))
            {
                string savedName = PlayerPrefs.GetString(PrefPlayerName);
                if (!string.IsNullOrWhiteSpace(savedName)) playerName = savedName;
            }

            _input = new InputCollector();
            _prediction = new PredictionBuffer();
            _latestSnapshot = new GameState();
            _previousSnapshot = new GameState();
            _offlineState = new GameState();
            _watchdog = new ClientWatchdog();
            _audio = gameObject.AddComponent<ProceduralAudio>();
            _vfx = gameObject.AddComponent<VfxManager>();
            _touchOverlay = new TouchControlsOverlay();
            _minimap = new MinimapOverlay();

            if (startOfflineTrialOnAwake ||
                (Application.isMobilePlatform &&
                    (string.IsNullOrWhiteSpace(serverUrl) || ServerUrlPolicy.IsLoopbackWebSocketUrl(serverUrl))))
            {
                // Explicit startup selection also makes the same offline path testable in Editor/CI.
                // A mobile build with no production endpoint stays in the local offline trial.
                StartOfflineAiTrial();
                _showConnectionPanel = true;
                return;
            }

            if (string.IsNullOrWhiteSpace(serverUrl))
            {
                _statusKey = "offline_err";
                _statusSuffix = "Enter a server URL. Mobile builds require wss://; ws:// is allowed only for desktop development.";
                _showConnectionPanel = true;
                return;
            }

            await ConnectAsync();
        }

        private void StartOfflineAiTrial()
        {
            if (_net != null)
            {
                _net.Dispose();
                _net = null;
            }

            _offlineTrialMode = true;
            _pendingInputs.Clear();
            _pendingIds.Clear();
            _offlineBotIds.Clear();

            Simulation.Reset(_offlineState);
            Simulation.TryAddPlayer(_offlineState, out _localPlayerId);
            for (int i = 0; i < 3; i++)
            {
                if (Simulation.TryAddPlayer(_offlineState, out int botId))
                {
                    _offlineBotIds.Add(botId);
                }
            }

            _previousSnapshot.CopyFrom(_offlineState);
            _latestSnapshot.CopyFrom(_offlineState);
            _prediction.Reset(_offlineState);
            _clientTick = _offlineState.Tick;
            _statusKey = "offline_status";
            _statusSuffix = "";
        }

        private async System.Threading.Tasks.Task ConnectAsync()
        {
            _offlineTrialMode = false;
            if (_net != null)
            {
                _net.Dispose();
                _net = null;
            }

            bool isEditor = Application.isEditor;
            bool isDevelopmentBuild = Debug.isDebugBuild;
            bool isMobilePlatform = Application.isMobilePlatform;
            if (!ServerUrlPolicy.IsAllowedWebSocketUrl(
                serverUrl, isEditor, isDevelopmentBuild, isMobilePlatform))
            {
                _statusKey = "offline_err";
                _statusSuffix = "Invalid server URL. Mobile builds require wss://; ws:// is allowed only for desktop development.";
                _showConnectionPanel = true;
                return;
            }

            _localPlayerId = 0;
            _pendingInputs.Clear();
            _pendingIds.Clear();
            _statusKey = "connecting";
            _statusSuffix = "";
            _net = new UnityWebSocketClient
            {
                ServerUrl = serverUrl,
                PlayerName = playerName,
                IsEditor = isEditor,
                IsDevelopmentBuild = isDevelopmentBuild,
                IsMobilePlatform = isMobilePlatform
            };

            try
            {
                await _net.ConnectAsync();
                PlayerPrefs.SetString(PrefServerUrl, serverUrl);
                PlayerPrefs.SetString(PrefPlayerName, playerName);
                PlayerPrefs.Save();
                _statusKey = "connected_wait";
                _statusSuffix = "";
            }
            catch (Exception ex)
            {
                _statusKey = "offline_err";
                _statusSuffix = ex.GetType().Name;
                // Never include the configured URL or raw exception message: either may contain credentials.
                Debug.LogError("[ArenaStrike] Could not connect to configured server endpoint (" + ex.GetType().Name + ").");
            }
        }

        private void OnDestroy()
        {
            if (_net != null) _net.Dispose();
        }

        private void Update()
        {
            _watchdog.CheckFrameHealth(Time.deltaTime, Time.time, !_offlineTrialMode && _net != null && _net.IsConnected);

            if (_offlineTrialMode)
            {
                AdvanceOfflineTrialTick();
                RenderPlayers();
                RenderProjectiles();
                return;
            }

            if (_net == null) return;
            DrainIncoming();
            AdvanceTick();
            RenderPlayers();
            RenderProjectiles();
        }

        private void OnGUI()
        {
            float scale = PrepareGuiScale();
            DrawMenuAndStatus();
            if (_showConnectionPanel) DrawConnectionPanel();
            DrawLocalHud();
            DrawMinimap(scale);
            DrawScoreboard(scale);
            DrawTouchOverlay(scale);
            DrawLanguageRestartDialog(scale);
            DrawRespawnIndicator(scale);
            DrawKillFeed(scale);
        }

        private float PrepareGuiScale()
        {
            if (_arabicFont == null) _arabicFont = ArabicText.CreateArabicFont(14);
            if (_arabicFont != null) GUI.skin.font = _arabicFont;
            float scale = Mathf.Max(1f, Screen.dpi > 0 ? Screen.dpi / 160f : 1f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            return scale;
        }

        private void DrawMenuAndStatus()
        {
            if (GUI.Button(new Rect(10f, 10f, 100f, 32f), Loc.T(_showConnectionPanel ? "hide" : "menu")))
                _showConnectionPanel = !_showConnectionPanel;

            if (GUI.Button(new Rect(116f, 10f, 130f, 32f), Loc.T(_aiAutopilot ? "ai_on" : "ai_off")))
                _aiAutopilot = !_aiAutopilot;

            GUI.Label(new Rect(254f, 14f, 420f, 28f),
                Loc.T(_statusKey) + _statusSuffix + " | " + Loc.T("watchdog_lbl") + " " + (Loc.IsRtl ? ArabicText.Fix(_watchdog.LatestAlert) : _watchdog.LatestAlert) + " (" + _watchdog.AlertCount + ")");
        }

        private void DrawConnectionPanel()
        {
            GUI.Box(new Rect(10f, 48f, 330f, 208f), Loc.T("panel_title"));
            GUI.Label(new Rect(20f, 72f, 80f, 24f), Loc.T("url"));
            serverUrl = GUI.TextField(new Rect(80f, 72f, 248f, 24f), serverUrl);
            GUI.Label(new Rect(20f, 102f, 80f, 24f), Loc.T("name"));
            playerName = GUI.TextField(new Rect(80f, 102f, 248f, 24f), playerName);
            if (GUI.Button(new Rect(20f, 136f, 150f, 30f), Loc.T("connect_online")))
                _ = ConnectAsync();
            if (GUI.Button(new Rect(178f, 136f, 150f, 30f), Loc.T("offline_trial")))
                StartOfflineAiTrial();

            string langLabel = Loc.HasPendingLanguageChange ? Loc.T("lang_btn") + " (" + Loc.PendingLanguage + ")" : Loc.T("lang_btn");
            if (GUI.Button(new Rect(20f, 172f, 308f, 28f), langLabel))
            {
                Loc.CyclePendingLanguage();
                _showLangRestartDialog = Loc.HasPendingLanguageChange;
            }
            GUI.Label(new Rect(20f, 206f, 308f, 38f),
                Loc.T(Application.isMobilePlatform && serverUrl.StartsWith("ws://") ? "wss_hint" : "touch_hint"));
        }

        private void DrawLocalHud()
        {
            if (_localPlayerId == 0 || _latestSnapshot == null || !_latestSnapshot.TryGetPlayer(_localPlayerId, out PlayerState hudP))
                return;

            string stanceName = hudP.Stance == GameConfig.StanceCrouch ? Loc.T("crouch") : (hudP.Stance == GameConfig.StanceProne ? Loc.T("prone") : Loc.T("stand"));
            string wpnName = hudP.Weapon == GameConfig.WeaponBurst ? Loc.T("burst") : Loc.T("rifle");
            GUI.Label(new Rect(10f, 48f, 360f, 24f),
                Loc.T("ammo") + ": " + hudP.Ammo + "/" + GameConfig.MagazineSize + " | " + wpnName + " | " + stanceName + " | " + Loc.T("stam") + ": " + hudP.Stamina);
        }

        private void DrawMinimap(float scale)
        {
            if (_minimap != null && !_showConnectionPanel)
                _minimap.Draw(_latestSnapshot, _localPlayerId, scale);
        }

        private void DrawScoreboard(float scale)
        {
            if (_latestSnapshot == null || _latestSnapshot.PlayerCount <= 0)
                return;

            float rightX = (Screen.width / scale) - 185f;
            float boxH = 26f + _latestSnapshot.PlayerCount * 20f;
            GUI.Box(new Rect(rightX, 10f, 175f, boxH), Loc.T("scoreboard"));
            for (int i = 0; i < _latestSnapshot.PlayerCount; i++)
            {
                PlayerState ps = _latestSnapshot.Players[i];
                string tag = ps.Id == _localPlayerId ? "*P" + ps.Id : "P" + ps.Id;
                GUI.Label(new Rect(rightX + 8f, 32f + i * 20f, 160f, 20f),
                    tag + "  HP:" + ps.Health + "  " + ps.Kills + "/" + ps.Deaths);
            }
        }

        private void DrawTouchOverlay(float scale)
        {
            if (_touchOverlay != null && !_aiAutopilot && !_showLangRestartDialog)
                _touchOverlay.Draw(_input, scale);
        }

        private void DrawLanguageRestartDialog(float scale)
        {
            if (!_showLangRestartDialog)
                return;

            float dw = 330f;
            float dh = 104f;
            float dx = (Screen.width / scale) * 0.5f - dw * 0.5f;
            float dy = (Screen.height / scale) * 0.35f;
            GUI.Box(new Rect(dx, dy, dw, dh), Loc.T("lang_restart_title"));
            if (GUI.Button(new Rect(dx + 12f, dy + 44f, 118f, 38f), Loc.T("restart_now")))
            {
                _showLangRestartDialog = false;
                Loc.ApplyPendingLanguageForRestart();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            if (GUI.Button(new Rect(dx + 138f, dy + 44f, 86f, 38f), Loc.T("later")))
                _showLangRestartDialog = false;
            if (GUI.Button(new Rect(dx + 232f, dy + 44f, 86f, 38f), Loc.T("cancel")))
            {
                Loc.CancelPendingLanguage();
                _showLangRestartDialog = false;
            }
        }

        private void DrawRespawnIndicator(float scale)
        {
            if (_localPlayerId == 0 || _latestSnapshot == null || !_latestSnapshot.TryGetPlayer(_localPlayerId, out PlayerState localP) || localP.Alive)
                return;

            float cx = (Screen.width / scale) * 0.5f - 85f;
            float cy = (Screen.height / scale) * 0.45f;
            GUI.Box(new Rect(cx, cy, 170f, 34f), Loc.T("respawning"));
        }

        private void DrawKillFeed(float scale)
        {
            if (_killFeed.Count <= 0)
                return;

            float baseY = (Screen.height / scale) - 24f - _killFeed.Count * 18f;
            for (int i = 0; i < _killFeed.Count; i++)
                GUI.Label(new Rect(12f, baseY + i * 18f, 280f, 20f), _killFeed[i]);
        }

        private void ProcessEvents(GameState state)
        {
            for (int i = 0; i < state.EventCount; i++)
            {
                GameEvent ev = state.Events[i];
                if (ev.Type == GameEvent.Kill)
                {
                    if (_audio != null) _audio.PlayKill();
                    if (_vfx != null && _views.TryGetValue(ev.PlayerId, out PlayerView pv)) _vfx.SpawnBurst(pv.transform.position, Color.red, 18);
                    if (_killFeed.Count >= 4) _killFeed.RemoveAt(0);
                    _killFeed.Add("P" + ev.OtherId + " " + Loc.T("eliminated") + ev.PlayerId);
                }
                else if (ev.Type == GameEvent.Respawn)
                {
                    if (_audio != null && ev.PlayerId == _localPlayerId) _audio.PlayRespawn();
                }
            }
        }

        private InputCommand CollectLocalOrAutopilotInput(uint tick)
        {
            if (_aiAutopilot && _localPlayerId != 0)
            {
                GameState source = _offlineTrialMode ? _offlineState : _latestSnapshot;
                return BotBrain.Decide(source, _localPlayerId);
            }
            return _input.Collect(tick);
        }

        private void AdvanceOfflineTrialTick()
        {
            _tickAccumulator += Time.deltaTime;
            float tickSeconds = 1f / GameConfig.TickRate;
            while (_tickAccumulator >= tickSeconds)
            {
                _tickAccumulator -= tickSeconds;
                _clientTick++;

                int count = 0;
                _offlineInputs[count] = CollectLocalOrAutopilotInput(_clientTick);
                _offlineInputIds[count] = _localPlayerId;
                count++;

                for (int i = 0; i < _offlineBotIds.Count && count < _offlineInputs.Length; i++)
                {
                    int botId = _offlineBotIds[i];
                    _offlineInputs[count] = BotBrain.Decide(_offlineState, botId);
                    _offlineInputIds[count] = botId;
                    count++;
                }

                _previousSnapshot.CopyFrom(_latestSnapshot);
                Simulation.Step(_offlineState, _offlineInputs, _offlineInputIds, count);
                _latestSnapshot.CopyFrom(_offlineState);
                _prediction.Reset(_offlineState);
                _lastSnapshotTime = Time.time;
                _watchdog.MarkSnapshotReceived(Time.time);
                _watchdog.ValidateStateBounds(_offlineState);
                ProcessEvents(_offlineState);
            }
        }

        private void DrainIncoming()
        {
            string json;
            while (_net.TryDequeueIncoming(out json))
            {
                if (!Wire.TryGetMessageType(json, out string type)) continue;
                if (type == "welcome")
                {
                    if (Wire.TryDecodeWelcome(json, out int id, out uint tick))
                    {
                        _localPlayerId = id;
                        _clientTick = tick;
                        _statusKey = "online_player";
                        _statusSuffix = id.ToString();
                        _showConnectionPanel = false;
                        Debug.Log("[ArenaStrike] Joined as player " + id);
                    }
                    continue;
                }
                if (type == "snap")
                {
                    var snap = new GameState();
                    if (!Wire.TryDecodeSnapshot(json, snap)) continue;
                    _watchdog.MarkSnapshotReceived(Time.time);
                    _watchdog.ValidateStateBounds(snap);
                    ProcessEvents(snap);

                    if (_localPlayerId != 0 && _prediction.HasState)
                    {
                        int pIdx = _prediction.Predicted.FindPlayer(_localPlayerId);
                        int sIdx = snap.FindPlayer(_localPlayerId);
                        if (pIdx >= 0 && sIdx >= 0)
                        {
                            _watchdog.CheckPredictionError(
                                _prediction.Predicted.Players[pIdx].Position(),
                                snap.Players[sIdx].Position());
                        }
                    }

                    _previousSnapshot.CopyFrom(_latestSnapshot);
                    _latestSnapshot.CopyFrom(snap);
                    _lastSnapshotTime = Time.time;
                    _prediction.Reset(snap);
                    for (int i = _pendingInputs.Count - 1; i >= 0; i--)
                    {
                        if (_pendingInputs[i].Tick <= snap.Tick)
                        {
                            _pendingInputs.RemoveAt(i);
                            _pendingIds.RemoveAt(i);
                        }
                    }
                    if (_localPlayerId != 0 && _pendingInputs.Count > 0)
                    {
                        _prediction.Replay(
                            _pendingInputs.ToArray(),
                            _pendingIds.ToArray(),
                            _pendingInputs.Count,
                            _localPlayerId);
                    }
                    while (_pendingInputs.Count > GameConfig.InputHistorySize)
                    {
                        _pendingInputs.RemoveAt(0);
                        _pendingIds.RemoveAt(0);
                    }
                    continue;
                }
            }
        }

        private void AdvanceTick()
        {
            if (_localPlayerId == 0) return;
            if (!_net.IsConnected) return;
            _tickAccumulator += Time.deltaTime;
            float tickSeconds = 1f / GameConfig.TickRate;
            while (_tickAccumulator >= tickSeconds)
            {
                _tickAccumulator -= tickSeconds;
                _clientTick++;
                InputCommand input = CollectLocalOrAutopilotInput(_clientTick);
                _pendingInputs.Add(input);
                _pendingIds.Add(_localPlayerId);
                _net.Enqueue(Wire.EncodeInput(input));
            }
        }

        private void RenderPlayers()
        {
            float t = 0f;
            if (_latestSnapshot.Tick > _previousSnapshot.Tick)
            {
                float elapsed = Time.time - _lastSnapshotTime;
                t = elapsed / (1f / GameConfig.TickRate);
                if (t < 0f) t = 0f;
                if (t > 1f) t = 1f;
            }

            _seenBuffer.Clear();
            for (int i = 0; i < _latestSnapshot.PlayerCount; i++)
            {
                int id = _latestSnapshot.Players[i].Id;
                _seenBuffer.Add(id);
                PlayerView view = GetOrCreateView(id);
                if (id == _localPlayerId && _prediction.HasState)
                {
                    int pIdx = _prediction.Predicted.FindPlayer(id);
                    if (pIdx >= 0)
                    {
                        PlayerState p = _prediction.Predicted.Players[pIdx];
                        view.SetPosition(new Vec2(p.X, p.Y), true);
                        view.SetPosture(p.Stance, p.Lean, p.Health, GameConfig.PlayerMaxHealth);
                        view.SetAlive(p.Alive);
                        continue;
                    }
                }
                Vec2 to = _latestSnapshot.Players[i].Position();
                Vec2 from = to;
                for (int j = 0; j < _previousSnapshot.PlayerCount; j++)
                {
                    if (_previousSnapshot.Players[j].Id == id)
                    {
                        from = _previousSnapshot.Players[j].Position();
                        break;
                    }
                }
                int ix = (int)(from.X + (to.X - from.X) * t);
                int iy = (int)(from.Y + (to.Y - from.Y) * t);
                view.SetPosition(new Vec2(ix, iy), false);
                view.SetPosture(_latestSnapshot.Players[i].Stance, _latestSnapshot.Players[i].Lean, _latestSnapshot.Players[i].Health, GameConfig.PlayerMaxHealth);
                view.SetAlive(_latestSnapshot.Players[i].Alive);
            }

            _removeBuffer.Clear();
            foreach (int id in _views.Keys)
            {
                if (!_seenBuffer.Contains(id)) _removeBuffer.Add(id);
            }
            foreach (int id in _removeBuffer)
            {
                Destroy(_views[id].gameObject);
                _views.Remove(id);
            }
        }

        private void RenderProjectiles()
        {
            _seenBuffer.Clear();
            for (int i = 0; i < _latestSnapshot.ProjectileCount; i++)
            {
                ProjectileState pr = _latestSnapshot.Projectiles[i];
                _seenBuffer.Add(pr.Id);
                GameObject go;
                if (!_projectiles.TryGetValue(pr.Id, out go))
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    go.name = "Projectile_" + pr.Id;
                    go.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
                    Renderer r = go.GetComponent<Renderer>();
                    if (r != null) r.material.color = Color.yellow;
                    _projectiles[pr.Id] = go;
                    if (_audio != null) _audio.PlayShoot();
                }
                go.transform.position = new Vector3(pr.X / 100f, 0.5f, pr.Y / 100f);
            }

            _removeBuffer.Clear();
            foreach (int id in _projectiles.Keys)
            {
                if (!_seenBuffer.Contains(id)) _removeBuffer.Add(id);
            }
            foreach (int id in _removeBuffer)
            {
                if (_vfx != null && _projectiles[id] != null) _vfx.SpawnBurst(_projectiles[id].transform.position, Color.yellow, 6);
                Destroy(_projectiles[id]);
                _projectiles.Remove(id);
            }
        }

        private PlayerView GetOrCreateView(int playerId)
        {
            PlayerView view;
            if (_views.TryGetValue(playerId, out view)) return view;
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Player_" + playerId;
            go.transform.position = new Vector3(20f, 0.5f, 15f);
            view = go.AddComponent<PlayerView>();
            view.PlayerId = playerId;
            _views[playerId] = view;
            return go.GetComponent<PlayerView>();
        }
    }
}
