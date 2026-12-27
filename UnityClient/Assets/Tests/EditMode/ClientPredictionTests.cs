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
            int factoryCalls = 0;
            Material original = GeneratedAssetStore.GetOrCreateAsset<Material>(
                path, generatedName, () =>
                {
                    factoryCalls++;
                    return new Material(shader);
                });
            original.color = Color.red;
            EditorUtility.SetDirty(original);
            AssetDatabase.SaveAssets();
            string originalGuid = AssetDatabase.AssetPathToGUID(path);
            UnityEngine.Object persisted = AssetDatabase.LoadMainAssetAtPath(path);
            CollectionAssert.Contains(AssetDatabase.GetLabels(persisted), GeneratedAssetStore.OwnershipLabel,
                "The ownership label must survive an AssetDatabase reload.");
            Assert.AreEqual("Reused", persisted.name,
                "Unity persists the native asset name from the file name, not the factory object's pre-save name.");

            Material reused = GeneratedAssetStore.GetOrCreateAsset<Material>(
                path, generatedName, () =>
                {
                    factoryCalls++;
                    return new Material(shader);
                });

            Assert.AreEqual(1, factoryCalls, "An owned asset must be reused without invoking the factory again.");
            CollectionAssert.Contains(AssetDatabase.GetLabels(reused), GeneratedAssetStore.GeneratedNameLabelPrefix + generatedName,
                "The requested logical generated name must be stored independently from Unity's native asset name.");
            Assert.IsTrue(original == reused, "Unity must resolve both references to the same native asset.");
            Assert.AreEqual(originalGuid, AssetDatabase.AssetPathToGUID(path));
            Assert.AreEqual(Color.red, reused.color);
        }


        [Test]
        public void GetOrCreateAsset_ReusesOwnedTexture_AndPreservesGuid()
        {
            const string path = TestFolder + "/Texture.asset";
            const string generatedName = "ArenaStrike_Generated_TestTexture";
            int factoryCalls = 0;
            Texture2D original = GeneratedAssetStore.GetOrCreateAsset<Texture2D>(
                path, generatedName, () =>
                {
                    factoryCalls++;
                    return new Texture2D(4, 4, TextureFormat.RGBA32, false);
                });
            original.SetPixel(0, 0, Color.green);
            original.Apply();
            EditorUtility.SetDirty(original);
            AssetDatabase.SaveAssets();
            string originalGuid = AssetDatabase.AssetPathToGUID(path);
            UnityEngine.Object persisted = AssetDatabase.LoadMainAssetAtPath(path);
            CollectionAssert.Contains(AssetDatabase.GetLabels(persisted), GeneratedAssetStore.OwnershipLabel,
                "The ownership label must survive an AssetDatabase reload.");
            Assert.AreEqual("Texture", persisted.name,
                "Unity persists the native asset name from the file name, not the factory object's pre-save name.");

            Texture2D reused = GeneratedAssetStore.GetOrCreateAsset<Texture2D>(
                path, generatedName, () =>
                {
                    factoryCalls++;
                    return new Texture2D(4, 4, TextureFormat.RGBA32, false);
                });

            Assert.AreEqual(1, factoryCalls, "An owned texture must be reused without invoking the factory again.");
            CollectionAssert.Contains(AssetDatabase.GetLabels(reused), GeneratedAssetStore.GeneratedNameLabelPrefix + generatedName,
                "The requested logical generated name must be stored independently from Unity's native asset name.");
            Assert.IsTrue(original == reused, "Unity must resolve both references to the same native asset.");
            Assert.AreEqual(originalGuid, AssetDatabase.AssetPathToGUID(path));
            Assert.AreEqual(Color.green, reused.GetPixel(0, 0));
        }

        [Test]
        public void GetOrCreateAsset_MigratesLegacyOwnershipLabel_AndPreservesGuid()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Assert.IsNotNull(shader);

            const string path = TestFolder + "/Legacy.mat";
            const string generatedName = "ArenaStrike_Generated_LegacyMaterial";
            Material legacy = new Material(shader) { color = Color.magenta };
            AssetDatabase.CreateAsset(legacy, path);
            UnityEngine.Object persisted = AssetDatabase.LoadMainAssetAtPath(path);
            AssetDatabase.SetLabels(persisted, new[] { GeneratedAssetStore.OwnershipLabel });
            AssetDatabase.SaveAssets();
            string originalGuid = AssetDatabase.AssetPathToGUID(path);

            Material reused = GeneratedAssetStore.GetOrCreateAsset<Material>(
                path, generatedName, () => new Material(shader));

            CollectionAssert.Contains(AssetDatabase.GetLabels(reused), GeneratedAssetStore.OwnershipLabel);
            CollectionAssert.Contains(AssetDatabase.GetLabels(reused),
                GeneratedAssetStore.GeneratedNameLabelPrefix + generatedName);
            Assert.IsTrue(legacy == reused, "Legacy owned assets must be migrated, not recreated.");
            Assert.AreEqual(originalGuid, AssetDatabase.AssetPathToGUID(path));
            Assert.AreEqual(Color.magenta, reused.color);
        }

        [Test]
        public void GetOrCreateAsset_RefusesOwnedAssetWithConflictingGeneratedName_AndPreservesItsContents()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Assert.IsNotNull(shader);

            const string path = TestFolder + "/ConflictingName.mat";
            Material owned = new Material(shader) { color = Color.yellow };
            AssetDatabase.CreateAsset(owned, path);
            UnityEngine.Object persisted = AssetDatabase.LoadMainAssetAtPath(path);
            AssetDatabase.SetLabels(persisted, new[]
            {
                GeneratedAssetStore.OwnershipLabel,
                GeneratedAssetStore.GeneratedNameLabelPrefix + "ArenaStrike_Generated_OtherAsset"
            });
            AssetDatabase.SaveAssets();
            string originalGuid = AssetDatabase.AssetPathToGUID(path);

            Assert.Throws<System.InvalidOperationException>(() =>
                GeneratedAssetStore.GetOrCreateAsset<Material>(
                    path, "ArenaStrike_Generated_RequestedAsset", () => new Material(shader)));

            Material preserved = AssetDatabase.LoadAssetAtPath<Material>(path);
            Assert.IsTrue(owned == preserved, "A conflicting owned asset must not be replaced.");
            Assert.AreEqual(originalGuid, AssetDatabase.AssetPathToGUID(path));
            Assert.AreEqual(Color.yellow, preserved.color);
            CollectionAssert.Contains(AssetDatabase.GetLabels(preserved),
                GeneratedAssetStore.GeneratedNameLabelPrefix + "ArenaStrike_Generated_OtherAsset");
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
            string originalName = AssetDatabase.LoadAssetAtPath<Material>(path).name;

            Assert.Throws<System.InvalidOperationException>(() =>
                GeneratedAssetStore.GetOrCreateAsset<Material>(
                    path, generatedName, () => new Material(shader)));

            Material preserved = AssetDatabase.LoadAssetAtPath<Material>(path);
            Assert.IsTrue(foreign == preserved, "The foreign asset must remain the same native Unity object.");
            Assert.AreEqual(originalName, preserved.name);
            Assert.AreEqual(Color.blue, preserved.color);
            Assert.AreEqual(originalGuid, AssetDatabase.AssetPathToGUID(path));
            CollectionAssert.DoesNotContain(AssetDatabase.GetLabels(preserved), GeneratedAssetStore.OwnershipLabel);
        }

        [Test]
        public void GetOrCreateAsset_RefusesForeignAssetOfDifferentType_AndPreservesItsContents()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Assert.IsNotNull(shader);

            const string path = TestFolder + "/Foreign.mat";
            Material foreign = new Material(shader) { name = "UserOwnedAsset", color = Color.cyan };
            AssetDatabase.CreateAsset(foreign, path);
            AssetDatabase.SaveAssets();
            string originalGuid = AssetDatabase.AssetPathToGUID(path);
            string originalName = AssetDatabase.LoadAssetAtPath<Material>(path).name;

            Assert.Throws<System.InvalidOperationException>(() =>
                GeneratedAssetStore.GetOrCreateAsset<Texture2D>(
                    path, "ArenaStrike_Generated_Replacement", () => new Texture2D(2, 2)));

            Material preserved = AssetDatabase.LoadAssetAtPath<Material>(path);
            Assert.IsTrue(foreign == preserved, "The foreign asset must remain the same native Unity object.");
            Assert.AreEqual(originalName, preserved.name);
            Assert.AreEqual(Color.cyan, preserved.color);
            Assert.AreEqual(originalGuid, AssetDatabase.AssetPathToGUID(path));
        }
    }
}
#endif