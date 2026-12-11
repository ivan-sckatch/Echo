using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace EchoGame.Editor
{
    internal static class Level03AdapterPacking
    {
        internal const string SourceFolder = "Assets/_ECHO/Art/Level03Modular/Adapters";
        const string PackedPath = "Assets/_ECHO/Art/Level03Modular/PackedAdapters.asset";
        static readonly Regex MeshHeader = new Regex(@"(?m)^--- !u!43 &(-?\d+)\n");

        [MenuItem("Tools/ECHO/Art/Pack Level 03 adapter meshes")]
        public static void PackOpenScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.path != Level03Builder.Path || scene.isDirty)
                throw new InvalidOperationException("Open the saved Level_03 scene in Edit Mode first.");

            Pack(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void PackBatch()
        {
            EditorSceneManager.OpenScene(Level03Builder.Path);
            PackOpenScene();
        }

        internal static void Pack(Scene scene)
        {
            var filters = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<MeshFilter>(true))
                .Where(filter => filter.sharedMesh)
                .ToArray();
            var prefabOverrides = filters.Select(filter => PrefabUtility.GetOutermostPrefabInstanceRoot(filter.gameObject))
                .Where(root => root)
                .Distinct()
                .Select(root => (Root: root, Modifications: PrefabUtility.GetPropertyModifications(root)))
                .Where(instance => instance.Modifications != null)
                .ToArray();
            var overrideMeshes = prefabOverrides.SelectMany(instance => instance.Modifications)
                .Where(modification => modification.propertyPath == "m_Mesh")
                .Select(modification => modification.objectReference)
                .OfType<Mesh>();
            var sources = filters.Select(filter => filter.sharedMesh).Concat(overrideMeshes).Distinct()
                .Select(mesh => (Mesh: mesh, Path: AssetDatabase.GetAssetPath(mesh)))
                .Where(source => source.Path.StartsWith(SourceFolder + "/", StringComparison.Ordinal))
                .OrderBy(source => source.Path, StringComparer.Ordinal)
                .ToArray();
            if (sources.Length == 0) return;

            var replacements = new Dictionary<Mesh, Mesh>();
            using var sha = SHA256.Create();
            var packed = ReadPackedMeshes(sha);

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var source in sources)
                {
                    string[] parts = ReadMeshParts(source.Path);
                    if (parts.Length != 3)
                        throw new InvalidDataException($"Expected a text-serialized adapter mesh in {source.Path}.");
                    string fingerprint = Fingerprint(parts[2], sha);
                    if (!packed.TryGetValue(fingerprint, out var mesh))
                    {
                        mesh = Object.Instantiate(source.Mesh);
                        mesh.name = source.Mesh.name;
                        if (packed.Count == 0) AssetDatabase.CreateAsset(mesh, PackedPath);
                        else AssetDatabase.AddObjectToAsset(mesh, PackedPath);
                        packed.Add(fingerprint, mesh);
                    }
                    replacements.Add(source.Mesh, mesh);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.SaveAssets();

            // Prefab overrides can retain a mesh reference even if the corresponding filter is absent.
            foreach (var instance in prefabOverrides)
            {
                bool changed = false;
                foreach (var modification in instance.Modifications)
                {
                    if (modification.propertyPath != "m_Mesh" || !(modification.objectReference is Mesh source) ||
                        !replacements.TryGetValue(source, out var mesh)) continue;
                    modification.objectReference = mesh;
                    changed = true;
                }
                if (changed) PrefabUtility.SetPropertyModifications(instance.Root, instance.Modifications);
            }

            foreach (var filter in filters)
            {
                if (!filter || !filter.sharedMesh || !replacements.TryGetValue(filter.sharedMesh, out var mesh)) continue;
                filter.sharedMesh = mesh;
                PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"Level_03: packed {sources.Length} source meshes as {replacements.Values.Distinct().Count()} meshes.");
        }

        static string[] ReadMeshParts(string path) => MeshHeader.Split(File.ReadAllText(path).Replace("\r\n", "\n"));

        static string Fingerprint(string serialized, SHA256 sha)
        {
            // Unity can rename the main mesh on import. Compare the rest of the serialized mesh data.
            int nameStart = serialized.IndexOf("\n  m_Name:", StringComparison.Ordinal);
            int nameEnd = nameStart < 0 ? -1 : serialized.IndexOf('\n', nameStart + 1);
            if (nameEnd < 0) throw new InvalidDataException("Expected a text-serialized Unity mesh.");
            string payload = serialized.Remove(nameStart, nameEnd - nameStart);
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(payload)));
        }

        static Dictionary<string, Mesh> ReadPackedMeshes(SHA256 sha)
        {
            var packed = new Dictionary<string, Mesh>();
            if (!File.Exists(PackedPath)) return packed;

            var parts = ReadMeshParts(PackedPath);
            var dataById = new Dictionary<long, string>();
            for (int i = 1; i < parts.Length; i += 2)
                dataById.Add(long.Parse(parts[i], CultureInfo.InvariantCulture), Fingerprint(parts[i + 1], sha));

            foreach (var mesh in AssetDatabase.LoadAllAssetsAtPath(PackedPath).OfType<Mesh>())
            {
                if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mesh, out _, out long id) ||
                    !dataById.TryGetValue(id, out var fingerprint))
                    throw new InvalidDataException($"Could not find serialized data for {mesh.name} in {PackedPath}.");
                packed.TryAdd(fingerprint, mesh);
            }
            return packed;
        }
    }
}
