using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace EchoGame.Editor
{
    public static class Level01ModularBuilder
    {
        public const string ArchivePath = "Assets/_ECHO/Scenes/Archive/Level_01_PreModular.unity";
        public const string Reports = "C:/Users/user/Desktop/4-ый курс/Диплом/.work-gdd/validation/2026-11-27-Level01Modular";
        const string Art = "Assets/_ECHO/Art/Modular/";
        const string Adapters = "Assets/_ECHO/Art/Level01Modular/Adapters";
        static int floors, ceilings, walls;
        static Transform Group(string name, Transform parent)
        { var go = new GameObject(name); go.transform.SetParent(parent, false); return go.transform; }
        static GameObject Module(string section, string name, Transform parent, Vector3 p, float yaw = 0)
        {
            string path = Art + section + "/Prefabs/" + name + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) throw new InvalidOperationException("Missing accepted module: " + path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
            foreach (var light in go.GetComponentsInChildren<Light>())
            {
                var data = new SerializedObject(light.GetUniversalAdditionalLightData());
                data.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow;
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(light.GetUniversalAdditionalLightData());
            }
            return go;
        }
        static void Infill(Transform parent, Vector3 centre, float length, float low, float high, float yaw)
        {
            if (high <= low) return;
            var go = Group("Upper infill", parent);
            go.SetPositionAndRotation(centre + Vector3.up * ((low + high) / 2), Quaternion.Euler(0, yaw, 0));
            var size = new Vector3(length, high - low, .055f);
            go.gameObject.AddComponent<MeshFilter>().sharedMesh = EchoWallModuleBuilder.BeveledBox("Level01 infill " + Hash128.Compute(size.ToString("F4")), size, .003f, Adapters);
            go.gameObject.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Art + "Wall01/Materials/Graphite.mat");
        }
        static void Face(Transform parent, Bounds bounds, bool xNormal, int sign, int seed)
        {
            float length = xNormal ? bounds.size.z : bounds.size.x;
            float yaw = xNormal ? (sign > 0 ? -90 : 90) : (sign > 0 ? 180 : 0);
            var normal = xNormal ? Vector3.right * sign : Vector3.forward * sign;
            var rotation = Quaternion.Euler(0, yaw, 0); var right = rotation * Vector3.right;
            var centre = bounds.center; centre.y = 0;
            if (xNormal) centre.x += sign * bounds.extents.x; else centre.z += sign * bounds.extents.z;
            int count = Mathf.CeilToInt(length / 2.5f);
            for (int i = 0; i < count; i++)
            {
                float offset = (i - (count - 1) * .5f) * 2.5f;
                bool whole = i > 0 && i < count - 1 && bounds.min.y < .01f;
                string kind = !whole ? "Plain" : (seed + i) % 7 == 0 ? "Light" : (seed + i) % 4 == 0 ? "Service" : "Plain";
                var module = Module("Wall01", "ECHO_Wall_" + kind + "_250x380", parent, centre + right * offset, yaw);
                float low = bounds.min.y > 3.4f ? Mathf.Max(3.66f, bounds.min.y) : bounds.min.y;
                ModularMeshClipper.Trim(module, 1, -length / 2 - offset, length / 2 - offset, low, Mathf.Min(3.8f, bounds.max.y), Adapters);
                walls++;
            }
            Infill(parent, centre + normal * .05f, length, Mathf.Max(3.8f, bounds.min.y), bounds.max.y, yaw);
        }
        static string Hash(string path)
        { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant(); }

        public static void RegisterArchive()
        {
            AssetDatabase.Refresh();
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ArchivePath)) throw new InvalidOperationException("Archive scene is missing.");
            var list = EditorBuildSettings.scenes.Where(s => s.path != ArchivePath).ToList();
            list.Add(new EditorBuildSettingsScene(ArchivePath, false)); EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/ECHO/Art/Archive and assemble Level 01 from accepted modules")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            if (EditorSceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Current scene has unsaved edits; use an isolated project.");
            Directory.CreateDirectory(Reports);
            string originalHash = Hash(Level01Builder.ScenePath);
            // An archive is immutable: applying the finish again never replaces the first snapshot.
            if (!File.Exists(ArchivePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ArchivePath)); AssetDatabase.Refresh();
                if (!AssetDatabase.CopyAsset(Level01Builder.ScenePath, ArchivePath)) throw new IOException("Cannot archive Level_01.");
                if (Hash(ArchivePath) != originalHash) throw new IOException("Archive does not match original scene.");
            }
            File.WriteAllText(Reports + "/archive-sha256.txt", Hash(ArchivePath));
            RegisterArchive();
            File.Copy(Level01Builder.ScenePath, Reports + "/Level01-before-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".unity");
            var scene = EditorSceneManager.OpenScene(Level01Builder.ScenePath);
            var cycles = Object.FindAnyObjectByType<TimeCycleManager>();
            var door = cycles.Puzzle.Door;
            var retained = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => !c.transform.IsChildOf(door.transform)).Select(c => c.GetEntityId()).OrderBy(id => id).ToArray();
            Directory.CreateDirectory(Adapters); AssetDatabase.Refresh();
            var oldArt = GameObject.Find("Level01_ArtRoot").transform;
            foreach (string name in new[] { "Architecture", "FloorAndCeiling", "DecorativeProps" })
            { var child = oldArt.Find(name); if (child) Object.DestroyImmediate(child.gameObject); }
            var oldLighting = oldArt.Find("Lighting");
            if (oldLighting)
                foreach (Transform fixture in oldLighting.Cast<Transform>().ToArray())
                    if (!fixture.GetComponent<Volume>()) Object.DestroyImmediate(fixture.gameObject);
            // The plate prefab, wiring and state adapter are owned by the gameplay and art builders.
            var mechanisms = oldArt.Find("MechanismVisuals");
            foreach (Transform child in mechanisms.Cast<Transform>().ToArray())
                if (PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject) is GameObject source && AssetDatabase.GetAssetPath(source).EndsWith("/DoorFrame.prefab", StringComparison.Ordinal)) Object.DestroyImmediate(child.gameObject);
            var previous = GameObject.Find("ECHO Modular Level01"); if (previous) Object.DestroyImmediate(previous);
            var root = Group("ECHO Modular Level01", oldArt);
            var floor = Group("Floor", root); var ceiling = Group("Ceiling", root); var wallsRoot = Group("Walls", root);
            floors = ceilings = walls = 0;
            const float minX = -9.75f, maxX = 9.75f, minZ = .25f, maxZ = 23.75f;
            string[] plain = { "01_Plain", "02_Vent", "05_Split", "07_Acoustic" };
            for (int x = 0; x < 8; x++) for (int z = 0; z < 10; z++)
            {
                float px = -8.5f + x * 2.5f, pz = 1.5f + z * 2.5f;
                string kind = (x == 0 || x == 7) && z % 4 == 1 ? "Service" : "Plain";
                var tile = Module("Floor01", "ECHO_Floor_" + kind + "_250", floor, new Vector3(px, 0, pz)); floors++;
                ModularMeshClipper.Trim(tile, 2, minX - px, maxX - px, minZ - pz, maxZ - pz, Adapters);
                bool lit = (x == 2 || x == 5) && (z == 1 || z == 3 || z == 6 || z == 8);
                kind = lit ? (z == 3 || z == 8 ? "09_Corner" : "08_TwinEdge") : plain[(x + z) % plain.Length];
                tile = Module("Ceiling01", "ECHO_Ceiling_" + kind + "_250", ceiling, new Vector3(px, 4, pz)); ceilings++;
                ModularMeshClipper.Trim(tile, 2, minX - px, maxX - px, minZ - pz, maxZ - pz, Adapters);
            }
            var environment = GameObject.Find("_Environment").transform;
            var structures = environment.Find("Walls").GetComponentsInChildren<BoxCollider>();
            for (int i = 0; i < structures.Length; i++)
            {
                var box = structures[i]; var b = box.bounds;
                if (box.name == "West") Face(wallsRoot, b, true, 1, i);
                else if (box.name == "East") Face(wallsRoot, b, true, -1, i);
                else if (box.name == "South") Face(wallsRoot, b, false, 1, i);
                else if (box.name == "North") Face(wallsRoot, b, false, -1, i);
                else { Face(wallsRoot, b, false, -1, i); Face(wallsRoot, b, false, 1, i); }
            }
            if (door.Panel.name != "Moving carrier") EchoDoorModuleBuilder.Mount(door, "01_Basic");
            door.ResetMechanism();
            // Old concrete remains behind the new skins as a solid backstop.
            foreach (var light in environment.GetComponentsInChildren<Light>()) light.enabled = false;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.30f, .34f, .38f);
            var now = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Select(c => c.GetEntityId()).ToArray();
            if (retained.Any(id => !now.Contains(id))) throw new InvalidOperationException("Gameplay collider removed.");
            if (root.GetComponentsInChildren<Collider>(true).Length != 0) throw new InvalidOperationException("Decorative finish has colliders.");
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            File.WriteAllText(Reports + "/verified.txt", "Archive: " + ArchivePath + "; disabled in Build Settings; original SHA256: " + File.ReadAllText(Reports + "/archive-sha256.txt") + "\nFloor: " + floors + "; ceiling: " + ceilings + "; wall skins: " + walls + ". Native scale; clipped edges. Basic accepted door. Non-door colliders retained: " + retained.Length + ". Plate, signals, gameplay and capsule echo retained.\n");
            Capture();
        }
        public static void Capture()
        {
            var camera = new GameObject("Level01 modular review").AddComponent<Camera>();
            camera.CopyFrom(Object.FindAnyObjectByType<TimeCycleManager>().Player.View.GetComponent<Camera>()); camera.fieldOfView = 68;
            var positions = new[] { new Vector3(0, 1.65f, 2), new Vector3(3, 1.65f, 6), new Vector3(7, 1.65f, 11), new Vector3(0, 1.65f, 16), new Vector3(0, 1.65f, 21) };
            var targets = new[] { new Vector3(0, 1.8f, 14), new Vector3(7, 1, 9), new Vector3(0, 2, 14), new Vector3(0, 2, 23.7f), new Vector3(0, 2, 14) };
            for (int i = 0; i < positions.Length; i++)
            {
                camera.transform.position = positions[i]; camera.transform.LookAt(targets[i]);
                var rt = new RenderTexture(1600, 1000, 24); var active = RenderTexture.active; camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
                var image = new Texture2D(1600, 1000, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 1600, 1000), 0, 0); image.Apply();
                File.WriteAllBytes(Reports + "/After-" + i + ".png", image.EncodeToPNG()); camera.targetTexture = null; RenderTexture.active = active; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(image);
            }
            Object.DestroyImmediate(camera.gameObject);
        }
    }
}
