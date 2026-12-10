using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EchoGame.Editor
{
    public static class Level04ModularBuilder
    {
        const string Art = "Assets/_ECHO/Art/Modular";
        const string Finish = "ECHO Modular Level04";
        const float TileSize = 2.5f;

        [MenuItem("Tools/ECHO/Art/Assemble Level 04 from own modules")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Stop Play Mode and save the current scene first.");

            var scene = EditorSceneManager.OpenScene(Level04Builder.Path);
            var puzzle = Object.FindAnyObjectByType<Level04Controller>();
            var atrium = puzzle.transform.root.Find("Atrium");
            Assemble(atrium, puzzle);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save Level 04.");
            AssetDatabase.SaveAssets();
        }

        internal static void Assemble(Transform atrium, Level04Controller puzzle)
        {
            var floor = Load<GameObject>("Floor01/Prefabs/ECHO_Floor_Plain_250.prefab");
            var service = Load<GameObject>("Floor01/Prefabs/ECHO_Floor_Service_250.prefab");
            var ceiling = Load<GameObject>("Ceiling01/Prefabs/ECHO_Ceiling_01_Plain_250.prefab");
            var vent = Load<GameObject>("Ceiling01/Prefabs/ECHO_Ceiling_02_Vent_250.prefab");
            var wall = Load<GameObject>("Wall01/Prefabs/ECHO_Wall_Plain_250x380.prefab");
            var wallService = Load<GameObject>("Wall01/Prefabs/ECHO_Wall_Service_250x380.prefab");
            var wallBacking = Load<Material>("Wall01/Materials/Graphite.mat");
            var floorBacking = Load<Material>("Floor01/Materials/Graphite floor.mat");

            var oldFinish = atrium.Find(Finish);
            if (oldFinish) Object.DestroyImmediate(oldFinish.gameObject);
            var surfaces = atrium.GetComponentsInChildren<BoxCollider>(false)
                .Where(box => box.transform.parent == atrium).ToArray();
            var finish = new GameObject(Finish).transform;
            finish.SetParent(atrium, false);
            Physics.SyncTransforms();

            foreach (var box in surfaces)
            {
                var bounds = box.bounds;
                var backing = box.GetComponent<Renderer>();
                switch (box.name)
                {
                    case "Lower corridor":
                    case "Upper approach":
                    case "Bait balcony":
                    case "Upper landing":
                    case "Final fork":
                    case "Node room":
                    case "Exit shelter":
                    case "Pit bottom":
                        backing.sharedMaterial = floorBacking;
                        Tile(finish, box.name, bounds, false, floor, service);
                        break;
                    case "Lower ceiling":
                    case "Atrium roof":
                        backing.sharedMaterial = wallBacking;
                        Tile(finish, box.name, bounds, true, ceiling, vent);
                        break;
                    case "Atrium outer wall":
                        Clad(finish, bounds, Vector3.right * -Mathf.Sign(bounds.center.x), wall, wallService);
                        backing.sharedMaterial = wallBacking;
                        break;
                    case "Start wall":
                    case "Room front":
                        Clad(finish, bounds, Vector3.forward, wall, wallService);
                        backing.sharedMaterial = wallBacking;
                        break;
                    case "Room rear":
                    case "Shelter rear":
                    case "Exit rear":
                    case "Atrium end wall":
                        Clad(finish, bounds, Vector3.forward * (bounds.center.z == 0 ? 1 : -1), wall, wallService);
                        backing.sharedMaterial = wallBacking;
                        break;
                    case "Lower side wall":
                    case "Opaque partition":
                        Clad(finish, bounds, Vector3.right, wall, wallService);
                        Clad(finish, bounds, Vector3.left, wall, wallService);
                        backing.sharedMaterial = wallBacking;
                        break;
                    default:
                        backing.sharedMaterial = box.name.StartsWith("Stair ", StringComparison.Ordinal)
                            ? floorBacking : wallBacking;
                        break;
                }
            }

            MountDoor(puzzle.FirstDoor);
            MountDoor(puzzle.ExitDoor);
            MountNode(puzzle.FirstNode);
            MountNode(puzzle.ExitNode);
            foreach (var light in atrium.GetComponentsInChildren<Light>())
            {
                light.color = light.transform.position.z < 12 ? new Color(.86f, .94f, 1) : new Color(.93f, .97f, 1);
                light.intensity = light.transform.position.z < 12 ? 2.4f : 3.2f;
            }

            if (finish.GetComponentsInChildren<Collider>().Length != 0)
                throw new InvalidOperationException("Level 04 decorative modules must be free of colliders.");
        }

        static void Tile(Transform parent, string name, Bounds bounds, bool ceiling, GameObject plain, GameObject alternate)
        {
            // Balance the tile widths so short edge pieces do not form isolated slivers.
            int columns = Mathf.CeilToInt(bounds.size.x / TileSize);
            int rows = Mathf.CeilToInt(bounds.size.z / TileSize);
            float width = bounds.size.x / columns;
            float length = bounds.size.z / rows;
            float y = ceiling ? bounds.min.y : bounds.max.y;
            for (int row = 0; row < rows; row++)
            for (int column = 0; column < columns; column++)
            {
                var position = new Vector3(bounds.min.x + (column + .5f) * width, y,
                    bounds.min.z + (row + .5f) * length);
                var prefab = (column + row * 2) % 7 == 4 ? alternate : plain;
                var tile = Place(prefab, parent, position, Quaternion.identity);
                tile.name = name + " · " + prefab.name;
                tile.localScale = new Vector3(width / TileSize, 1, length / TileSize);
                PrefabUtility.RecordPrefabInstancePropertyModifications(tile.gameObject);
                PrefabUtility.RecordPrefabInstancePropertyModifications(tile);
            }
        }

        static void Clad(Transform parent, Bounds bounds, Vector3 normal, GameObject plain, GameObject service)
        {
            const float panelHeight = 3.8f;
            var rotation = Quaternion.LookRotation(-normal);
            var across = rotation * Vector3.right;
            float length = Mathf.Abs(Vector3.Dot(bounds.size, across));
            int columns = Mathf.CeilToInt(length / TileSize);
            int bands = Mathf.CeilToInt(bounds.size.y / panelHeight);
            float width = length / columns;
            float height = bounds.size.y / bands;
            // Keep the prefabs' backing embedded in the opaque collision wall.
            var origin = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z)
                + Vector3.Scale(bounds.extents, normal) - normal * .045f;
            for (int band = 0; band < bands; band++)
            for (int i = 0; i < columns; i++)
            {
                var position = origin + across * ((i + .5f) * width - length * .5f) + Vector3.up * (band * height);
                var panel = Place(band == 0 && i % 6 == 2 ? service : plain, parent, position, rotation);
                panel.localScale = new Vector3(width / TileSize, height / panelHeight, .5f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(panel);
            }
        }

        static void MountDoor(DoorController door)
        {
            if (door.Panel.name == "Moving carrier") return;
            var original = door.Panel.GetComponent<BoxCollider>();
            var size = Vector3.Scale(original.size, original.transform.localScale);
            EchoDoorModuleBuilder.Mount(door, "01_Basic");
            var mounted = door.Panel.GetComponent<BoxCollider>();
            mounted.size = size;
            PrefabUtility.RecordPrefabInstancePropertyModifications(mounted);
        }

        static void MountNode(PhaseNode node)
        {
            if (!node.Presentation)
                EchoPhaseNodeBuilder.Mount(node, true, node.transform.rotation);
        }

        static Transform Place(GameObject prefab, Transform parent, Vector3 position, Quaternion rotation)
        {
            var instance = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
            instance.SetPositionAndRotation(position, rotation);
            return instance;
        }

        static T Load<T>(string path) where T : Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(Art + "/" + path)
                ?? throw new InvalidOperationException("Missing ECHO module: " + path);
        }
    }
}
