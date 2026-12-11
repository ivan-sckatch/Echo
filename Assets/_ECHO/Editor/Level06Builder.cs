using System.Collections.Generic;
using System.IO;
using EchoGame.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static EchoGame.Editor.Level02Builder;
namespace EchoGame.Editor
{
    public static class Level06Builder
    {
        public const string ScenePath = "Assets/_ECHO/Scenes/Levels/Level_06.unity";
        const string Materials = "Assets/_ECHO/Materials/Level06/", Prefabs = "Assets/_ECHO/Prefabs/Physics/";
        static Material grey, cyan, yellow, orange, purple, red, green;
        [MenuItem("Tools/ECHO/Build Level 06 Razryv")]
        public static void Build() { if (!EditorApplication.isPlaying && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildBatch(); }
        public static void BuildBatch()
        {
            if (EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                throw new System.InvalidOperationException("Save the current scene and stop Play Mode before building Level 06.");
            Directory.CreateDirectory(Materials); Directory.CreateDirectory(Prefabs); AssetDatabase.Refresh();
            InstallMenuSlot();
            grey = Mat("Architecture", new Color(.35f,.39f,.43f)); cyan = Mat("Phase", new Color(.12f,.7f,.88f));
            yellow = Mat("Mechanism", new Color(.95f,.73f,.12f)); orange = Mat("Physics", new Color(.96f,.38f,.08f));
            purple = Mat("Temporal", new Color(.65f,.24f,.9f)); red = Mat("Danger", new Color(.7f,.08f,.09f)); green = Mat("Active", new Color(.1f,.85f,.3f));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = Node("Level_06"); var env = Node("Environment", root); var mechanisms = Node("Mechanisms", root);
            var objects = Node("PhysicsObjects", root); var managers = Node("Managers", root); var lighting = Node("Lighting", root);
            var tutorial = Node("Section_01_PhysicsTutorial", env); var bridgeRoom = Node("Section_02_Bridge", env);
            var chainRoom = Node("Section_03_PhysicsChain", env); var final = Node("Section_04_FinalPuzzle", env);
            Room(tutorial, new Vector3(0,0,-2), new Vector2(12,12));
            Room(bridgeRoom, new Vector3(0,0,14), new Vector2(12,20));
            Room(chainRoom, new Vector3(3,0,35), new Vector2(18,12));
            Room(final, new Vector3(-3,3,56), new Vector2(12,14));
            Portal(chainRoom,29,-6,12,0,0);
            Portal(final,49,-9,3,-3,3);
            // Partition portals, ceilings and enclosing pit walls prevent lateral routes and jump shortcuts.
            Portal(tutorial, 4, -6, 6, 0, 0);
            foreach (float x in new[] {-6f,6f}) Cube("Pit casing",env,new Vector3(x,-.5f,26.5f),new Vector3(.4f,9,5),grey);
            foreach (float x in new[] {-6f,3f}) Cube("Lift shaft casing",env,new Vector3(x,1,45),new Vector3(.4f,12,8),grey);
            Cube("Rear bulkhead",tutorial,new Vector3(0,2,-8),new Vector3(12,4,.4f),grey);
            // Only the deck spans the five metre gap. High rails close the edges of both banks.
            foreach (float x in new[] {-4f,4f})
            {
                Cube("Gap bank rail",bridgeRoom,new Vector3(x,1.4f,23.8f),new Vector3(4,2.8f,.4f),grey);
            }
            // Node in a backward-facing side alcove; the baffle cuts the beam before the approach.
            Cube("Node alcove baffle",bridgeRoom,new Vector3(-3.6f,2,11),new Vector3(4.8f,4,.4f),grey);
            var glass=Mat("Observation glass",new Color(.15f,.65f,.8f,.12f));
            glass.SetFloat("_Surface",1);glass.SetFloat("_ZWrite",0);
            glass.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);glass.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");glass.renderQueue=3000;
            Cube("Observation safety glass",chainRoom,new Vector3(3.8f,1.25f,35),new Vector3(.2f,2.5f,10),glass);
            foreach(float z in new[]{30f,35f,40f})Cube("Observation frame post",chainRoom,new Vector3(3.8f,1.25f,z),new Vector3(.25f,2.5f,.1f),cyan);
            Cube("Observation frame rail",chainRoom,new Vector3(3.8f,2.5f,35),new Vector3(.25f,.1f,10),cyan);
            Cube("Fall zone",env,new Vector3(0,-6,28),new Vector3(30,.3f,80),red);
            var game = Node("GameManager",managers).AddComponent<GameManager>();
            var cycles = Node("TimeCycleManager",managers).AddComponent<TimeCycleManager>(); game.Cycles=cycles;cycles.Game=game;
            var spawn=Node("PlayerSpawn",root).transform;spawn.position=new Vector3(0,.03f,-6);
            var playerObject=Node("Player",root);playerObject.layer=2;playerObject.transform.position=spawn.position;
            var cc=playerObject.AddComponent<CharacterController>();cc.height=1.8f;cc.radius=.32f;cc.center=Vector3.up*.9f;cc.stepOffset=.25f;cc.skinWidth=.025f;
            var player=playerObject.AddComponent<PlayerController>();
            var camera=Node("First Person Camera",playerObject).AddComponent<Camera>();camera.tag="MainCamera";camera.transform.localPosition=Vector3.up*1.65f;
            camera.nearClipPlane=.06f;camera.farClipPlane=120;camera.fieldOfView=75;camera.gameObject.AddComponent<AudioListener>();player.View=camera.transform;
            var scanner=playerObject.AddComponent<TemporalScanner>();scanner.View=camera.transform;scanner.Range=12;player.Scanner=scanner;
            var echoes=Node("EchoManager",managers).AddComponent<EchoManager>();echoes.MaximumEchoes=2;echoes.ConcurrentIntervals=false;echoes.ShareSingleSlot=false;
            echoes.Container=Node("EchoContainer",root).transform;echoes.Prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_ECHO/Prefabs/Echoes/Echo.prefab").GetComponent<EchoPlayback>();
            var level=Node("PhysicsPuzzle",managers).AddComponent<Level06Controller>();level.Cycles=cycles;
            cycles.PhysicsPuzzle=level;cycles.CycleResettables=new MonoBehaviour[]{level};cycles.Player=player;cycles.Spawn=spawn;cycles.Echoes=echoes;
            cycles.Recorder=playerObject.AddComponent<EchoRecorder>();cycles.Duration=90;cycles.AutoStartRecording=true;cycles.LevelName="06 · Разрыв";cycles.FallResetHeight=-3;
            level.TutorialPlate=Plate(mechanisms,"Tutorial mass plate",new Vector3(-3,.06f,0),8);
            level.TutorialDoor=Door("Tutorial door",mechanisms,4,red,green);
            var cube=Cube("Physics cube · 10 kg",objects,new Vector3(-3,.55f,-3),Vector3.one,orange);
            var cubeBody=cube.AddComponent<Rigidbody>();cubeBody.mass=10;cubeBody.interpolation=RigidbodyInterpolation.Interpolate;cubeBody.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            level.Cube=cube.AddComponent<PhysicsResettable>();level.Carry=cube.AddComponent<PhysicsCarry>();SavePrefab(cube,"PhysicsCube");level.Carry.Cycles=cycles;player.CarryObject=level.Carry;
            level.BridgeNode=Phase(mechanisms,"Bridge phase node","L06_Bridge",new Vector3(-5.65f,1.65f,8),cyan);
            level.Bridge=Motion(mechanisms,"Extendable bridge",new Vector3(-5,-.2f,26.5f),new Vector3(0,-.2f,26.5f),new Vector3(3.6f,.4f,5),cyan,2.5f);
            SavePrefab(level.Bridge.gameObject,"ExtendableBridge");
            level.Bridge.Section=1;
            var checkpoints=Node("CheckpointManager",managers).AddComponent<GeometryCheckpointManager>();level.Checkpoints=checkpoints;
            checkpoints.Cycles=cycles;checkpoints.Mechanisms=new[]{level.Bridge};checkpoints.Announce=false;
            checkpoints.SectionSpawns=new[]{spawn,Marker(root,"BridgeSpawn",new Vector3(0,.03f,6)),Marker(root,"ChainSpawn",new Vector3(0,.03f,31))};
            checkpoints.Checkpoints=new[]{Marker(root,"TutorialCheckpoint",new Vector3(0,0,5.6f)),Marker(root,"BridgeCheckpoint",new Vector3(0,0,30.5f))};
            checkpoints.CheckpointVisuals=new Renderer[2];checkpoints.CheckpointLights=new Light[2];checkpoints.PendingMaterial=yellow;checkpoints.FixedMaterial=green;
            for(int i=0;i<2;i++)
            {
                var pos=checkpoints.Checkpoints[i].position;
                checkpoints.CheckpointVisuals[i]=Cube("Checkpoint pad "+(i+1),mechanisms,pos+Vector3.up*.012f,new Vector3(2,.024f,1),yellow).GetComponent<Renderer>();
                var glow=Node("Checkpoint glow "+(i+1),lighting).AddComponent<Light>();glow.transform.position=pos+Vector3.up*.4f;glow.color=Color.green;glow.range=3;checkpoints.CheckpointLights[i]=glow;
            }
            // Six metre ramp, twenty degrees down along +Z, fully physical ball and enclosed receiver.
            var ramp=Cube("Gravity ramp · 20 degrees",chainRoom,new Vector3(7,1.43f,34),new Vector3(2,.24f,6),yellow);
            ramp.transform.rotation=Quaternion.Euler(20,0,0);
            foreach(float x in new[]{5.9f,8.1f})
            {
                var rail=Cube("Ramp guide",chainRoom,new Vector3(x,1.9f,34),new Vector3(.2f,1,6.4f),grey);rail.transform.rotation=ramp.transform.rotation;
            }
            Cube("Ramp back stop",chainRoom,new Vector3(7,3,30.85f),new Vector3(2.4f,2,.25f),grey);
            var gate=Motion(mechanisms,"Ball retention gate",new Vector3(7,2.5f,31.8f),new Vector3(7,4.2f,31.8f),new Vector3(2.2f,1.5f,.2f),yellow,.3f);
            var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);ball.name="Physics ball · 5 kg";ball.transform.SetParent(objects.transform);ball.transform.position=new Vector3(7,2.95f,31.15f);ball.transform.localScale=Vector3.one*.8f;ball.GetComponent<Renderer>().sharedMaterial=orange;
            var ballBody=ball.AddComponent<Rigidbody>();ballBody.mass=5;ballBody.interpolation=RigidbodyInterpolation.Interpolate;ballBody.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;ballBody.maxAngularVelocity=30;ballBody.linearDamping=.08f;
            level.Ball=ball.AddComponent<PhysicsResettable>();SavePrefab(ball,"PhysicsBall");
            Cube("Receiver runway",chainRoom,new Vector3(7,.18f,38.5f),new Vector3(2.4f,.36f,5),yellow);
            foreach(float x in new[]{5.7f,8.3f}) Cube("Receiver guide",chainRoom,new Vector3(x,.9f,38.6f),new Vector3(.2f,1.8f,5.2f),grey);
            Cube("Receiver end stop",chainRoom,new Vector3(7,.9f,40.5f),new Vector3(2.8f,1.8f,.35f),grey);
            level.Receiver=Plate(mechanisms,"Ball receiver · 4 kg",new Vector3(7,.4f,39.6f),4,new Vector3(1.15f,.4f,.75f));
            var friction=new PhysicsMaterial("L06 receiver friction"){dynamicFriction=.6f,staticFriction=.6f,bounciness=0,frictionCombine=PhysicsMaterialCombine.Maximum};
            string frictionPath=Materials+"Receiver.physicsMaterial";var existing=AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(frictionPath);
            if(existing){Object.DestroyImmediate(friction);friction=existing;}else AssetDatabase.CreateAsset(friction,frictionPath);
            level.Receiver.GetComponent<BoxCollider>().sharedMaterial=friction;
            var push=Cube("Mechanical pusher",mechanisms,new Vector3(7,.65f,36.8f),new Vector3(1.8f,.1f,.15f),yellow);
            Object.DestroyImmediate(push.GetComponent<Collider>());level.Pusher=push.AddComponent<MechanicalPusher>();level.Pusher.HalfExtents=new Vector3(1,.65f,.45f);level.Pusher.Impulse=15;
            level.Pusher.Face=push.GetComponent<Renderer>();level.Pusher.ReadyMaterial=yellow;level.Pusher.FiredMaterial=green;
            // Keep the sensing transform unscaled so configured world-metre overlap extents stay readable.
            SavePrefab(push,"MechanicalPusher");
            var control=Cube("Release control · F",mechanisms,new Vector3(1.5f,1.65f,32),new Vector3(.7f,.7f,.4f),yellow);
            level.Release=control.AddComponent<ReleaseGate>();level.Release.Gate=gate;SavePrefab(control,"ReleaseGate");level.Release.Level=level;
            var recovery=Cube("Restore chain · F",mechanisms,new Vector3(-.5f,1.3f,32),new Vector3(.7f,.7f,.4f),purple).AddComponent<PhysicsChainRecovery>();recovery.Level=level;
            var lift=Cube("Moving platform",mechanisms,new Vector3(-3,-.25f,42.5f),new Vector3(3,.5f,3),yellow);
            var liftBody=lift.AddComponent<Rigidbody>();liftBody.isKinematic=true;liftBody.useGravity=false;liftBody.interpolation=RigidbodyInterpolation.Interpolate;
            level.Platform=lift.AddComponent<MovingPlatform>();level.Platform.StartPosition=lift.transform.position;level.Platform.EndPosition=new Vector3(-3,2.75f,49);level.Platform.Speed=2;level.Platform.BoardingSeconds=4;
            SavePrefab(lift,"MovingPlatform");level.Platform.Player=player;
            level.ResearchRamp=Cube("Research access ramp",env,new Vector3(-3,1.35f,45),new Vector3(3,.3f,Mathf.Sqrt(73)),grey);
            level.ResearchRamp.transform.rotation=Quaternion.Euler(-Mathf.Atan2(3,8)*Mathf.Rad2Deg,0,0);
            level.ResearchRamp.SetActive(false);
            // Guard the shaft banks outside the boarding lane.
            Cube("Lift east bank barrier",chainRoom,new Vector3(5,1.5f,40.9f),new Vector3(12,3,.25f),grey);
            Cube("Lift west bank barrier",chainRoom,new Vector3(-5.5f,1.5f,40.9f),new Vector3(1,3,.25f),grey);
            level.Terminal=Phase(mechanisms,"Exit temporal terminal","L06_Terminal",new Vector3(-8.65f,4.65f,51),purple);
            // Screen the terminal from the sluice approach so a single player cannot hold both ends.
            Cube("Terminal alcove baffle",final,new Vector3(-7.4f,5.7f,52.3f),new Vector3(3.2f,5.4f,.4f),grey);
            // The entire completion volume remains beyond the scanner's twelve metre reach.
            Portal(final,60,-9,3,1,3);
            level.FinalDoor=Door("Final sluice",mechanisms,0,red,green);level.FinalDoor.transform.position=new Vector3(1,3,60);level.FinalDoor.ResetMechanism();
            Cube("Exit rear wall",final,new Vector3(-3,5,63),new Vector3(12,4,.4f),grey);
            var exit=Node("LevelExit",root).AddComponent<LevelCompletion>();exit.transform.position=new Vector3(1,3,62);exit.HalfExtents=new Vector3(1.2f,.7f,.6f);cycles.Exit=exit;
            var simulation=Node("ScanSimulation",managers).AddComponent<ScanSimulation>();simulation.Game=game;simulation.Cycles=cycles;simulation.PlayerScanner=scanner;simulation.DetectionMask=~(1<<2);simulation.Nodes=new[]{level.BridgeNode,level.Terminal};simulation.TutorialHints=false;simulation.SynchronizationHints=false;
            simulation.PlayerBeamMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_ECHO/Materials/Scanner/Player scan beam.mat");simulation.EchoBeamMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_ECHO/Materials/Scanner/Echo scan beam.mat");cycles.Scanning=simulation;
            cycles.UI=EchoUIBuilder.Install(game,cycles);
            game.Interaction.Mask=~(1<<2);
            cycles.UI.GetComponent<UIEventBridge>().ShowGameplayText=false;
            Object.FindAnyObjectByType<HUDController>().ShowGameplayText=false;
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.62f,.67f,.72f);
            foreach(var pos in new[]{new Vector3(0,3,-2),new Vector3(0,3,15),new Vector3(3,5,35),new Vector3(-3,6,55)})
            {var light=Node("Room light",lighting).AddComponent<Light>();light.transform.position=pos;light.type=LightType.Point;light.range=22;light.intensity=3;}
            // Floor strips show phase/physical connections without adding a new HUD layout.
            Cube("Bridge signal cable",bridgeRoom,new Vector3(-1,.015f,17),new Vector3(.08f,.03f,12),cyan);
            Cube("Receiver lift signal",chainRoom,new Vector3(2,.02f,40.5f),new Vector3(9,.04f,.08f),yellow);
            EditorSceneManager.SaveScene(scene,ScenePath);
            var scenes=new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);scenes.RemoveAll(s=>s.path==ScenePath);scenes.Add(new EditorBuildSettingsScene(ScenePath,true));EditorBuildSettings.scenes=scenes.ToArray();AssetDatabase.SaveAssets();
            Debug.Log("ECHO Level 06: saved four sections, physical chain, two echoes, 90s cycle.");
        }
        static Material Mat(string name,Color color)
        {
            string path=Materials+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}mat.SetColor("_BaseColor",color);EditorUtility.SetDirty(mat);return mat;
        }
        static Transform Marker(GameObject parent,string name,Vector3 position)
        {var marker=Node(name,parent).transform;marker.position=position;return marker;}
        static void InstallMenuSlot()
        {
            const string path="Assets/_ECHO/UI/Prefabs/EchoUI.prefab";
            var content=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var menu=content.GetComponentInChildren<LevelSelectUI>(true);
                if(!menu.SixthLevel)
                {
                    menu.SixthLevel=Object.Instantiate(menu.FifthLevel,menu.FifthLevel.transform.parent);
                    menu.SixthLevel.name="06 · Разрыв";
                    menu.SixthLevel.GetComponent<RectTransform>().anchoredPosition=menu.FifthLevel.GetComponent<RectTransform>().anchoredPosition+Vector2.down*80;
                    menu.SixthLevel.GetComponentInChildren<TMPro.TMP_Text>(true).text="06 · Разрыв";
                    PrefabUtility.SaveAsPrefabAsset(content,path);
                }
            }
            finally {PrefabUtility.UnloadPrefabContents(content);}
        }
        static void SavePrefab(GameObject go,string name)=>PrefabUtility.SaveAsPrefabAsset(go,Prefabs+name+".prefab");
        static void Room(GameObject parent,Vector3 center,Vector2 size)
        {
            Cube("Floor",parent,center-Vector3.up*.25f,new Vector3(size.x,.5f,size.y),grey);
            Cube("Ceiling",parent,center+Vector3.up*5.5f,new Vector3(size.x,.3f,size.y),grey);
            foreach(float x in new[]{center.x-size.x/2,center.x+size.x/2})Cube("Side wall",parent,new Vector3(x,center.y+2.7f,center.z),new Vector3(.3f,5.4f,size.y),grey);
        }
        static void Portal(GameObject parent,float z,float left,float right,float x,float y)
        {
            float gap=1.5f;
            Cube("Portal west",parent,new Vector3((left+x-gap)/2,y+2.7f,z),new Vector3(x-gap-left,5.4f,.4f),grey);
            Cube("Portal east",parent,new Vector3((right+x+gap)/2,y+2.7f,z),new Vector3(right-x-gap,5.4f,.4f),grey);
            Cube("Portal lintel",parent,new Vector3(x,y+4.45f,z),new Vector3(3,1.9f,.4f),grey);
        }
        static PhaseNode Phase(GameObject parent,string name,string id,Vector3 pos,Material idle)
        {
            var node=Cube(name,parent,pos,new Vector3(.25f,.8f,.8f),idle).AddComponent<PhaseNode>();node.StableId=id;node.DisplayName=name;node.Mode=PhaseNodeMode.Continuous;node.InitiallyHidden=false;node.ActivationSeconds=.3f;
            node.Visual=node.GetComponent<Renderer>();node.InactiveMaterial=idle;node.DiscoveredMaterial=idle;node.ActiveMaterial=green;node.ResetNode();return node;
        }
        static WeightedPressurePlate Plate(GameObject parent,string name,Vector3 pos,float mass,Vector3? extents=null)
        {
            var half=extents??new Vector3(1,.35f,1);var go=Cube(name,parent,pos-Vector3.up*.035f,new Vector3(half.x*2,.07f,half.z*2),yellow);
            var plate=go.AddComponent<WeightedPressurePlate>();plate.MinimumMass=mass;plate.HalfExtents=half;plate.Face=go.GetComponent<Renderer>();plate.IdleMaterial=yellow;plate.ActiveMaterial=green;SavePrefab(go,"WeightedPlate"+(mass==8?"Tutorial":"Receiver"));return plate;
        }
        static GeometryMechanism Motion(GameObject parent,string name,Vector3 rest,Vector3 end,Vector3 size,Material mat,float seconds)
        {
            var go=Node(name,parent);var mechanism=go.AddComponent<GeometryMechanism>();mechanism.RestPosition=rest;mechanism.ActivePosition=end;mechanism.TravelSeconds=seconds;
            var deck=Cube("Collision geometry",go,rest,size,mat);deck.transform.localPosition=Vector3.zero;mechanism.ResetMechanism();return mechanism;
        }
    }
}
