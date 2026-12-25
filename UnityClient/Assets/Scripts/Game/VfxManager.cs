using UnityEngine;

namespace ArenaStrike.Client
{
    /// <summary>
    /// Spawns lightweight procedural ParticleSystem bursts for projectile
    /// impacts and player eliminations with zero external VFX assets.
    /// </summary>
    public sealed class VfxManager : MonoBehaviour
    {
        public void SpawnBurst(Vector3 worldPos, Color color, int count)
        {
            GameObject go = new GameObject("VfxBurst");
            go.transform.position = worldPos;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.duration = 0.35f;
            main.loop = false;
            main.startLifetime = 0.35f;
            main.startSpeed = 4.5f;
            main.startSize = 0.22f;
            main.startColor = color;
            main.stopAction = ParticleSystemStopAction.Destroy;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;

            ps.Emit(count);
        }
    }
}
