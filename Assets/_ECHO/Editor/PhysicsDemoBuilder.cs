using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace EchoGame.Editor
{
    public static class PhysicsDemoBuilder
    {
        public const string ScenePath = "Assets/_ECHO/Scenes/Demos/PhysicsCollidersDemo.unity";
        const string Art = "Assets/_ECHO/Art/PhysicsDemo";
        const string Modules = "Assets/_ECHO/Art/Modular/";
        static Transform root, architecture, physics;
        static readonly List<Rigidbody> bodies = new List<Rigidbody>();
        static Material graphite, cargo, metal, rubber, lightMaterial;

        [MenuItem("Tools/ECHO/Demonstrations/Open physics and colliders")]
        public static void Open()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }

        public static void BuildAndValidate()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Build in an isolated batch project.");
            System.IO.Directory.CreateDirectory(Art + "/Meshes"); AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            root = Group("ECHO / Physics workshop — editor only", null);
            architecture = Group("Architecture / accepted game modules and static collision", root);
            physics = Group("Physics / movable cargo", root); bodies.Clear();
            var demo = root.gameObject.AddComponent<PhysicsDemo>();
            graphite = Existing("Wall01/Materials/Graphite.mat");
            cargo = Mat("Cargo composite", new Color(.48f, .47f, .4f), .08f);
            metal = Mat("Cargo frame", new Color(.12f, .17f, .18f), .65f);
            rubber = Mat("Test ball", new Color(.18f, .38f, .38f), .05f);
            lightMaterial = Mat("Delivery lamp", new Color(.1f, .6f, .45f), .1f);
            lightMaterial.EnableKeyword("_EMISSION");
            var grip = new PhysicsMaterial("Workshop contact") { staticFriction = .65f, dynamicFriction = .5f, bounciness = .05f };
            AssetDatabase.CreateAsset(grip, Art + "/Workshop contact.physicMaterial");
            // Native module sizes; invisible, simple static backstops match the rendered shell.
            Box("Floor collision", architecture, new Vector3(0, -.2f, 10), new Vector3(15.5f, .4f, 20.5f), null);
            Box("Ceiling collision", architecture, new Vector3(0, 3.9f, 10), new Vector3(15.5f, .2f, 20.5f), null);
            for (int x = 0; x < 6; x++) for (int z = 0; z < 8; z++)
            {
                var p = new Vector3(-6.25f + x * 2.5f, 0, 1.25f + z * 2.5f);
                Module("Floor01", (x == 0 && z % 3 == 1) ? "ECHO_Floor_Service_250" : "ECHO_Floor_Plain_250", p);
                Module("Ceiling01", (x == 1 || x == 4) && z % 2 == 0 ? "ECHO_Ceiling_08_TwinEdge_250" : "ECHO_Ceiling_01_Plain_250", p + Vector3.up * 3.8f);
            }
            for (int z = 0; z < 8; z++)
            {
                Module("Wall01", z % 3 == 1 ? "ECHO_Wall_Service_250x380" : "ECHO_Wall_Plain_250x380", new Vector3(-7.5f, 0, 1.25f + z * 2.5f), -90);
                Module("Wall01", z % 3 == 0 ? "ECHO_Wall_Light_250x380" : "ECHO_Wall_Plain_250x380", new Vector3(7.5f, 0, 1.25f + z * 2.5f), 90);
            }
            for (int x = 0; x < 6; x++)
            {
                Module("Wall01", "ECHO_Wall_Plain_250x380", new Vector3(-6.25f + x * 2.5f, 0, 0), 180);
                Module("Wall01", "ECHO_Wall_Service_250x380", new Vector3(-6.25f + x * 2.5f, 0, 20));
            }
            Box("West collision", architecture, new Vector3(-7.5f, 1.9f, 10), new Vector3(.36f, 3.8f, 20.5f), null);
            Box("East collision", architecture, new Vector3(7.5f, 1.9f, 10), new Vector3(.36f, 3.8f, 20.5f), null);
            Box("South collision", architecture, new Vector3(0, 1.9f, 0), new Vector3(15, 3.8f, .36f), null);
            Box("North collision", architecture, new Vector3(0, 1.9f, 20), new Vector3(15, 3.8f, .36f), null);

            foreach (int side in new[] { -1, 1 })
            {
                Box("Partition backstop", architecture, new Vector3(side * 5, 1.9f, 12.5f), new Vector3(5, 3.8f, .7f), null);
                foreach (float x in new[] { 3.75f, 6.25f })
                {
                    Module("Wall01", "ECHO_Wall_Service_250x380", new Vector3(side * x, 0, 12.35f));
                    Module("Wall01", "ECHO_Wall_Plain_250x380", new Vector3(side * x, 0, 12.65f), 180);
                }
                Box("Doorway infill", architecture, new Vector3(side * 2, 1.9f, 12.5f), new Vector3(1, 3.8f, .4f), graphite);
            }
            Box("Door lintel", architecture, new Vector3(0, 3.65f, 12.5f), new Vector3(3, .3f, .4f), graphite);
            var doorObject = Module("Door01", "ECHO_Door_01_Basic_300x340", new Vector3(0, 0, 12.5f));
            demo.Door = doorObject.GetComponent<DoorController>(); demo.Door.ResetMechanism();
            var doorAccess = doorObject.AddComponent<BoxCollider>(); doorAccess.isTrigger = true;
            doorAccess.center = Vector3.up * 1.7f; doorAccess.size = new Vector3(3.3f, 3.4f, .8f);
            // The same first-person controller, collision dimensions and camera as campaign levels.
            var spawn = Group("PlayerSpawn", root); spawn.position = new Vector3(0, .03f, 2);
            var playerObject = Group("Player", root).gameObject; playerObject.transform.position = spawn.position;
            var controller = playerObject.AddComponent<CharacterController>(); controller.height = 1.8f; controller.radius = .32f;
            controller.center = Vector3.up * .9f; controller.stepOffset = .25f; controller.skinWidth = .025f;
            var player = playerObject.AddComponent<PlayerController>();
            var camera = Group("First Person Camera", player.transform).gameObject.AddComponent<Camera>();
            camera.transform.localPosition = Vector3.up * 1.65f; camera.fieldOfView = 75;
            camera.nearClipPlane = .06f; camera.farClipPlane = 100; camera.tag = "MainCamera";
            camera.gameObject.AddComponent<AudioListener>(); player.View = camera.transform;
            demo.Player = player; demo.Spawn = spawn; playerObject.AddComponent<PhysicsDemoPush>().Demo = demo;
            Crosshair();

            // Cargo is already assembled in the room, rather than suspended over presentation stands.
            for (int level = 0; level < 3; level++) for (int column = 0; column < 2; column++)
                Crate("Stack crate " + level + "-" + column, new Vector3(-3.8f + column * .95f, .47f + level * .94f, 7), .9f, 5);
            Crate("Heavy cargo / 35 kg", new Vector3(-5.8f, .66f, 9), 1.3f, 35);
            Crate("Carry crate / 4 kg", new Vector3(1.8f, .42f, 5), .8f, 4);
            Barrel(new Vector3(-5.7f, .62f, 5.5f)); Barrel(new Vector3(-5.7f, .62f, 7));
            Ramp();
            var ball = Shape("Rolling sphere / Rigidbody", PrimitiveType.Sphere, physics, new Vector3(4, 2.15f, 9), Vector3.one * .7f, rubber);
            Body(ball, 2); ball.GetComponent<Collider>().sharedMaterial = grip;
            // Walkable steps and a raised landing in the rear chamber.
            for (int i = 0; i < 4; i++) Box("Walkable step " + i, architecture, new Vector3(5.5f, (i + 1) * .1f, 14 + i * .55f), new Vector3(2, (i + 1) * .2f, .55f), graphite);
            Box("Raised landing", architecture, new Vector3(5.5f, .4f, 17), new Vector3(2, .8f, 3), graphite);
            Box("Seesaw support", architecture, new Vector3(-3.7f, .4f, 16.5f), new Vector3(.5f, .8f, 1.6f), metal);
            var beam = Box("Hinged balance beam", physics, new Vector3(-3.7f, 1.05f, 16.5f), new Vector3(4.5f, .18f, 1.3f), cargo);
            var beamBody = Body(beam, 30); var hinge = beam.AddComponent<HingeJoint>();
            hinge.autoConfigureConnectedAnchor = false; hinge.axis = Vector3.forward; hinge.anchor = Vector3.zero;
            hinge.connectedAnchor = beam.transform.position; hinge.useLimits = true;
            hinge.limits = new JointLimits { min = -20, max = 20 };
            Crate("Balance weight", new Vector3(-5.2f, 1.6f, 16.5f), .8f, 8);

            var delivery = Group("Delivery trigger / cargo detection", root).gameObject;
            delivery.transform.position = new Vector3(2.3f, .6f, 17.5f);
            var triggerBox = delivery.AddComponent<BoxCollider>(); triggerBox.isTrigger = true; triggerBox.size = new Vector3(2, 1.2f, 2);
            var probe = Crate("Delivery cargo", new Vector3(1, .42f, 15), .8f, 4);
            var trigger = delivery.AddComponent<PhysicsDemoTrigger>(); trigger.Target = probe;
            trigger.Lamp = Box("Delivery floor indicator", architecture, new Vector3(2.3f, .015f, 17.5f), new Vector3(2, .02f, 2), lightMaterial).GetComponent<Renderer>();
            // This indicator is visual only: the room's floor provides the physical support.
            UnityEngine.Object.DestroyImmediate(trigger.Lamp.GetComponent<Collider>());
            trigger.Indicator = Sign("ЗОНА ДОСТАВКИ", new Vector3(2.3f, 2.2f, 19.7f), 0, new Vector2(3.5f, .65f), 2.4f);
            trigger.ResetIndicator(); demo.Trigger = trigger; demo.Bodies = bodies.ToArray(); demo.ShowColliders = false;
            Sign("ECHO / ТЕХНИЧЕСКИЙ ПОЛИГОН\nWASD — движение   Мышь — обзор   Space — прыжок\nE — взять / отпустить груз или открыть дверь\nЛКМ — толчок / бросок   R — сброс   C — коллайдеры\nEsc — освободить / захватить курсор", new Vector3(-3.8f, 2.2f, .18f), 180, new Vector2(6, 2), 2.2f);
            for (int z = 0; z < 5; z++)
            {
                var lamp = Group("Room fill " + z, architecture).gameObject.AddComponent<Light>(); lamp.type = LightType.Point;
                lamp.transform.position = new Vector3(0, 3.45f, 2 + z * 4); lamp.range = 9; lamp.intensity = 2.5f;
                lamp.color = new Color(.76f, .88f, 1);
            }
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.3f, .34f, .38f);
            foreach (var body in bodies)
                foreach (var collider in body.GetComponentsInChildren<Collider>()) if (!collider.sharedMaterial) collider.sharedMaterial = grip;
            if (EditorBuildSettings.scenes.Any(s => s.path == ScenePath)) throw new Exception("Demo must remain outside Build Settings.");
            EditorSceneManager.SaveScene(scene, ScenePath); AssetDatabase.SaveAssets();
            Debug.Log("ECHO playable physics workshop saved. Rigidbody count: " + bodies.Count);
        }

        static Transform Group(string name, Transform parent)
        { var go = new GameObject(name); go.transform.SetParent(parent, false); return go.transform; }
        static Material Existing(string path) => AssetDatabase.LoadAssetAtPath<Material>(Modules + path);
        static GameObject Module(string section, string name, Vector3 position, float yaw = 0)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Modules + section + "/Prefabs/" + name + ".prefab");
            if (!source) throw new Exception("Missing game module: " + name);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(source, architecture);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            foreach (var light in go.GetComponentsInChildren<Light>())
            {
                var data = new SerializedObject(light.GetUniversalAdditionalLightData());
                data.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow;
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(light.GetUniversalAdditionalLightData());
            }
            return go;
        }
        static Material Mat(string name, Color color, float metallic)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Art + "/" + name + ".mat");
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, Art + "/" + name + ".mat"); }
            m.color = color; m.SetFloat("_Metallic", metallic); m.SetFloat("_Smoothness", .3f); EditorUtility.SetDirty(m); return m;
        }
        static GameObject Shape(string name, PrimitiveType type, Transform parent, Vector3 p, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type); go.name = name; go.transform.SetParent(parent, false);
            go.transform.position = p; go.transform.localScale = scale;
            if (material) go.GetComponent<Renderer>().sharedMaterial = material; else UnityEngine.Object.DestroyImmediate(go.GetComponent<Renderer>());
            return go;
        }
        static GameObject Box(string name, Transform parent, Vector3 p, Vector3 scale, Material m) => Shape(name, PrimitiveType.Cube, parent, p, scale, m);
        static Rigidbody Body(GameObject go, float mass)
        {
            var rb = go.AddComponent<Rigidbody>(); rb.mass = mass; rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; bodies.Add(rb); return rb;
        }
        static Rigidbody Crate(string name, Vector3 p, float size, float mass)
        {
            var go = Box(name, physics, p, Vector3.one * size, cargo);
            // Physical volume is one box; rails are render-only children travelling with it.
            for (int axis = 0; axis < 3; axis++) for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2)
            {
                var rail = Box("Frame rail", go.transform, p, Vector3.one, metal);
                UnityEngine.Object.DestroyImmediate(rail.GetComponent<Collider>());
                rail.transform.localScale = axis == 0 ? new Vector3(1.02f, .065f, .065f) : axis == 1 ? new Vector3(.065f, 1.02f, .065f) : new Vector3(.065f, .065f, 1.02f);
                rail.transform.localPosition = axis == 0 ? new Vector3(0, a * .48f, b * .48f) : axis == 1 ? new Vector3(a * .48f, 0, b * .48f) : new Vector3(a * .48f, b * .48f, 0);
            }
            return Body(go, mass);
        }
        static void Barrel(Vector3 p)
        {
            var go = Shape("Cargo drum / convex MeshCollider", PrimitiveType.Cylinder, physics, p, new Vector3(.85f, .6f, .85f), metal);
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            var collider = go.AddComponent<MeshCollider>(); collider.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh; collider.convex = true;
            Body(go, 12);
        }
        static void Ramp()
        {
            var go = Group("Walkable cargo ramp / static MeshCollider", architecture).gameObject;
            go.transform.position = new Vector3(4, 0, 8);
            var mesh = new Mesh { name = "Workshop ramp" };
            mesh.vertices = new[] { new Vector3(-1.3f,0,-2),new Vector3(1.3f,0,-2),new Vector3(-1.3f,0,2),new Vector3(1.3f,0,2),new Vector3(-1.3f,1.6f,2),new Vector3(1.3f,1.6f,2) };
            mesh.triangles = new[] { 0,4,1,1,4,5, 0,2,4, 1,5,3, 2,3,5,2,5,4, 0,1,3,0,3,2 };
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh, Art + "/Meshes/Workshop ramp.asset");
            go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = graphite;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }
        static TMP_Text Sign(string text, Vector3 p, float yaw, Vector2 size, float fontSize)
        {
            var go = Group("Workshop sign", architecture).gameObject; go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
            var label = go.AddComponent<TextMeshPro>(); label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_ECHO/UI/Fonts/ECHO UI SDF.asset");
            label.text = text; label.fontSize = fontSize; label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = size; label.color = new Color(.65f, .82f, .81f); return label;
        }
        static void Crosshair()
        {
            var canvas = Group("Crosshair", root).gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var go = new GameObject("Dot", typeof(RectTransform), typeof(Image)); go.transform.SetParent(canvas.transform, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.sizeDelta = new Vector2(3, 3);
            go.GetComponent<Image>().color = new Color(.8f, .9f, .9f, .75f);
        }
    }
}
