#if UNITY_EDITOR && UNITY_INCLUDE_TESTS
using ArenaStrike.Client.Editor;
using ArenaStrike.Core;
using UnityEditor;
using UnityEngine;
using NUnit.Framework;

namespace ArenaStrike.Client.Tests
{
    /// <summary>
    /// EditMode smoke test: the Unity client uses the exact same
    /// PredictionBuffer as the server tests. If this fails, the Core DLL
    /// in Assets/Plugins is stale - rebuild it (see Assets/Plugins/README.md).
    /// </summary>
    public class ClientPredictionTests
    {
        [Test]
        public void Prediction_Replay_MatchesDirectSimulation()
        {
            var server = new GameState();
            Simulation.Reset(server);
            Simulation.TryAddPlayer(server, out int p1);
            var idle = new InputCommand[0];
            var noIds = new int[0];
            for (int i = 0; i < 10; i++) Simulation.Step(server, idle, noIds, 0);

            var prediction = new PredictionBuffer();
            prediction.Reset(server);
            var inputs = new[]
            {
                new InputCommand(11, 1, 0, false),
                new InputCommand(12, 1, 0, false),
            };
            var ids = new[] { p1, p1 };
            prediction.Replay(inputs, ids, 2, p1);

            var direct = new GameState();
            direct.CopyFrom(server);
            var one = new InputCommand[1];
            var oneId = new[] { p1 };
            for (int i = 0; i < 2; i++)
            {
                one[0] = inputs[i];
                Simulation.Step(direct, one, oneId, 1);
            }
            int pIdx = prediction.Predicted.FindPlayer(p1);
            int dIdx = direct.FindPlayer(p1);
            Assert.AreEqual(direct.Players[dIdx].X, prediction.Predicted.Players[pIdx].X);
            Assert.AreEqual(direct.Players[dIdx].Y, prediction.Predicted.Players[pIdx].Y);
        }
    }

    public class GeneratedAssetStoreTests
    {
        private const string TestFolder = GeneratedAssetStore.RootFolder + "/__Tests";

        [SetUp]
        public void SetUp()
        {
            GeneratedAssetStore.EnsureFolder();
            if (AssetDatabase.IsValidFolder(TestFolder))
                AssetDatabase.DeleteAsset(TestFolder);
            string folderGuid = AssetDatabase.CreateFolder(GeneratedAssetStore.RootFolder, "__Tests");
            Assert.IsNotEmpty(folderGuid);
        }

        [TearDown]
        public void TearDown()
        {
            if (AssetDatabase.IsValidFolder(TestFolder))
                AssetDatabase.DeleteAsset(TestFolder);
        }

        [Test]
        public void GetOrCreateAsset_ReusesOwnedMaterial_AndPreservesGuid()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Assert.IsNotNull(shader, "The test requires a built-in or URP Lit shader.");

            const string path = TestFolder + "/Reused.mat";
            const string generatedName = "ArenaStrike_Generated_TestMaterial";
            bool factoryCalled = false;
            Material original = GeneratedAssetStore.GetOrCreateAsset<Material>(
                path, generatedName, () =>
                {
                    factoryCalled = true;
                    return new Material(shader);
                });
            original.color = Color.red;
            EditorUtility.SetDirty(original);
            AssetDatabase.SaveAssets();
            string originalGuid = AssetDatabase.AssetPathToGUID(path);
            UnityEngine.Object savedAsset = AssetDatabase.LoadMainAssetAtPath(path);
            CollectionAssert.Contains(
                AssetDatabase.GetLabels(savedAsset), GeneratedAssetStore.OwnershipLabel,
                "Ownership must be attached to the persisted asset, not only the factory instance.");
            CollectionAssert.Contains(AssetDatabase.GetLabels(savedAsset), generatedName);
            CollectionAssert.Contains(AssetDatabase.GetLabels(savedAsset), generatedName);

            Material reused = GeneratedAssetStore.GetOrCreateAsset<Material>(
                path, generatedName, () =>
                {
                    factoryCalled = true;
                    return new Material(shader);
                });

            Assert.IsFalse(factoryCalled, "An owned asset must be reused, not recreated.");
            Assert.IsNotNull(reused);
            Assert.AreEqual(originalGuid, AssetDatabase.AssetPathToGUID(path));
            Assert.AreEqual(Color.red, reused.color);
        }


        [Test]
        public void GetOrCreateAsset_ReusesOwnedTexture_AndPreservesGuid()
        {
            const string path = TestFolder + "/Texture.asset";
            const string generatedName = "ArenaStrike_Generated_TestTexture";
            Texture2D original = GeneratedAssetStore.GetOrCreateAsset<Texture2D>(
                path, generatedName, () => new Texture2D(4, 4, TextureFormat.RGBA32, false));
            original.SetPixel(0, 0, Color.green);
            original.Apply();
            EditorUtility.SetDirty(original);
            AssetDatabase.SaveAssets();
            string originalGuid = AssetDatabase.AssetPathToGUID(path);
            UnityEngine.Object savedAsset = AssetDatabase.LoadMainAssetAtPath(path);
            CollectionAssert.Contains(
                AssetDatabase.GetLabels(savedAsset), GeneratedAssetStore.OwnershipLabel,
                "Ownership must be attached to the persisted asset, not only the factory instance.");

            Texture2D reused = GeneratedAssetStore.GetOrCreateAsset<Texture2D>(
                path, generatedName, () => new Texture2D(4, 4, TextureFormat.RGBA32, false));

            Assert.IsNotNull(reused);
            Assert.AreEqual(originalGuid, AssetDatabase.AssetPathToGUID(path));
            Assert.AreEqual(Color.green, reused.GetPixel(0, 0));
        }

        [Test]
        public void GetOrCreateAsset_RefusesUnlabelledMatchingMaterial_AndPreservesItsContents()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Assert.IsNotNull(shader);

            const string path = TestFolder + "/Unlabelled.mat";
            const string generatedName = "ArenaStrike_Generated_TestMaterial";
            Material foreign = new Material(shader) { name = generatedName, color = Color.blue };
            AssetDatabase.CreateAsset(foreign, path);
            AssetDatabase.SaveAssets();
            string originalGuid = AssetDatabase.AssetPathToGUID(path);

            Assert.Throws<System.InvalidOperationException>(() =>
                GeneratedAssetStore.GetOrCreateAsset<Material>(
                    path, generatedName, () => new Material(shader)));

            Material preserved = AssetDatabase.LoadAssetAtPath<Material>(path);
            Assert.IsNotNull(preserved);
            Assert.AreEqual(Color.blue, preserved.color);
            Assert.AreEqual(originalGuid, AssetDatabase.AssetPathToGUID(path));
            CollectionAssert.DoesNotContain(AssetDatabase.GetLabels(preserved), GeneratedAssetStore.OwnershipLabel);
        }

        [Test]
        public void GetOrCreateAsset_RefusesForeignAsset_AndPreservesItsContents()
        {
            const string path = TestFolder + "/Foreign.asset";
            Texture2D foreign = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            foreign.SetPixel(0, 0, Color.magenta);
            foreign.Apply();
            AssetDatabase.CreateAsset(foreign, path);
            AssetDatabase.SaveAssets();
            string originalGuid = AssetDatabase.AssetPathToGUID(path);

            Assert.Throws<System.InvalidOperationException>(() =>
                GeneratedAssetStore.GetOrCreateAsset<Material>(
                    path, "ArenaStrike_Generated_Replacement", () => null));

            Texture2D preserved = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Assert.IsNotNull(preserved);
            Assert.AreEqual(Color.magenta, preserved.GetPixel(0, 0));
            Assert.AreEqual(originalGuid, AssetDatabase.AssetPathToGUID(path));
            CollectionAssert.DoesNotContain(
                AssetDatabase.GetLabels(preserved), GeneratedAssetStore.OwnershipLabel);
        }
    }
}
#endif