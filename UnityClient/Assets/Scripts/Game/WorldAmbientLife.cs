using System.Collections.Generic;
using UnityEngine;

namespace ArenaStrike.Client
{
    /// <summary>
    /// Animates ambient world life outside the combat arena perimeter
    /// (circling birds, patrolling perimeter vehicles/motorcycles, and
    /// stray animals/NPCs) purely client-side without affecting Core determinism.
    /// </summary>
    public sealed class WorldAmbientLife : MonoBehaviour
    {
        private readonly List<Transform> _birds = new List<Transform>();
        private readonly List<Transform> _patrolVehicles = new List<Transform>();
        private readonly List<Transform> _animals = new List<Transform>();

        public void RegisterBird(Transform t)
        {
            if (t != null) _birds.Add(t);
        }

        public void RegisterPatrolVehicle(Transform t)
        {
            if (t != null) _patrolVehicles.Add(t);
        }

        public void RegisterAnimal(Transform t)
        {
            if (t != null) _animals.Add(t);
        }

        private void Update()
        {
            float time = Time.time;

            // Circling birds high above the arena
            for (int i = 0; i < _birds.Count; i++)
            {
                Transform b = _birds[i];
                if (b == null) continue;
                float angle = time * (0.45f + i * 0.1f) + i * 2.1f;
                float radius = 16f + (i % 3) * 4f;
                Vector3 pos = new Vector3(
                    20f + Mathf.Cos(angle) * radius,
                    11f + Mathf.Sin(time * 2f + i) * 0.8f,
                    15f + Mathf.Sin(angle) * (radius * 0.75f));
                Vector3 dir = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                b.position = pos;
                if (dir.sqrMagnitude > 0.001f) b.rotation = Quaternion.LookRotation(dir, Vector3.up);
            }

            // Perimeter road patrol vehicles / motorcycles outside [-4..44, -4..34]
            for (int i = 0; i < _patrolVehicles.Count; i++)
            {
                Transform v = _patrolVehicles[i];
                if (v == null) continue;
                float laneZ = i % 2 == 0 ? -4.5f : 34.5f;
                float dirX = i % 2 == 0 ? 1f : -1f;
                float span = 64f;
                float x = Mathf.Repeat(time * (4.5f + i * 0.8f) + i * 17f, span) - 12f;
                if (dirX < 0f) x = 52f - (x + 12f);
                v.position = new Vector3(x, 0f, laneZ);
                v.rotation = Quaternion.Euler(0f, dirX > 0f ? 90f : -90f, 0f);
            }

            // Ambient animals pacing along outer sidewalks
            for (int i = 0; i < _animals.Count; i++)
            {
                Transform a = _animals[i];
                if (a == null) continue;
                float sideX = i % 2 == 0 ? -2.8f : 42.8f;
                float z = 15f + Mathf.Sin(time * 0.7f + i * 1.7f) * 10f;
                float dz = Mathf.Cos(time * 0.7f + i * 1.7f);
                a.position = new Vector3(sideX, 0f, z);
                a.rotation = Quaternion.Euler(0f, dz >= 0f ? 0f : 180f, 0f);
            }
        }
    }
}
