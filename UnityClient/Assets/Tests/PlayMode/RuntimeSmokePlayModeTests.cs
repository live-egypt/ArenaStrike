#if UNITY_INCLUDE_TESTS
using System.Collections;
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
        public IEnumerator ClientBootstrap_RunsOfflineTrial_WithoutErrors()
        {
            var camGo = new GameObject("Main Camera");
            camGo.AddComponent<Camera>();

            var go = new GameObject("ClientBootstrap");
            var bootstrap = go.AddComponent<ClientBootstrap>();
            bootstrap.serverUrl = "ws://localhost:8080/ws";

            // Let Start() + 15 Update frames run
            for (int i = 0; i < 15; i++)
            {
                yield return null;
            }

            Assert.AreEqual("ar", Loc.CurrentLanguage);
            Assert.IsNotNull(go.GetComponent<ProceduralAudio>());
            Assert.IsNotNull(go.GetComponent<VfxManager>());

            Object.Destroy(go);
            Object.Destroy(camGo);
        }
    }
}
#endif
