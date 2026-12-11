using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EchoGame.Editor
{
    public static class Level03ButtonArt
    {
        const string Art = "Assets/_ECHO/Art/Level03Button/";
        const string Wall = "Assets/_ECHO/Art/Modular/Wall01/Materials/";
        const string CaseFile = Art + "SM_L03_A_Cassette.fbx";
        const string StandFile = Art + "SM_L03_D_Column.fbx";
        const string CaseName = "Exit button cassette";

        [MenuItem("Tools/ECHO/Art/Install Level 03 exit button")]
        public static void InstallOpenScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.path != Level03Builder.Path)
                throw new InvalidOperationException("Open Level_03 in Edit Mode first.");
            var puzzle = Object.FindAnyObjectByType<Level03Controller>();
            if (!puzzle || !puzzle.BridgePlate)
                throw new InvalidOperationException("Install the Level_03 fragment puzzle first.");
            if (!Fit(puzzle.Buttons.Single())) return;
            ScanSceneAuthoring.Level03(puzzle);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        internal static bool Fit(PulseButton button)
        {
            var control = button.transform;
            var active = AssetDatabase.LoadAssetAtPath<Material>("Assets/_ECHO/Materials/Scanner/Signaling node.mat");
            if (!active) throw new InvalidOperationException("Missing the active button material.");
            bool changed = button.PressedMaterial != active;
            button.PressedMaterial = active;
            if (control.Find(CaseName))
            {
                if (changed) EditorUtility.SetDirty(button);
                return changed;
            }
            ConfigureMaterials(CaseFile, button.ReadyMaterial);
            ConfigureMaterials(StandFile, button.ReadyMaterial);

            var pedestal = control.parent.Find("Button pedestal");
            var pedestalCollider = pedestal.GetComponent<BoxCollider>();
            float floor = pedestal.TransformPoint(pedestalCollider.center - Vector3.up * (pedestalCollider.size.y * .5f)).y;
            var position = pedestal.position;
            // Pull the rear of the new stand clear of the observation-window cladding.
            position.x -= .05f;
            position.y = floor;
            var rotation = Quaternion.LookRotation(Vector3.left);
            pedestal.SetPositionAndRotation(position, rotation);
            pedestal.localScale = Vector3.one;
            pedestal.GetComponent<MeshRenderer>().enabled = false;
            var stand = Instance(StandFile, pedestal, "Exit button stand");
            var standRenderers = stand.GetComponentsInChildren<MeshRenderer>();
            Bounds standBounds = standRenderers[0].bounds;
            foreach (var renderer in standRenderers) standBounds.Encapsulate(renderer.bounds);
            pedestalCollider.center = pedestal.InverseTransformPoint(standBounds.center);
            Vector3 localSize = pedestal.InverseTransformVector(standBounds.size);
            pedestalCollider.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));

            var mount = stand.GetComponentsInChildren<Transform>().Single(node => node.name == "D_Column_ButtonMount");
            control.SetPositionAndRotation(mount.position, mount.rotation);
            control.localScale = Vector3.one;
            control.GetComponent<MeshRenderer>().enabled = false;
            Object.DestroyImmediate(control.GetComponent<MeshCollider>());
            var cassette = Instance(CaseFile, control, CaseName);
            var face = cassette.GetComponentsInChildren<MeshRenderer>().Single(mesh => mesh.name == "A_Cassette_Face");
            Vector3 cassettePosition = cassette.transform.position;
            control.position = face.bounds.center;
            cassette.transform.position = cassettePosition;
            face.gameObject.layer = button.gameObject.layer;
            face.gameObject.AddComponent<MeshCollider>().sharedMesh = face.GetComponent<MeshFilter>().sharedMesh;
            button.Face = face;
            button.ResetButton();
            EditorUtility.SetDirty(button);
            FitOutline(button, face.bounds);
            return true;
        }

        static GameObject Instance(string path, Transform parent, string name)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
            instance.name = name;
            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            return instance;
        }

        static void ConfigureMaterials(string path, Material ready)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            var existing = importer.GetExternalObjectMap();
            bool changed = false;
            Assign("M_BlueBlack", AssetDatabase.LoadAssetAtPath<Material>(Wall + "Graphite.mat"));
            Assign("M_CeramicGray", AssetDatabase.LoadAssetAtPath<Material>(Wall + "Composite clean.mat"));
            Assign("M_BrushedAlloy", AssetDatabase.LoadAssetAtPath<Material>(Wall + "Hatch steel.mat"));
            Assign("M_Gasket", AssetDatabase.LoadAssetAtPath<Material>(Wall + "Recess.mat"));
            if (path == CaseFile) Assign("M_Face_Ready", ready);
            if (changed) importer.SaveAndReimport();

            void Assign(string name, Material material)
            {
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), name);
                if (!material) throw new InvalidOperationException("Missing button material for " + name);
                if (existing.TryGetValue(id, out var current) && current == material) return;
                importer.AddRemap(id, material);
                changed = true;
            }
        }

        static void FitOutline(PulseButton button, Bounds face)
        {
            var mark = button.GetComponent<Scannable>();
            if (!mark) mark = button.gameObject.AddComponent<Scannable>();
            float depth = face.extents.x + .01f;
            const int count = 32;
            mark.Outline = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float angle = 2 * Mathf.PI * i / count;
                mark.Outline[i] = new Vector3(Mathf.Cos(angle) * face.extents.z, Mathf.Sin(angle) * face.extents.y, depth);
            }
            EditorUtility.SetDirty(mark);
        }
    }
}
