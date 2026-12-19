using UnityEngine;

namespace ArenaStrike.Client
{
    /// <summary>
    /// Synthesizes lightweight procedural sound effects at runtime using
    /// AudioClip.Create + SetData so the client has audio feedback with
    /// zero external binary audio assets.
    /// </summary>
    public sealed class ProceduralAudio : MonoBehaviour
    {
        private const int SampleRate = 22050;
        private AudioSource _source;
        private AudioClip _shootClip;
        private AudioClip _killClip;
        private AudioClip _respawnClip;

        private void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;

            _shootClip = BuildSweepClip("SFX_Shoot", 0.09f, 780f, 240f, 0.25f);
            _killClip = BuildSweepClip("SFX_Kill", 0.22f, 320f, 90f, 0.35f);
            _respawnClip = BuildSweepClip("SFX_Respawn", 0.18f, 330f, 660f, 0.25f);
        }

        public void PlayShoot()
        {
            if (_source != null && _shootClip != null) _source.PlayOneShot(_shootClip);
        }

        public void PlayKill()
        {
            if (_source != null && _killClip != null) _source.PlayOneShot(_killClip);
        }

        public void PlayRespawn()
        {
            if (_source != null && _respawnClip != null) _source.PlayOneShot(_respawnClip);
        }

        private void OnDestroy()
        {
            // Runtime-created clips are not scene assets; release them when the
            // host object is destroyed (e.g. scene reload on language change).
            if (_shootClip != null) Destroy(_shootClip);
            if (_killClip != null) Destroy(_killClip);
            if (_respawnClip != null) Destroy(_respawnClip);
        }

        private static AudioClip BuildSweepClip(string name, float durationSec, float startHz, float endHz, float volume)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(SampleRate * durationSec));
            float[] samples = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float env = 1f - t; // Linear decay
                samples[i] = Mathf.Sin(phase) * env * volume;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
