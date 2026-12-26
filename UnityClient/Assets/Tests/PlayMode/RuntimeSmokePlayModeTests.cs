#if UNITY_INCLUDE_TESTS
using System.Collections;
using ArenaStrike.Client;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ArenaStrike.Client.PlayModeTests
{
    public class RuntimeSmokePlayModeTests
    {
        [UnityTest]
        public IEnumerator ClientBootstrap_RunsOfflineTrial_WithoutErrors()
        {
            var camGo = new GameObject("Main Camera");
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();

            var go = new GameObject("ClientBootstrap");
            var bootstrap = go.AddComponent<ClientBootstrap>();
            bootstrap.serverUrl = "ws://localhost:8080/ws";
            bootstrap.startOfflineTrialOnAwake = true;

            // Start() initializes the client and enters the same offline path used by the mobile fallback.
            yield return null;

            Assert.AreEqual("ar", Loc.CurrentLanguage);
            Assert.IsTrue(bootstrap.IsOfflineTrialActive, "The test must exercise the offline simulation, not a failed network connection.");
            Assert.AreEqual(4, bootstrap.OfflinePlayerCount, "Offline trial should contain the local player and three deterministic bots.");
            Assert.IsNotNull(go.GetComponent<ProceduralAudio>());
            Assert.IsNotNull(go.GetComponent<VfxManager>());

            uint initialTick = bootstrap.CurrentClientTick;
            int frames = 0;
            while (bootstrap.CurrentClientTick == initialTick && frames < 120)
            {
                frames++;
                yield return null;
            }

            Assert.Greater(bootstrap.CurrentClientTick, initialTick, "Offline simulation must advance at least one authoritative local tick.");

            Object.Destroy(go);
            Object.Destroy(camGo);
            yield return null;
        }
    }
}
#endif
