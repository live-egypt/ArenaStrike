using System.Collections.Generic;
using ArenaStrike.Core;
using UnityEngine;

namespace ArenaStrike.Client
{
    /// <summary>
    /// وكيل المراقبة على الهاتف لاكتشاف الأخطاء مبكراً:
    /// يراقب هبوط الإطارات، توقف اللقطات، تباعد التنبؤ، وسلامة حدود الساحة.
    /// </summary>
    public sealed class ClientWatchdog
    {
        private readonly List<string> _alerts = new List<string>();
        private float _lastSnapshotTime;
        private int _lowFpsFrames;
        private bool _snapshotStalled;

        public int AlertCount => _alerts.Count;
        public string LatestAlert => _alerts.Count > 0 ? _alerts[_alerts.Count - 1] : "سليم";
        public int PredictionDivergenceCount { get; private set; }
        public int FrameSpikeCount { get; private set; }

        public void MarkSnapshotReceived(float now)
        {
            _lastSnapshotTime = now;
            _snapshotStalled = false;
        }

        public void CheckFrameHealth(float deltaTime, float now, bool isOnlineConnected)
        {
            if (deltaTime > 0.05f)
            {
                _lowFpsFrames++;
                if (_lowFpsFrames == 15)
                {
                    FrameSpikeCount++;
                    RecordAlert("انخفاض الإطارات (<20 FPS)");
                }
            }
            else
            {
                _lowFpsFrames = 0;
            }

            if (isOnlineConnected && _lastSnapshotTime > 0f)
            {
                if ((now - _lastSnapshotTime) > 1.5f)
                {
                    // Alert once per stall episode; re-arms when a snapshot
                    // arrives, instead of logging every 1.5 s while stalled.
                    if (!_snapshotStalled)
                    {
                        _snapshotStalled = true;
                        RecordAlert("توقف اللقطات > 1.5ث");
                    }
                }
                else
                {
                    _snapshotStalled = false;
                }
            }
        }

        public void CheckPredictionError(Vec2 predictedPos, Vec2 authoritativePos)
        {
            long d2 = Vec2.DistanceSquared(predictedPos, authoritativePos);
            if (d2 > 300L * 300L)
            {
                PredictionDivergenceCount++;
                RecordAlert("تباعد التنبؤ > 3م");
            }
        }

        public void ValidateStateBounds(GameState state)
        {
            for (int i = 0; i < state.PlayerCount; i++)
            {
                PlayerState p = state.Players[i];
                if (p.X < 0 || p.X > GameConfig.ArenaWidthCm || p.Y < 0 || p.Y > GameConfig.ArenaHeightCm)
                {
                    RecordAlert("خروج عن الحدود للاعب #" + p.Id);
                    break;
                }
            }
        }

        private void RecordAlert(string message)
        {
            if (_alerts.Count >= 20) _alerts.RemoveAt(0);
            _alerts.Add(message);
            Debug.LogWarning("[ArenaStrike Watchdog] " + message);
        }
    }
}
