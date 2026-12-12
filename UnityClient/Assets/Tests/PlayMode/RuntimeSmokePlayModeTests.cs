#if UNITY_INCLUDE_TESTS
using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using ArenaStrike.Client;
using ArenaStrike.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ArenaStrike.Client.PlayModeTests
{
    public class RuntimeSmokePlayModeTests
    {
        [UnityTest]
        public IEnumerator ClientBootstrap_EntersOfflineTrial_AfterUnavailableLocalServer()
        {
            // Desktop Editor does not take the mobile-only automatic offline path.
            // Expect the deliberate localhost connection failure, then exercise
            // the same offline-trial transition used by the in-game menu.
            LogAssert.Expect(
                LogType.Error,
                new Regex(@"^\[ArenaStrike\] Could not connect to ws://localhost:8080/ws: .+$"));

            var camGo = new GameObject("Main Camera");
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();

            var go = new GameObject("ClientBootstrap");
            var bootstrap = go.AddComponent<ClientBootstrap>();
            bootstrap.serverUrl = "ws://localhost:8080/ws";

            // Allow Start() and its expected failed local connection to complete.
            for (int i = 0; i < 15; i++)
            {
                yield return null;
            }

            var offlineStart = typeof(ClientBootstrap).GetMethod(
                "StartOfflineAiTrial",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(offlineStart, "Offline trial entry point must remain available.");
            offlineStart.Invoke(bootstrap, null);

            var offlineMode = typeof(ClientBootstrap).GetField(
                "_offlineTrialMode",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(offlineMode, "Offline trial state must remain observable to this regression test.");
            Assert.IsTrue((bool)offlineMode.GetValue(bootstrap));

            Assert.AreEqual("ar", Loc.CurrentLanguage);
            Assert.IsNotNull(go.GetComponent<ProceduralAudio>());
            Assert.IsNotNull(go.GetComponent<VfxManager>());

            yield return null;

            Object.Destroy(go);
            Object.Destroy(camGo);
        }
    }
}
#endif
