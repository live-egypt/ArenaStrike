using ArenaStrike.Core;
using UnityEngine;

namespace ArenaStrike.Client
{
    /// <summary>
    /// Renders one player with facing orientation, weapon barrel indicator,
    /// stance posture (Stand/Crouch/Prone), lateral lean tilt, and hit flash.
    /// </summary>
    public sealed class PlayerView : MonoBehaviour
    {
        public int PlayerId;
        private Renderer _renderer;
        private GameObject _barrel;
        private Vector3 _lastWorldPos;
        private bool _hasPos;
        private float _yawDegrees;
        private int _lastHealth = -1;
        private float _hitFlashUntil;

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _barrel.name = "WeaponBarrel";
            _barrel.transform.SetParent(transform, false);
            _barrel.transform.localPosition = new Vector3(0f, 0.15f, 0.65f);
            _barrel.transform.localScale = new Vector3(0.18f, 0.18f, 0.65f);
            Collider c = _barrel.GetComponent<Collider>();
            if (c != null) Destroy(c);
            Renderer br = _barrel.GetComponent<Renderer>();
            if (br != null) br.material.color = new Color(0.15f, 0.17f, 0.20f);
        }

        public void SetPosition(Vec2 pos, bool isLocal)
        {
            Vector3 nextPos = new Vector3(pos.X / 100f, 0.5f, pos.Y / 100f);
            if (_hasPos)
            {
                Vector3 delta = nextPos - _lastWorldPos;
                delta.y = 0f;
                if (delta.sqrMagnitude > 0.0001f)
                {
                    _yawDegrees = Quaternion.LookRotation(delta.normalized, Vector3.up).eulerAngles.y;
                }
            }
            transform.position = nextPos;
            _lastWorldPos = nextPos;
            _hasPos = true;

            if (_renderer != null)
            {
                if (Time.time < _hitFlashUntil)
                {
                    _renderer.material.color = Color.white;
                }
                else
                {
                    _renderer.material.color = isLocal ? new Color(0.18f, 0.85f, 0.45f) : new Color(0.92f, 0.28f, 0.28f);
                }
            }
        }

        public void SetPosture(int stance, int lean, int health, int maxHealth)
        {
            if (_lastHealth > 0 && health < _lastHealth)
            {
                _hitFlashUntil = Time.time + 0.12f;
            }
            _lastHealth = health;

            float hpRatio = maxHealth > 0 ? Mathf.Clamp01((float)health / maxHealth) : 1f;
            float width = 0.95f;
            float length = 0.95f;
            float height = 0.45f + 0.55f * hpRatio;

            if (stance == GameConfig.StanceCrouch)
            {
                height *= 0.65f;
                width = 0.85f;
            }
            else if (stance == GameConfig.StanceProne)
            {
                height *= 0.35f;
                length = 1.35f;
                width = 0.65f;
            }

            transform.localScale = new Vector3(width, height, length);
            float leanRoll = -lean * 18f;
            transform.rotation = Quaternion.Euler(0f, _yawDegrees, leanRoll);
        }

        public void SetAlive(bool alive)
        {
            gameObject.SetActive(alive);
        }
    }
}
