using System;
using System.IO;
using ArenaStrike.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaStrike.Client.Editor
{
    /// <summary>
    /// Generates Assets/Scenes/Arena.unity with a complete 3D tactical city world:
    ///   - Tactical grid arena floor (40m x 30m) + 4 cover bunkers
    ///   - Surrounding asphalt roads, sidewalks, streetlamps, and trees
    ///   - Multi-story buildings with procedural window facades and rooftops
    ///   - Cars, tactical trucks, and motorcycles (parked + patrolling)
    ///   - Spectator NPCs, pacing dogs, and circling birds (via WorldAmbientLife)
    /// </summary>
    public static class SetupArenaScene
    {
        public const string ArenaScenePath = "Assets/Scenes/Arena.unity";

        [MenuItem("ArenaStrike/Setup Arena Scene")]
        public static void Setup()
        {
            GeneratedAssetStore.EnsureFolder();
            _assetCounter = 0;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // 1. Outer City Asphalt Base (80m x 60m)
            GameObject cityBase = GameObject.CreatePrimitive(PrimitiveType.Plane);
            cityBase.name = "CityAsphalt";
            cityBase.transform.position = new Vector3(20f, -0.05f, 15f);
            cityBase.transform.localScale = new Vector3(8f, 1f, 6f);
            SetMaterial(cityBase, CreateTintedMaterial(new Color(0.08f, 0.09f, 0.11f)));

            // 2. Arena Tactical Grid Floor (40m x 30m)
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = new Vector3(20f, 0f, 15f);
            ground.transform.localScale = new Vector3(4f, 1f, 3f);
            Material gridMat = CreateGridMaterial();
            if (gridMat != null)
            {
                gridMat.mainTextureScale = new Vector2(20f, 15f);
                SetMaterial(ground, gridMat);
            }

            // 3. Perimeter Arena Walls
            Material wallMat = CreateTintedMaterial(new Color(0.24f, 0.34f, 0.48f));
            CreateBox("Wall_North", new Vector3(20f, 0.5f, 30.25f), new Vector3(41f, 1f, 0.5f), wallMat);
            CreateBox("Wall_South", new Vector3(20f, 0.5f, -0.25f), new Vector3(41f, 1f, 0.5f), wallMat);
            CreateBox("Wall_East", new Vector3(40.25f, 0.5f, 15f), new Vector3(0.5f, 1f, 30f), wallMat);
            CreateBox("Wall_West", new Vector3(-0.25f, 0.5f, 15f), new Vector3(0.5f, 1f, 30f), wallMat);

            // 4. Four Tactical Cover Bunkers (1:1 with GameConfig.Obstacles)
            Material coverMat = CreateTintedMaterial(new Color(0.28f, 0.36f, 0.46f));
            Material trimMat = CreateTintedMaterial(new Color(0.85f, 0.55f, 0.15f));
            int obsCount = GameConfig.Obstacles.GetLength(0);
            for (int i = 0; i < obsCount; i++)
            {
                float xMin = GameConfig.Obstacles[i, 0] / 100f;
                float yMin = GameConfig.Obstacles[i, 1] / 100f;
                float xMax = GameConfig.Obstacles[i, 2] / 100f;
                float yMax = GameConfig.Obstacles[i, 3] / 100f;
                Vector3 pos = new Vector3((xMin + xMax) * 0.5f, 0.6f, (yMin + yMax) * 0.5f);
                Vector3 scale = new Vector3(xMax - xMin, 1.2f, yMax - yMin);
                CreateBox("Cover_" + i, pos, scale, coverMat);
                CreateBox("CoverRoof_" + i, pos + new Vector3(0f, 0.65f, 0f), new Vector3(scale.x * 0.9f, 0.12f, scale.z * 0.9f), trimMat);
            }

            // 5. Multi-story Urban Buildings around the perimeter
            Material facadeMat = CreateBuildingFacadeMaterial();
            Material roofMat = CreateTintedMaterial(new Color(0.18f, 0.20f, 0.24f));
            CreateMultiStoryBuilding("Building_NW", new Vector3(-8f, 0f, 36f), 4, 8f, 7f, facadeMat, roofMat);
            CreateMultiStoryBuilding("Building_N1", new Vector3(10f, 0f, 40f), 5, 10f, 6f, facadeMat, roofMat);
            CreateMultiStoryBuilding("Building_NE", new Vector3(48f, 0f, 37f), 3, 7f, 7f, facadeMat, roofMat);
            CreateMultiStoryBuilding("Building_SW", new Vector3(-8f, 0f, -9f), 3, 8f, 6f, facadeMat, roofMat);
            CreateMultiStoryBuilding("Building_S1", new Vector3(28f, 0f, -10f), 4, 9f, 6f, facadeMat, roofMat);
            CreateMultiStoryBuilding("Building_E1", new Vector3(49f, 0f, 15f), 4, 7f, 11f, facadeMat, roofMat);

            // 6. Trees & Streetlamps outside combat walls
            for (int i = 0; i < 6; i++)
            {
                float z = 3f + i * 5f;
                CreateTree("Tree_W_" + i, new Vector3(-2.2f, 0f, z));
                CreateTree("Tree_E_" + i, new Vector3(42.2f, 0f, z));
            }

            // 7. Ambient Life Controller + Vehicles, Motorcycles, NPCs, Animals, Birds
            GameObject bootstrap = new GameObject("ClientBootstrap");
            bootstrap.AddComponent<ClientBootstrap>();
            WorldAmbientLife ambient = bootstrap.AddComponent<WorldAmbientLife>();

            // Patrolling cars & motorcycles on outer roads
            ambient.RegisterPatrolVehicle(CreateCar("PatrolCar_1", new Vector3(0f, 0f, -4.5f), new Color(0.20f, 0.45f, 0.85f)).transform);
            ambient.RegisterPatrolVehicle(CreateMotorcycle("PatrolMoto_1", new Vector3(20f, 0f, 34.5f), new Color(0.90f, 0.35f, 0.15f)).transform);
            ambient.RegisterPatrolVehicle(CreateCar("PatrolTruck_2", new Vector3(35f, 0f, -4.5f), new Color(0.35f, 0.55f, 0.35f)).transform);

            // Parked vehicles & motorcycle near sidewalks
            CreateCar("ParkedCar_NE", new Vector3(44f, 0f, 28f), new Color(0.75f, 0.75f, 0.80f));
            CreateMotorcycle("ParkedMoto_SW", new Vector3(-3.5f, 0f, 2f), new Color(0.95f, 0.75f, 0.15f));

            // Spectator NPCs outside walls
            CreateSpectatorNpc("Spectator_1", new Vector3(-2.5f, 0f, 14f), new Color(0.25f, 0.65f, 0.90f));
            CreateSpectatorNpc("Spectator_2", new Vector3(-2.5f, 0f, 16f), new Color(0.90f, 0.60f, 0.25f));
            CreateSpectatorNpc("Spectator_3", new Vector3(42.5f, 0f, 11f), new Color(0.75f, 0.35f, 0.85f));

            // Animals (dogs pacing sidewalks + birds circling overhead)
            ambient.RegisterAnimal(CreateDog("Dog_W", new Vector3(-2.8f, 0f, 8f), new Color(0.55f, 0.38f, 0.22f)).transform);
            ambient.RegisterAnimal(CreateDog("Dog_E", new Vector3(42.8f, 0f, 20f), new Color(0.35f, 0.28f, 0.22f)).transform);
            for (int b = 0; b < 4; b++)
            {
                ambient.RegisterBird(CreateBird("Bird_" + b).transform);
            }

            // 8. Camera: top-down tactical angle showing arena + immediate city perimeter
            Camera cam = UnityEngine.Object.FindFirstObjectByType<Camera>();
            if (cam != null)
            {
                cam.transform.position = new Vector3(20f, 32f, 11f);
                cam.transform.rotation = Quaternion.Euler(78f, 0f, 0f);
                cam.orthographic = false;
                cam.fieldOfView = 55f;
                cam.backgroundColor = new Color(0.06f, 0.08f, 0.11f);
                cam.clearFlags = CameraClearFlags.SolidColor;
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ArenaScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ArenaScenePath, true)
            };
            Debug.Log("[ArenaStrike] Full 3D city arena world saved: " + ArenaScenePath);
        }

        private static void CreateMultiStoryBuilding(string name, Vector3 basePos, int floors, float width, float depth, Material facadeMat, Material roofMat)
        {
            GameObject root = new GameObject(name);
            root.transform.position = basePos;
            float floorHeight = 2.6f;
            float totalH = floors * floorHeight;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, totalH * 0.5f, 0f);
            body.transform.localScale = new Vector3(width, totalH, depth);
            SetMaterial(body, facadeMat);

            GameObject roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.transform.SetParent(root.transform, false);
            roof.transform.localPosition = new Vector3(0f, totalH + 0.15f, 0f);
            roof.transform.localScale = new Vector3(width + 0.3f, 0.3f, depth + 0.3f);
            SetMaterial(roof, roofMat);

            GameObject hvac = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hvac.transform.SetParent(root.transform, false);
            hvac.transform.localPosition = new Vector3(width * 0.2f, totalH + 0.65f, 0f);
            hvac.transform.localScale = new Vector3(1.6f, 0.7f, 1.4f);
            SetMaterial(hvac, roofMat);
        }

        private static GameObject CreateCar(string name, Vector3 pos, Color bodyColor)
        {
            GameObject root = new GameObject(name);
            root.transform.position = pos;
            Material bodyMat = CreateTintedMaterial(bodyColor);
            Material darkMat = CreateTintedMaterial(new Color(0.12f, 0.13f, 0.15f));
            Material glassMat = CreateTintedMaterial(new Color(0.55f, 0.78f, 0.92f));

            CreateChildBox(root, "Chassis", new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.55f, 3.8f), bodyMat);
            CreateChildBox(root, "Cabin", new Vector3(0f, 0.95f, -0.2f), new Vector3(1.5f, 0.55f, 1.9f), glassMat);
            CreateChildBox(root, "Wheel_FL", new Vector3(-0.9f, 0.25f, 1.2f), new Vector3(0.25f, 0.5f, 0.5f), darkMat);
            CreateChildBox(root, "Wheel_FR", new Vector3(0.9f, 0.25f, 1.2f), new Vector3(0.25f, 0.5f, 0.5f), darkMat);
            CreateChildBox(root, "Wheel_RL", new Vector3(-0.9f, 0.25f, -1.2f), new Vector3(0.25f, 0.5f, 0.5f), darkMat);
            CreateChildBox(root, "Wheel_RR", new Vector3(0.9f, 0.25f, -1.2f), new Vector3(0.25f, 0.5f, 0.5f), darkMat);
            return root;
        }

        private static GameObject CreateMotorcycle(string name, Vector3 pos, Color bodyColor)
        {
            GameObject root = new GameObject(name);
            root.transform.position = pos;
            Material bodyMat = CreateTintedMaterial(bodyColor);
            Material darkMat = CreateTintedMaterial(new Color(0.12f, 0.13f, 0.15f));

            CreateChildBox(root, "Frame", new Vector3(0f, 0.55f, 0f), new Vector3(0.35f, 0.45f, 1.5f), bodyMat);
            CreateChildBox(root, "Handlebar", new Vector3(0f, 0.95f, 0.55f), new Vector3(0.85f, 0.12f, 0.12f), darkMat);
            CreateChildBox(root, "Wheel_F", new Vector3(0f, 0.3f, 0.7f), new Vector3(0.18f, 0.6f, 0.6f), darkMat);
            CreateChildBox(root, "Wheel_R", new Vector3(0f, 0.3f, -0.7f), new Vector3(0.18f, 0.6f, 0.6f), darkMat);
            return root;
        }

        private static void CreateSpectatorNpc(string name, Vector3 pos, Color shirtColor)
        {
            GameObject root = new GameObject(name);
            root.transform.position = pos;
            Material skin = CreateTintedMaterial(new Color(0.88f, 0.72f, 0.60f));
            Material shirt = CreateTintedMaterial(shirtColor);
            Material pants = CreateTintedMaterial(new Color(0.18f, 0.20f, 0.25f));

            CreateChildBox(root, "Legs", new Vector3(0f, 0.45f, 0f), new Vector3(0.4f, 0.9f, 0.25f), pants);
            CreateChildBox(root, "Torso", new Vector3(0f, 1.15f, 0f), new Vector3(0.5f, 0.6f, 0.3f), shirt);
            CreateChildBox(root, "Head", new Vector3(0f, 1.65f, 0f), new Vector3(0.32f, 0.32f, 0.32f), skin);
        }

        private static GameObject CreateDog(string name, Vector3 pos, Color furColor)
        {
            GameObject root = new GameObject(name);
            root.transform.position = pos;
            Material fur = CreateTintedMaterial(furColor);
            CreateChildBox(root, "Body", new Vector3(0f, 0.4f, 0f), new Vector3(0.35f, 0.35f, 0.8f), fur);
            CreateChildBox(root, "Head", new Vector3(0f, 0.65f, 0.45f), new Vector3(0.28f, 0.28f, 0.32f), fur);
            CreateChildBox(root, "Tail", new Vector3(0f, 0.55f, -0.45f), new Vector3(0.1f, 0.25f, 0.1f), fur);
            return root;
        }

        private static GameObject CreateBird(string name)
        {
            GameObject root = new GameObject(name);
            Material birdMat = CreateTintedMaterial(new Color(0.88f, 0.90f, 0.94f));
            CreateChildBox(root, "Body", Vector3.zero, new Vector3(0.22f, 0.18f, 0.45f), birdMat);
            CreateChildBox(root, "Wings", Vector3.zero, new Vector3(1.1f, 0.05f, 0.25f), birdMat);
            return root;
        }

        private static void CreateTree(string name, Vector3 pos)
        {
            GameObject root = new GameObject(name);
            root.transform.position = pos;
            CreateChildBox(root, "Trunk", new Vector3(0f, 1.0f, 0f), new Vector3(0.35f, 2.0f, 0.35f), CreateTintedMaterial(new Color(0.42f, 0.28f, 0.16f)));
            CreateChildBox(root, "Canopy", new Vector3(0f, 2.5f, 0f), new Vector3(1.6f, 1.4f, 1.6f), CreateTintedMaterial(new Color(0.16f, 0.45f, 0.22f)));
        }

        private static void CreateBox(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            SetMaterial(go, mat);
        }

        private static void CreateChildBox(GameObject parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            SetMaterial(go, mat);
        }

        private static void SetMaterial(GameObject go, Material mat)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        private static int _assetCounter;

        private static Material CreateTintedMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) return null;

            _assetCounter++;
            int index = _assetCounter;
            string assetName = "ArenaStrike_Generated_Mat_" + index;
            string assetPath = GeneratedAssetStore.RootFolder + "/Mat_" + index + ".mat";
            Material mat = GeneratedAssetStore.GetOrCreateAsset<Material>(
                assetPath, assetName, () => new Material(shader));
            mat.shader = shader;
            mat.color = color;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D CreateGeneratedTexture()
        {
            _assetCounter++;
            int index = _assetCounter;
            string assetName = "ArenaStrike_Generated_Tex_" + index;
            string assetPath = GeneratedAssetStore.RootFolder + "/Tex_" + index + ".asset";
            Texture2D texture = GeneratedAssetStore.GetOrCreateAsset<Texture2D>(
                assetPath, assetName,
                () => new Texture2D(64, 64, TextureFormat.RGBA32, false));

            if (texture.width != 64 || texture.height != 64 ||
                texture.format != TextureFormat.RGBA32 || !texture.isReadable)
            {
                throw new InvalidOperationException(
                    "Refusing to modify generated texture with an unexpected layout: " + assetPath);
            }
            return texture;
        }

        private static Material CreateGridMaterial()
        {
            Material mat = CreateTintedMaterial(Color.white);
            if (mat == null) return null;
            Texture2D tex = CreateGeneratedTexture();
            Color baseCol = new Color(0.11f, 0.14f, 0.18f);
            Color lineCol = new Color(0.18f, 0.24f, 0.32f);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    bool line = x < 2 || y < 2;
                    tex.SetPixel(x, y, line ? lineCol : baseCol);
                }
            }
            tex.Apply();
            EditorUtility.SetDirty(tex);
            mat.mainTexture = tex;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateBuildingFacadeMaterial()
        {
            Material mat = CreateTintedMaterial(Color.white);
            if (mat == null) return null;
            Texture2D tex = CreateGeneratedTexture();
            Color wall = new Color(0.16f, 0.18f, 0.22f);
            Color winLit = new Color(0.95f, 0.82f, 0.45f);
            Color winDark = new Color(0.09f, 0.12f, 0.16f);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    bool isWindow = (x % 16 >= 4 && x % 16 <= 11) && (y % 16 >= 4 && y % 16 <= 11);
                    if (!isWindow) tex.SetPixel(x, y, wall);
                    else tex.SetPixel(x, y, ((x / 16 + y / 16) % 3 == 0) ? winLit : winDark);
                }
            }
            tex.Apply();
            EditorUtility.SetDirty(tex);
            mat.mainTexture = tex;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }

    /// <summary>
    /// Owns only assets under its dedicated generated namespace. Existing assets are
    /// reused only when their type and ownership name match; foreign files are never
    /// silently replaced by AssetDatabase.CreateAsset.
    /// </summary>
    public static class GeneratedAssetStore
    {
        public const string RootFolder = "Assets/Generated/ArenaStrike";
        public const string OwnershipLabel = "ArenaStrike.GeneratedAsset.v1";
        public const string GeneratedNameLabelPrefix = "ArenaStrike.GeneratedName.v1.";

        public static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Generated"))
                AssetDatabase.CreateFolder("Assets", "Generated");
            if (!AssetDatabase.IsValidFolder(RootFolder))
                AssetDatabase.CreateFolder("Assets/Generated", "ArenaStrike");
            if (!AssetDatabase.IsValidFolder(RootFolder))
                throw new InvalidOperationException("Could not create generated asset folder: " + RootFolder);
        }

        public static T GetOrCreateAsset<T>(string assetPath, string generatedName, Func<T> createAsset)
            where T : UnityEngine.Object
        {
            if (string.IsNullOrWhiteSpace(assetPath) ||
                !assetPath.StartsWith(RootFolder + "/", StringComparison.Ordinal) ||
                assetPath.IndexOf("..", StringComparison.Ordinal) >= 0 ||
                assetPath.IndexOf('\\') >= 0)
                throw new ArgumentException("Generated assets must stay under " + RootFolder, nameof(assetPath));
            if (string.IsNullOrWhiteSpace(generatedName))
                throw new ArgumentException("Generated asset name is required.", nameof(generatedName));
            if (createAsset == null)
                throw new ArgumentNullException(nameof(createAsset));

            UnityEngine.Object existing = AssetDatabase.LoadMainAssetAtPath(assetPath);
            if (existing != null)
            {
                T typed = existing as T;
                string[] labels = AssetDatabase.GetLabels(existing);
                bool hasOwnershipLabel = Array.IndexOf(labels, OwnershipLabel) >= 0;
                string generatedNameLabel = GeneratedNameLabelPrefix + generatedName;
                bool hasGeneratedNameLabel = Array.IndexOf(labels, generatedNameLabel) >= 0;
                bool hasConflictingGeneratedNameLabel = false;
                for (int i = 0; i < labels.Length; i++)
                {
                    if (labels[i].StartsWith(GeneratedNameLabelPrefix, StringComparison.Ordinal) &&
                        !string.Equals(labels[i], generatedNameLabel, StringComparison.Ordinal))
                    {
                        hasConflictingGeneratedNameLabel = true;
                        break;
                    }
                }

                if (typed == null || !hasOwnershipLabel || hasConflictingGeneratedNameLabel)
                {
                    throw new InvalidOperationException(
                        "Refusing to overwrite an asset not owned by ArenaStrike's generator: " + assetPath);
                }

                // Assets created by the v1 generator have only OwnershipLabel.
                // Migrate those known-owned assets once; the file name is Unity's
                // native asset name and is not the logical generator identity.
                if (!hasGeneratedNameLabel)
                {
                    string[] migratedLabels = new string[labels.Length + 1];
                    Array.Copy(labels, migratedLabels, labels.Length);
                    migratedLabels[labels.Length] = generatedNameLabel;
                    AssetDatabase.SetLabels(existing, migratedLabels);
                    AssetDatabase.SaveAssets();

                    string[] verifiedLabels = AssetDatabase.GetLabels(existing);
                    if (Array.IndexOf(verifiedLabels, generatedNameLabel) < 0)
                    {
                        throw new InvalidOperationException(
                            "Could not persist generated-name ownership metadata: " + assetPath);
                    }
                }
                return typed;
            }

            if (File.Exists(assetPath))
                throw new InvalidOperationException(
                    "Refusing to replace an existing file that Unity did not load as an asset: " + assetPath);

            string parentFolder = Path.GetDirectoryName(assetPath);
            if (string.IsNullOrEmpty(parentFolder) ||
                !AssetDatabase.IsValidFolder(parentFolder.Replace('\\', '/')))
                throw new InvalidOperationException(
                    "Generated asset parent folder does not exist: " + parentFolder);

            T created = createAsset();
            if (created == null)
                throw new InvalidOperationException("Generated asset factory returned null: " + assetPath);

            bool assetCreated = false;
            try
            {
                AssetDatabase.CreateAsset(created, assetPath);
                assetCreated = true;

                // CreateAsset can normalize the native object name to the asset
                // filename. Store the requested logical name in a durable label.
                UnityEngine.Object persisted = AssetDatabase.LoadMainAssetAtPath(assetPath);
                T persistedTyped = persisted as T;
                if (persistedTyped == null)
                    throw new InvalidOperationException(
                        "Created asset could not be reloaded as the requested type: " + assetPath);

                string generatedNameLabel = GeneratedNameLabelPrefix + generatedName;
                AssetDatabase.SetLabels(persisted, new[] { OwnershipLabel, generatedNameLabel });
                AssetDatabase.SaveAssets();

                string[] persistedLabels = AssetDatabase.GetLabels(persisted);
                if (Array.IndexOf(persistedLabels, OwnershipLabel) < 0 ||
                    Array.IndexOf(persistedLabels, generatedNameLabel) < 0)
                {
                    throw new InvalidOperationException(
                        "Could not persist generated asset ownership metadata: " + assetPath);
                }

                return persistedTyped;
            }
            catch
            {
                if (assetCreated || AssetDatabase.LoadMainAssetAtPath(assetPath) != null)
                    AssetDatabase.DeleteAsset(assetPath);
                else
                    UnityEngine.Object.DestroyImmediate(created);
                throw;
            }
        }
    }
}
