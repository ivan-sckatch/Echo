using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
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
                        break;
                    default:
                        backing.sharedMaterial = box.name.StartsWith("Stair ", StringComparison.Ordinal)
                            ? floorBacking : wallBacking;
                        break;
                }
            }
            FinishWalls(atrium, finish);
            FinishCeilings(atrium, finish);
            FinishJumpShaft(atrium, finish);
            FinishAtriumBase(atrium, finish);

            MountDoor(puzzle.FirstDoor);
            MountDoor(puzzle.ExitDoor);
            MountNode(puzzle.FirstNode);
            MountNode(puzzle.ExitNode);

            if (finish.GetComponentsInChildren<Collider>().Length != 0)
                throw new InvalidOperationException("Level 04 decorative modules must be free of colliders.");
        }

        internal static void FinishAtriumBase(Transform atrium, Transform finish)
        {
            var roof = atrium.Find("Atrium roof").GetComponent<BoxCollider>().bounds;
            var corridor = atrium.Find("Lower corridor").GetComponent<BoxCollider>().bounds;
            var lowerRoof = atrium.Find("Lower ceiling").GetComponent<BoxCollider>().bounds;
            var recess = Load<Material>("Wall01/Materials/Recess.mat");
            var steel = Load<Material>("Wall01/Materials/Hatch steel.mat");
            var plain = Load<GameObject>("Floor01/Prefabs/ECHO_Floor_Plain_250.prefab");
            var service = Load<GameObject>("Floor01/Prefabs/ECHO_Floor_Service_250.prefab");
            var bayLight = Load<GameObject>("Wall01/Prefabs/ECHO_Wall_Light_250x380.prefab");
            var channel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_ECHO/Art/Level01/Prefabs/CableChannel.prefab");
            var baseFinish = new GameObject("Atrium service level").transform;
            baseFinish.SetParent(finish, false);

            var pit = atrium.Find("Pit bottom").GetComponent<BoxCollider>().bounds;
            float deckY = pit.min.y - .04f;
            float skirtHeight = -deckY + .02f;
            WallDetail("Atrium subfloor", baseFinish, new Vector3(roof.center.x, deckY - .15f, roof.center.z),
                new Vector3(roof.size.x, .3f, roof.size.z), recess);
            foreach (float side in new[] { -1f, 1f })
            {
                WallDetail("Outer foundation", baseFinish, new Vector3(side * (roof.extents.x - .15f), deckY + skirtHeight / 2, roof.center.z),
                    new Vector3(.3f, skirtHeight, roof.size.z), steel);
                WallDetail("End foundation", baseFinish, new Vector3(0, deckY + skirtHeight / 2, roof.center.z + side * (roof.extents.z - .15f)),
                    new Vector3(roof.size.x, skirtHeight, .3f), steel);

                // Inset the service floor from the corridor shell and the perimeter.
                const float wallMargin = .33f;
                const float serviceDeckY = -2.55f;
                float bayWidth = roof.extents.x - corridor.extents.x - wallMargin * 2;
                var bay = new Bounds(new Vector3(side * (corridor.extents.x + wallMargin + bayWidth / 2),
                    serviceDeckY - .10f, corridor.center.z), new Vector3(bayWidth, .2f, corridor.size.z - .35f));
                WallDetail("Service deck backing", baseFinish, bay.center, bay.size, steel);
                Tile(baseFinish, "Lower service bay", bay, false, plain, service);
                foreach (float z in new[] { 5.2f, 13.2f })
                {
                    var fixture = Place(bayLight, baseFinish, new Vector3(side * (roof.extents.x - .21f), serviceDeckY, z),
                        Quaternion.Euler(0, side * 90f, 0));
                    var downlight = fixture.GetComponentInChildren<Light>();
                    downlight.intensity = 13f;
                    downlight.range = 5f;
                    downlight.shadows = LightShadows.None;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(downlight);
                    var tray = Place(channel, baseFinish, new Vector3(side * 5.25f, serviceDeckY + .075f, z),
                        Quaternion.Euler(0, 90, 0) * Quaternion.Euler(90, 0, 0));
                    tray.localScale = new Vector3(6.7f, 1.8f, 1.35f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(tray);
                }
                WallDetail("Corridor foundation", baseFinish, new Vector3(side * (corridor.extents.x + .18f), deckY / 2,
                    corridor.center.z), new Vector3(.24f, -deckY, corridor.size.z), steel);
                WallDetail("Lower roof fascia", baseFinish, new Vector3(side * (lowerRoof.extents.x - .035f), lowerRoof.center.y,
                    lowerRoof.center.z), new Vector3(.085f, .22f, lowerRoof.size.z), steel);
                foreach (float z in new[] { 3.2f, 9.2f, 15.2f })
                {
                    WallDetail("Foundation pier", baseFinish, new Vector3(side * (corridor.extents.x + .37f), deckY / 2,
                        z), new Vector3(.40f, -deckY, .38f), recess);
                    var run = Place(channel, baseFinish, new Vector3(side * (corridor.extents.x + .34f), -.72f, z),
                        Quaternion.Euler(0, -side * 90f, 0));
                    run.localScale = new Vector3(5.8f, 1.65f, 1.65f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(run);
                }

                var roofRun = Place(channel, baseFinish, new Vector3(side * .48f, lowerRoof.max.y + .075f, lowerRoof.center.z),
                    Quaternion.Euler(0, 90, 0) * Quaternion.Euler(90, 0, 0));
                roofRun.localScale = new Vector3(lowerRoof.size.z - 1.2f, 1.35f, 1.35f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(roofRun);
            }
            WallDetail("Lower roof header", baseFinish, new Vector3(lowerRoof.center.x, lowerRoof.center.y + .01f, lowerRoof.max.z - .035f),
                new Vector3(lowerRoof.size.x + .02f, .23f, .12f), steel);
            if (baseFinish.GetComponentsInChildren<Collider>().Length != 0)
                throw new InvalidOperationException("The service level must stay outside the collision system.");
        }

        internal static void FinishJumpShaft(Transform atrium, Transform finish)
        {
            var approach = atrium.Find("Upper approach").GetComponent<BoxCollider>().bounds;
            var landing = atrium.Find("Upper landing").GetComponent<BoxCollider>().bounds;
            var baseTop = atrium.Find("Pit bottom").GetComponent<BoxCollider>().bounds.max.y;
            var recess = Load<Material>("Wall01/Materials/Recess.mat");
            var steel = Load<Material>("Wall01/Materials/Hatch steel.mat");
            var amber = AssetDatabase.LoadAssetAtPath<Material>("Assets/_ECHO/Art/Level01/Materials/Amber.mat");
            var cableChannel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_ECHO/Art/Level01/Prefabs/CableChannel.prefab");
            var shaft = new GameObject("Jump service shaft").transform;
            shaft.SetParent(finish, false);

            float start = approach.max.z, end = landing.min.z;
            float centerZ = (start + end) / 2;
            float height = approach.max.y - baseTop - .035f;
            float centerY = baseTop + height / 2;
            float halfWidth = Mathf.Min(approach.extents.x, landing.extents.x);

            // Close the view of the skybox below the gap without adding any gameplay surfaces.
            foreach (float side in new[] { -1f, 1f })
            {
                WallDetail("Shaft side lining", shaft, new Vector3(side * (halfWidth + .04f), centerY, centerZ),
                    new Vector3(.10f, height, end - start + .08f), recess);
                float rim = side < 0 ? start : end;
                WallDetail("Shaft retaining wall", shaft, new Vector3(0, centerY, rim),
                    new Vector3(halfWidth * 2 + .12f, height, .035f), steel);
                foreach (float x in new[] { -halfWidth + .21f, halfWidth - .21f })
                    WallDetail("Shaft vertical support", shaft, new Vector3(x, centerY, rim - side * .075f),
                        new Vector3(.14f, height, .13f), recess);
            }

            // The cable chase belongs to the lower service space and reads as wall hardware.
            foreach (float x in new[] { -.38f, 0, .38f })
            {
                var channel = Place(cableChannel, shaft, new Vector3(x, baseTop + height * .38f, end - .08f),
                    Quaternion.Euler(0, 0, 90));
                channel.localScale = new Vector3(height * .76f, 1, 1);
                PrefabUtility.RecordPrefabInstancePropertyModifications(channel);
            }
            foreach (Transform child in atrium)
                if (child.name == "Jump edge")
                    child.GetComponent<Renderer>().sharedMaterial = amber;
            if (shaft.GetComponentsInChildren<Collider>().Length != 0)
                throw new InvalidOperationException("The shaft dressing must stay outside the collision system.");
        }

        internal static void FinishCeilings(Transform atrium, Transform finish)
        {
            // Replace the previous point sources and ceiling tiles as one lighting pass.
            foreach (var child in atrium.Cast<Transform>().Where(child => child.name == "Atrium light").ToArray())
                Object.DestroyImmediate(child.gameObject);
            foreach (var child in finish.Cast<Transform>().Where(child =>
                child.name.StartsWith("Lower ceiling · ", StringComparison.Ordinal) ||
                child.name.StartsWith("Atrium roof · ", StringComparison.Ordinal)).ToArray())
                Object.DestroyImmediate(child.gameObject);

            var plain = Load<GameObject>("Ceiling01/Prefabs/ECHO_Ceiling_01_Plain_250.prefab");
            var vent = Load<GameObject>("Ceiling01/Prefabs/ECHO_Ceiling_02_Vent_250.prefab");
            var strips = Load<GameObject>("Ceiling01/Prefabs/ECHO_Ceiling_08_TwinEdge_250.prefab");
            var corner = Load<GameObject>("Ceiling01/Prefabs/ECHO_Ceiling_09_Corner_250.prefab");
            var lower = atrium.Find("Lower ceiling").GetComponent<BoxCollider>();
            var upper = atrium.Find("Atrium roof").GetComponent<BoxCollider>();
            // Positions are kept within the bays they light: route, jump edges, U2, and the waiting niche.
            Vector2[] corridorLights = { new Vector2(-1, 1), new Vector2(1, 6), new Vector2(-1, 11) };
            Vector2[] galleryLights = { new Vector2(1, 15), new Vector2(-1, 20), new Vector2(1, 23),
                new Vector2(-1, 27), new Vector2(1, 30), new Vector2(-1, 35), new Vector2(1, 39), new Vector2(-1, 44) };
            Vector2[] accents = { new Vector2(-4.7f, 39), new Vector2(3.8f, 39) };
            Tile(finish, lower.name, lower.bounds, true, plain, vent, strips, corridorLights);
            Tile(finish, upper.name, upper.bounds, true, plain, vent, strips, galleryLights, corner, accents);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.48f, .51f, .56f);
        }

        static void Tile(Transform parent, string name, Bounds bounds, bool ceiling, GameObject plain, GameObject alternate,
            GameObject strip = null, Vector2[] stripPositions = null, GameObject corner = null, Vector2[] cornerPositions = null)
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
                bool InTile(Vector2 light) => Mathf.Abs(light.x - position.x) < width / 2 &&
                    Mathf.Abs(light.y - position.z) < length / 2;
                if (stripPositions != null && stripPositions.Any(InTile)) prefab = strip;
                else if (cornerPositions != null && cornerPositions.Any(InTile)) prefab = corner;
                var tile = Place(prefab, parent, position, Quaternion.identity);
                tile.name = name + " · " + prefab.name;
                tile.localScale = new Vector3(width / TileSize, 1, length / TileSize);
                PrefabUtility.RecordPrefabInstancePropertyModifications(tile.gameObject);
                PrefabUtility.RecordPrefabInstancePropertyModifications(tile);
                foreach (var light in tile.GetComponentsInChildren<Light>())
                {
                    bool lowCeiling = y < 4;
                    light.intensity = lowCeiling ? 7f : prefab == corner ? 18f : 15f;
                    light.range = lowCeiling ? 6.5f : 9f;
                    light.color = prefab == corner ? new Color(1f, .94f, .83f) : new Color(.94f, .97f, 1f);
                    // A second overlapping shadow map does not add useful definition to a double strip.
                    if (prefab == strip && light.name.EndsWith("-1", StringComparison.Ordinal))
                        light.shadows = LightShadows.None;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(light);
                }
            }
        }

        internal static void FinishWalls(Transform atrium, Transform finish)
        {
            var composite = Load<Material>("Wall01/Materials/Warm composite.mat");
            var graphite = Load<Material>("Wall01/Materials/Graphite.mat");
            var railFinish = Load<Material>("Wall01/Materials/Hatch steel.mat");
            var panelMesh = Load<Mesh>("Wall01/Meshes/Continuous main.asset");
            var trim = new GameObject("Wall finish").transform;
            trim.SetParent(finish, false);

            foreach (Transform surface in atrium)
            {
                switch (surface.name)
                {
                    case "Atrium outer wall":
                    case "Atrium end wall":
                    case "Start wall":
                    case "Lower side wall":
                    case "Opaque partition":
                    case "Room front":
                    case "Room rear":
                    case "Shelter rear":
                    case "Exit rear":
                    case "U1 wall":
                    case "Gallery rail":
                    case "Balcony end":
                        break;
                    default:
                        continue;
                }

                surface.GetComponent<Renderer>().sharedMaterial = graphite;
                var bounds = surface.GetComponent<BoxCollider>().bounds;
                bool alongZ = bounds.size.x < bounds.size.z;
                bool rail = surface.name == "Gallery rail" || surface.name == "Balcony end";
                var size = alongZ
                    ? new Vector3(bounds.size.x + .028f, .20f, bounds.size.z)
                    : new Vector3(bounds.size.x, .20f, bounds.size.z + .028f);
                float datum = surface.name == "Atrium outer wall" || surface.name == "Atrium end wall"
                    ? 3f : bounds.min.y;
                var position = new Vector3(bounds.center.x, datum + size.y * .5f, bounds.center.z);
                if (!rail) WallDetail(surface.name + " plinth", trim, position, size, graphite);

                float length = alongZ ? bounds.size.z : bounds.size.x;
                int panels = Mathf.Max(1, Mathf.RoundToInt(length / 5.5f));
                var axis = alongZ ? Vector3.forward : Vector3.right;
                var normal = alongZ ? Vector3.right : Vector3.forward;
                float bottom = datum + (rail ? .065f : .20f);
                float top = bounds.max.y - (rail ? .065f : .015f);
                float width = length / panels;
                var start = new Vector3(bounds.center.x, (bottom + top) / 2, bounds.center.z) - axis * (length / 2);
                var meshSize = panelMesh.bounds.size;
                var scale = new Vector3((width - .032f) / meshSize.x, (top - bottom) / meshSize.y, .026f / meshSize.z);
                foreach (float side in new[] {-1f, 1f})
                {
                    var rotation = Quaternion.LookRotation(-normal * side);
                    var face = Vector3.Scale(bounds.extents, normal) * side;
                    for (int i = 0; i < panels; i++)
                    {
                        var panel = new GameObject(surface.name + " · Wall01 panel");
                        panel.transform.SetParent(trim, false);
                        var center = start + face + axis * ((i + .5f) * width);
                        panel.transform.SetPositionAndRotation(center - rotation * Vector3.Scale(panelMesh.bounds.center, scale), rotation);
                        panel.transform.localScale = scale;
                        panel.AddComponent<MeshFilter>().sharedMesh = panelMesh;
                        var renderer = panel.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial = rail ? railFinish : composite;
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                    }
                }
            }

            AddStairHatch(trim);
            var marker = Load<Material>("Wall01/Materials/Turquoise marker.mat");
            foreach (Transform jamb in atrium)
            {
                if (jamb.name != "D1 jamb" && jamb.name != "Exit jamb") continue;
                var bounds = jamb.GetComponent<BoxCollider>().bounds;
                var face = new Vector3(bounds.center.x, bounds.min.y + 1.02f, bounds.min.z);
                WallDetail("Portal trim", trim, face - Vector3.forward * .013f, new Vector3(.15f, 1.08f, .036f), graphite);
                WallDetail("Portal marker", trim, face - Vector3.forward * .033f + Vector3.up * .32f,
                    new Vector3(.073f, .17f, .006f), marker);
            }
        }

        static void AddStairHatch(Transform parent)
        {
            var service = Load<GameObject>("Wall01/Prefabs/ECHO_Wall_Service_250x380.prefab");
            var hatch = new GameObject("Stair service hatch").transform;
            hatch.SetParent(parent, false);
            hatch.SetPositionAndRotation(new Vector3(2.385f, 0, 10.8f), Quaternion.Euler(0, 90, 0));
            foreach (Transform part in service.transform)
            {
                if (part.name != "Inspection hatch" && part.name != "Service recess" &&
                    part.name != "Recessed handle" && !part.name.StartsWith("Hatch ", StringComparison.Ordinal) &&
                    !part.name.StartsWith("Vent slot ", StringComparison.Ordinal)) continue;
                var detail = new GameObject(part.name);
                detail.transform.SetParent(hatch, false);
                detail.transform.SetLocalPositionAndRotation(part.localPosition, part.localRotation);
                detail.transform.localScale = part.localScale;
                detail.AddComponent<MeshFilter>().sharedMesh = part.GetComponent<MeshFilter>().sharedMesh;
                detail.AddComponent<MeshRenderer>().sharedMaterials = part.GetComponent<MeshRenderer>().sharedMaterials;
            }
        }

        static Renderer WallDetail(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            var detail = Level02Builder.Cube(name, parent.gameObject, position, size, material);
            Object.DestroyImmediate(detail.GetComponent<BoxCollider>());
            return detail.GetComponent<Renderer>();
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
