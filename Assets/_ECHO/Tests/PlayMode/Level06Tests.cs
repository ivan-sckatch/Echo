using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace EchoGame.Tests
{
    public class Level06Tests
    {
        TimeCycleManager c; Level06Controller p; Keyboard keyboard; Mouse mouse;
        InputSettings.BackgroundBehavior previousBackground;
        InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
        static readonly WaitForFixedUpdate Step=new WaitForFixedUpdate();
        [UnitySetUp] public IEnumerator Load()
        {
            Time.timeScale=1;yield return SceneManager.LoadSceneAsync("Level_06");yield return null;
            c=Object.FindAnyObjectByType<TimeCycleManager>();p=c.PhysicsPuzzle;
            Assert.That(c.Game.State,Is.EqualTo(GameState.Research));p.StartCycle();
            previousBackground=InputSystem.settings.backgroundBehavior;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            previousEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();Time.timeScale=4;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);InputSystem.settings.backgroundBehavior=previousBackground;InputSystem.settings.editorInputBehaviorInPlayMode=previousEditorInput;if(c)c.Game.SetState(GameState.Playing);Time.timeScale=1;yield return null;}
        void Keys(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
        IEnumerator Wait(float seconds){for(int i=0;i<Mathf.CeilToInt(seconds/.02f);i++)yield return Step;}
        IEnumerator Until(float t)
        {int cycle=c.CycleNumber;for(int i=0;c.Elapsed<t&&i<5000;i++){Assert.That(c.CycleNumber,Is.EqualTo(cycle),"Unexpected reset at "+c.Player.Feet);yield return Step;}}
        IEnumerator Walk(float x,float z)
        {
            int cycle=c.CycleNumber, checkpoint=p.ActiveCheckpoint;
            Keys(Key.W);yield return null;
            for(int i=0;i<800;i++)
            {
                if(c.Game.State==GameState.LevelCompleted){Keys();yield break;}
                if(c.CycleNumber!=cycle && p.ActiveCheckpoint>checkpoint){cycle=c.CycleNumber;checkpoint=p.ActiveCheckpoint;}
                Assert.That(c.CycleNumber,Is.EqualTo(cycle),"Fell walking to "+x+","+z);
                var delta=new Vector3(x-c.Player.Feet.x,0,z-c.Player.Feet.z);
                if(delta.magnitude<.15f){Keys();yield return null;yield break;}
                c.Player.transform.rotation=Quaternion.LookRotation(delta);Keys(Key.W);yield return Step;
            }
            bool held=Keyboard.current.wKey.isPressed;Keys();Assert.Fail("Blocked at "+c.Player.Feet+" to "+x+","+z+" t="+c.Elapsed+" input="+held+" speed="+c.Player.Speed+" immobilized="+c.Player.Immobilized);
        }
        void Aim(Vector3 point)
        {
            var direction=point-c.Player.View.position;
            c.Player.transform.rotation=Quaternion.LookRotation(new Vector3(direction.x,0,direction.z));
            c.Player.View.rotation=Quaternion.LookRotation(direction);
        }
        IEnumerator Tutorial(bool leave=true)
        {
            yield return Walk(-3,-5);Aim(p.Cube.transform.position);c.Game.Interaction.TryInteract();
            Assert.That(p.Carry.IsHeld,Is.True,"Real F ray must grab cube: player="+c.Player.Feet+" cube="+p.Cube.Body.position+" state="+c.Game.State+" hits="+string.Join(",",System.Array.ConvertAll(Physics.RaycastAll(c.Player.View.position,c.Player.View.forward,3),h=>h.collider.name+":"+h.distance)));
            yield return Walk(-3,-2);Aim(new Vector3(-3,.55f,0));yield return Wait(.5f);
            c.Game.Interaction.TryInteract();Assert.That(p.Carry.IsHeld,Is.False);
            c.Player.View.localRotation=Quaternion.identity;yield return Wait(1);
            Assert.That(p.TutorialPlate.IsActive,Is.True,"Cube failed to weigh plate at "+p.Cube.Body.position);
            if(leave){yield return Walk(0,2);yield return Walk(0,7);Assert.That(p.ActiveCheckpoint,Is.EqualTo(1));}
        }
        IEnumerator Ride()
        {
            yield return Walk(1.5f,30);
            c.Player.transform.rotation=Quaternion.identity;c.Player.View.localRotation=Quaternion.identity;
            c.Game.Interaction.TryInteract();Assert.That(p.Release.Released,Is.True,"Release through real F trace");
            yield return Walk(-3,32);yield return Walk(-3,42.5f);
            for(int i=0;!p.Platform.AtTarget&&i<1000;i++)yield return Step;
            Assert.That(p.Receiver.IsActive,Is.True,"Ball at "+p.Ball.Body.position+" pusher="+p.Pusher.FireCount);
            Assert.That(p.Platform.AtTarget,Is.True);Assert.That(c.Player.Feet.y,Is.GreaterThan(2.8f),"Player not carried by platform: "+c.Player.Feet);
            yield return Walk(-3,51);yield return Walk(-7,51);
        }
        IEnumerator Scan(PhaseNode node,bool enabled=true)
        {
            Aim(node.transform.position);InputSystem.QueueStateEvent(mouse,enabled?new MouseState().WithButton(MouseButton.Right,true):new MouseState());yield return null;
        }
        void Capture(string name)
        {
            if(Application.isBatchMode || SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
            var camera=c.Player.View.GetComponent<Camera>();var rt=new RenderTexture(1600,900,24);
            var previous=camera.targetTexture;var active=RenderTexture.active;
            var canvas=Object.FindAnyObjectByType<EchoGame.UI.UIManager>().GetComponent<Canvas>();
            var mode=canvas.renderMode;var worldCamera=canvas.worldCamera;float plane=canvas.planeDistance;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;
            camera.targetTexture=rt;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;
            var image=new Texture2D(1600,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();
            var dir="C:/Users/user/Desktop/4-ый курс/Диплом/.work-gdd/validation/2026-11-28-Level06-Checkpoints/Captures";
            System.IO.Directory.CreateDirectory(dir);System.IO.File.WriteAllBytes(dir+"/"+name+".png",image.EncodeToPNG());
            camera.targetTexture=previous;RenderTexture.active=active;canvas.renderMode=mode;canvas.worldCamera=worldCamera;canvas.planeDistance=plane;Object.Destroy(image);Object.Destroy(rt);
        }
        [UnityTest] public IEnumerator CompleteWithTwoActualRecordingsAndPhysicalWalking()
        {
            Capture("Start");
            yield return Tutorial();yield return Walk(-3,8);yield return Scan(p.BridgeNode);
            yield return Until(30);Assert.That(p.Bridge.AtTarget,Is.True);c.SaveAndRestart();yield return Scan(p.BridgeNode,false);
            Assert.That(c.Echoes.Echoes.Count,Is.EqualTo(1));
            yield return Until(8);yield return Walk(0,22);yield return Walk(0,31);
            Assert.That(p.ActiveCheckpoint,Is.EqualTo(2));Assert.That(c.Echoes.Echoes.Count,Is.Zero);
            Assert.That(p.Bridge.Locked && p.Bridge.AtTarget,Is.True);Assert.That(c.Spawn.position.z,Is.EqualTo(31));
            Capture("ChainCheckpoint");
            c.Restart(false);yield return Wait(.1f);Assert.That(p.ActiveCheckpoint,Is.EqualTo(2));
            var fall=new GameObject("Failure probe").transform;fall.position=new Vector3(0,-4,31);c.Player.Teleport(fall);Object.Destroy(fall.gameObject);
            yield return Wait(.2f);Assert.That(c.Player.Feet.z,Is.EqualTo(31).Within(.2f));Assert.That(p.ActiveCheckpoint,Is.EqualTo(2));
            c.Restart(true,resetCheckpoint:false);yield return Wait(.1f);Assert.That(p.ActiveCheckpoint,Is.EqualTo(2));Assert.That(p.TutorialDoor.State,Is.EqualTo(DoorState.Open));
            yield return Ride();yield return Scan(p.Terminal);
            Capture("TerminalRecording");
            yield return Until(35);c.SaveAndRestart();yield return Scan(p.Terminal,false);
            Assert.That(c.Echoes.Echoes.Count,Is.EqualTo(1));Assert.That(c.Echoes.Echoes[0].Recording.Actions.Count,Is.EqualTo(1));
            yield return Walk(-3,32);yield return Walk(-3,42.5f);
            for(int i=0;!p.Platform.AtTarget&&i<1000;i++)yield return Step;
            Assert.That(c.Player.Feet.y,Is.GreaterThan(2.8f));yield return Walk(-3,51);yield return Until(20);
            Assert.That(p.IsRouteValid(c.Echoes.Echoes[0]),Is.True,"Final route incorrectly rejected");
            Assert.That(p.Terminal.IsSignaling,Is.True,"Echo2 must hold exit terminal");
            Capture("FinalPowered");
            yield return Walk(1,56);yield return Walk(1,61);
            Assert.That(c.Game.State,Is.EqualTo(GameState.Playing));
            yield return Until(c.Echoes.Echoes[0].Recording.Duration+.25f);
            Assert.That(p.Terminal.IsSignaling,Is.False);
            Assert.That(p.FinalDoor.State,Is.EqualTo(DoorState.Closed));
            yield return Walk(1,62);Assert.That(c.Game.State,Is.EqualTo(GameState.LevelCompleted));
            Assert.That(c.UsedEchoCount,Is.EqualTo(2));
            c.Game.Replay();yield return Wait(.1f);Assert.That(p.ActiveCheckpoint,Is.Zero);Assert.That(c.Player.Feet.z,Is.LessThan(-5));
        }
        [UnityTest] public IEnumerator TutorialCheckpointAcceptsArrivalAfterPlateRelease()
        {
            yield return Tutorial(false);
            yield return Walk(0, 3.8f);
            Assert.That(p.ActiveCheckpoint, Is.Zero);
            Assert.That(p.TutorialDoor.State, Is.EqualTo(DoorState.Open));

            p.Cube.ResetCycle();
            yield return Wait(.06f);
            Assert.That(p.TutorialPlate.IsActive, Is.False);
            yield return Walk(0, 6);

            Assert.That(p.ActiveCheckpoint, Is.EqualTo(1));
            Assert.That(p.TutorialDoor.State, Is.EqualTo(DoorState.Open));
            c.Restart(false);
            Assert.That(p.ActiveCheckpoint, Is.EqualTo(1));
            Assert.That(p.TutorialDoor.State, Is.EqualTo(DoorState.Open));
        }
        [UnityTest] public IEnumerator EchoReplaysRecoveryAfterMissingTheLift()
        {
            c.Player.Teleport(p.Checkpoints.Checkpoints[0]);yield return Step;
            c.Player.Teleport(p.Checkpoints.Checkpoints[1]);yield return Step;
            Assert.That(p.ActiveCheckpoint,Is.EqualTo(2));
            yield return Walk(1.5f,30);
            Aim(p.Release.transform.position);c.Game.Interaction.TryInteract();
            yield return Wait(12);
            Assert.That(p.Platform.AtTarget,Is.True);
            yield return Walk(-.5f,30.5f);
            var recovery=Object.FindAnyObjectByType<PhysicsChainRecovery>();
            Aim(recovery.transform.position);c.Game.Interaction.TryInteract();
            Assert.That(p.Release.Released,Is.False);
            yield return Ride();yield return Scan(p.Terminal);
            float terminalTime=c.Elapsed+1;
            yield return Until(terminalTime+2);c.SaveAndRestart();yield return Scan(p.Terminal,false);

            var echo=c.Echoes.Echoes[0];
            Assert.That(echo.Recording.Actions.Count,Is.EqualTo(3));
            yield return Until(terminalTime);
            Assert.That(p.Receiver.IsActive,Is.True);
            Assert.That(p.Platform.AtTarget,Is.True);
            Assert.That(p.Terminal.HasEchoSignal,Is.True);
        }
        [UnityTest] public IEnumerator TutorialCheckpointAcceptsHeldCubeOnLastTick()
        {
            // Isolate the last gameplay tick after the player has cleared the door.
            var checkpoint = p.Checkpoints.Checkpoints[0];
            c.Player.Teleport(checkpoint);
            var cubePosition = checkpoint.position + new Vector3(1.5f, .8f, 0);
            p.Cube.Body.position = cubePosition;
            p.Cube.transform.position = cubePosition;
            Assert.That(p.Carry.Grab(null), Is.True);
            int cycle = c.CycleNumber;
            c.Duration = c.Elapsed;
            yield return Step;

            Assert.That(p.ActiveCheckpoint, Is.EqualTo(1));
            Assert.That(c.CycleNumber, Is.EqualTo(cycle + 1));
            Assert.That(c.Spawn, Is.EqualTo(p.Checkpoints.SectionSpawns[1]));
            Assert.That(p.Carry.IsHeld, Is.False);
            Assert.That(p.Cube.Body.useGravity, Is.True);
            Assert.That(Vector3.Distance(p.Cube.Body.position, cubePosition), Is.LessThan(.05f));
            Assert.That(p.TutorialDoor.State, Is.EqualTo(DoorState.Open));
        }
        [UnityTest] public IEnumerator LastMomentArrivalCommitsCheckpointWhileBridgeRetracts()
        {
            yield return Tutorial();yield return Walk(-3,8);yield return Scan(p.BridgeNode);
            yield return Until(30);c.SaveAndRestart();yield return Scan(p.BridgeNode,false);
            float end=c.Echoes.Echoes[0].Recording.Duration;
            yield return Until(8);yield return Walk(0,22);yield return Walk(0,28.8f);
            Assert.That(p.ActiveCheckpoint,Is.EqualTo(1));
            yield return Until(end+.1f);
            Assert.That(p.Bridge.IsMoving,Is.True);Assert.That(p.Bridge.AtTarget,Is.False);
            yield return Walk(0,31);
            Assert.That(p.ActiveCheckpoint,Is.EqualTo(2),"Arrival must count even after the signal ends");
            Assert.That(p.Bridge.Locked,Is.True);Assert.That(p.Bridge.IsMoving,Is.False);
            float progress=p.Bridge.Progress;var pose=p.Bridge.transform.localPosition;
            Assert.That(progress,Is.InRange(.01f,.99f),"Preserve the reached partial position");
            c.Restart(false);yield return Wait(.1f);
            Assert.That(p.Bridge.Progress,Is.EqualTo(progress));Assert.That(p.Bridge.transform.localPosition,Is.EqualTo(pose));
            var fall=new GameObject("Late arrival fall").transform;fall.position=new Vector3(0,-4,31);c.Player.Teleport(fall);Object.Destroy(fall.gameObject);
            yield return Wait(.2f);Assert.That(p.ActiveCheckpoint,Is.EqualTo(2));Assert.That(c.Player.Feet.z,Is.EqualTo(31).Within(.2f));
            c.Restart(true,resetCheckpoint:false);yield return Wait(.1f);
            Assert.That(p.ActiveCheckpoint,Is.EqualTo(2));Assert.That(p.Bridge.Progress,Is.EqualTo(progress));
            Assert.That(p.Bridge.transform.localPosition,Is.EqualTo(pose));
        }
        [UnityTest] public IEnumerator EchoReplaysGrabCarryAndDropOntoMassPlate()
        {
            yield return Tutorial(false);
            c.SaveAndRestart();yield return Wait(.1f);
            var echo=c.Echoes.Echoes[0];var actions=echo.Recording.Actions;
            Assert.That(actions.Count,Is.EqualTo(2));Assert.That(actions[0].Kind,Is.EqualTo(InteractionKind.Grab));Assert.That(actions[1].Kind,Is.EqualTo(InteractionKind.Drop));
            yield return Until(actions[0].Time+.25f);
            Assert.That(p.Carry.HolderId,Is.EqualTo(echo.Id));Assert.That(p.Cube.Body.useGravity,Is.False);
            Aim(p.Cube.Body.position);Capture("EchoCarryNoPrompt");
            Assert.That(p.Carry.Release(null),Is.False,"Live player must not drop another participant's cube");
            p.Carry.Interact();Assert.That(p.Carry.HolderId,Is.EqualTo(echo.Id));
            yield return Until(actions[1].Time+.8f);
            Assert.That(p.Carry.IsHeld,Is.False);Assert.That(p.Cube.Body.useGravity,Is.True);Assert.That(p.TutorialPlate.IsActive,Is.True,"Echo cube at "+p.Cube.Body.position);
            Assert.That(p.TutorialDoor.State,Is.EqualTo(DoorState.Open));
            c.Restart(false);yield return Wait(.05f);Assert.That(p.Carry.IsHeld,Is.False);Assert.That(p.Cube.Body.position.z,Is.LessThan(-2.8f));
        }
        [UnityTest] public IEnumerator EndOfEchoRecordingReleasesHeldCubeAndHudHasNoInstructions()
        {
            var bridge=c.UI.GetComponent<EchoGame.UI.UIEventBridge>();
            Assert.That(bridge.ShowGameplayText,Is.False);
            var hud=Object.FindAnyObjectByType<EchoGame.UI.HUDController>();Assert.That(hud.ShowGameplayText,Is.False);
            hud.Notice("internal test notice",false);Assert.That(hud.NoticeText.text,Is.Null.Or.Empty);
            int notices=0;bool prompt=false;bridge.Notice+=(text,error)=>notices++;bridge.Interaction+=(active,text)=>prompt|=active;
            c.Notify("test notice");Assert.That(notices,Is.Zero);Assert.That(bridge.CurrentNotice,Is.Null.Or.Empty);
            yield return Walk(-3,-5);Aim(p.Cube.transform.position);yield return null;
            Aim(p.Cube.transform.position);c.Game.Interaction.TryInteract();Assert.That(p.Carry.IsHeldByPlayer,Is.True);
            yield return Wait(1);c.SaveAndRestart();yield return Wait(.1f);
            var echo=c.Echoes.Echoes[0];float grab=echo.Recording.Actions[0].Time;
            yield return Until(grab+.2f);Assert.That(p.Carry.HolderId,Is.EqualTo(echo.Id));
            yield return Until(echo.Recording.Duration+.2f);Assert.That(p.Carry.IsHeld,Is.False);Assert.That(p.Cube.Body.useGravity,Is.True);
            Assert.That(notices,Is.Zero);Assert.That(prompt,Is.False);
        }
        [UnityTest] public IEnumerator PhysicalChainSurvivesTwentyCycleResets()
        {
            for(int run=0;run<20;run++)
            {
                c.Restart(false);yield return Wait(.1f);
                Assert.That(p.Ball.Body.linearVelocity.magnitude,Is.LessThan(.5f));
                Assert.That(p.Release.Released,Is.False);Assert.That(p.Pusher.FireCount,Is.Zero);
                Assert.That(p.Platform.Progress,Is.Zero);Assert.That(p.Receiver.IsActive,Is.False);
                p.Release.Release();p.Release.Release();
                yield return Wait(12);
                Assert.That(p.Receiver.IsActive,Is.True,"Run "+run+" ball="+p.Ball.Body.position+" speed="+p.Ball.Body.linearVelocity+" push="+p.Pusher.FireCount);
                Assert.That(p.Pusher.FireCount,Is.EqualTo(1));Assert.That(p.Platform.AtTarget,Is.True);
            }
        }
        [UnityTest] public IEnumerator ResearchFreezesPuzzleAllowsInspectionAndReturnsToCheckpoint()
        {
            p.EnterResearch();Assert.That(c.IsRecording,Is.False);Assert.That(c.Elapsed,Is.Zero);
            var ball=p.Ball.Body.position;yield return Wait(.4f);
            yield return Walk(0,6);yield return Scan(p.BridgeNode);yield return Wait(.5f);
            Assert.That(c.Player.Scanner.InspectionTitle,Does.Contain("МОСТА"));Capture("ResearchAnalysis");
            yield return Scan(p.BridgeNode,false);
            Assert.That(p.BridgeNode.HasActivated,Is.False);Assert.That(c.UI.GetComponent<EchoGame.UI.UIEventBridge>().Current.IsResearch,Is.True);
            Assert.That(p.Ball.Body.position,Is.EqualTo(ball));Assert.That(p.ActiveCheckpoint,Is.Zero);
            Assert.That(p.ResearchRamp.activeSelf,Is.True);Assert.That(p.Carry.CanInteract,Is.False);
            p.Release.Release();Assert.That(p.Release.Released,Is.False);
            Assert.That(ResearchInspection.Describe(p.BridgeNode.GetComponent<Collider>(),c,out var title,out var action),Is.True);
            Assert.That(title,Does.Contain("МОСТА"));Assert.That(action,Is.Not.Empty);
            yield return Walk(0,7);yield return Walk(0,31);yield return Walk(-3,39);yield return Walk(-3,51);
            Assert.That(c.Player.Feet.y,Is.GreaterThan(2.8f));Assert.That(p.ActiveCheckpoint,Is.Zero);Assert.That(c.Elapsed,Is.Zero);
            Keys(Key.R);yield return null;yield return null;Keys();yield return null;
            Assert.That(c.Game.State,Is.EqualTo(GameState.Playing));Assert.That(c.IsRecording,Is.True);
            Assert.That(p.ResearchRamp.activeSelf,Is.False);Assert.That(p.Ball.Body.isKinematic,Is.False);Assert.That(p.Bridge.AtTarget,Is.False);
            yield return Tutorial();Assert.That(p.ActiveCheckpoint,Is.EqualTo(1));
            Keys(Key.Backspace);yield return null;yield return null;Keys();yield return null;
            Assert.That(c.Game.State,Is.EqualTo(GameState.Research));Assert.That(p.ActiveCheckpoint,Is.EqualTo(1));
            c.Game.TogglePause();c.Game.Resume();Assert.That(c.Game.State,Is.EqualTo(GameState.Research));
            var fall=new GameObject("Research fall").transform;fall.position=Vector3.down*5;c.Player.Teleport(fall);Object.Destroy(fall.gameObject);yield return Wait(.1f);
            Assert.That(c.Game.State,Is.EqualTo(GameState.Research));Assert.That(p.ActiveCheckpoint,Is.EqualTo(1));
            p.StartCycle();Assert.That(p.ActiveCheckpoint,Is.EqualTo(1));Assert.That(c.Player.Feet.z,Is.EqualTo(6).Within(.1f));
        }
        [UnityTest] public IEnumerator ScannerReachesBridgeFromAcrossRoomButNotTerminalFromSluice()
        {
            Assert.That(c.Player.Scanner.Range,Is.EqualTo(12));
            yield return Tutorial();yield return Walk(2,6);
            Assert.That(Vector3.Distance(c.Player.View.position,p.BridgeNode.transform.position),Is.GreaterThan(6.2f));
            yield return Scan(p.BridgeNode);yield return Wait(3.2f);
            Assert.That(c.Scanning.PlayerTarget,Is.EqualTo(p.BridgeNode));Assert.That(p.Bridge.AtTarget,Is.True);
            c.SaveAndRestart();yield return Scan(p.BridgeNode,false);yield return Until(c.Echoes.Echoes[0].Recording.Duration-.08f);
            Assert.That(p.BridgeNode.HasEchoSignal,Is.True);Assert.That(p.Bridge.AtTarget,Is.True);
            var terminalPosition=p.Terminal.transform.position;
            var approach=p.FinalDoor.transform.position+new Vector3(-1.2f,1.65f,-.86f);
            var aim=new ScanFrame(true,approach,terminalPosition-approach,p.Terminal.StableId);
            Assert.That(Vector3.Distance(approach,terminalPosition),Is.LessThan(c.Player.Scanner.Range));
            Assert.That(ScanDetector.Raycast(aim,c.Player.Scanner.Range,c.Scanning.DetectionMask,
                QueryTriggerInteraction.Collide,null,out var hit),Is.True);
            Assert.That(hit.collider.name,Is.EqualTo("Terminal alcove baffle"));
            var exit=c.Exit.transform.position;var half=c.Exit.HalfExtents;
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
            {
                var origin=new Vector3(exit.x+x*half.x,p.Terminal.transform.position.y,exit.z+z*half.z);
                Assert.That(Vector3.Distance(origin,p.Terminal.GetComponent<Collider>().ClosestPoint(origin)),Is.GreaterThan(c.Player.Scanner.Range));
                var scan=new ScanFrame(true,origin,p.Terminal.transform.position-origin,p.Terminal.StableId);
                var target=ScanDetector.Trace(scan,c.Player.Scanner.Range,c.Scanning.DetectionMask,c.Scanning.Registry,false,out _);
                Assert.That(target,Is.Not.EqualTo(p.Terminal),"Live player must still need a copy at the remote terminal");
            }
        }
        [UnityTest] public IEnumerator MassDeduplicationRecoveryAndExitConditions()
        {
            Assert.That(c.Echoes.MaximumEchoes,Is.EqualTo(2));Assert.That(p.FinalDoor.Command,Is.False);
            var extra=p.Cube.gameObject.AddComponent<BoxCollider>();extra.size=Vector3.one*.8f;
            p.Cube.Body.position=p.TutorialPlate.transform.position+Vector3.up*.55f;yield return Wait(1);
            Assert.That(p.TutorialPlate.TotalMass,Is.EqualTo(10).Within(.01f));Assert.That(p.TutorialPlate.IsActive,Is.True);
            p.Cube.Body.mass=3;yield return Wait(.2f);Assert.That(p.TutorialPlate.IsActive,Is.False);p.Cube.Body.mass=10;
            p.Release.Release();yield return Wait(12);Assert.That(p.FinalDoor.Command,Is.False,"Missing terminal must keep exit shut");
            p.RecoverChain();yield return Wait(.2f);Assert.That(p.Release.Released,Is.False);Assert.That(p.Platform.Progress,Is.Zero);
            p.Ball.Body.position=Vector3.down*10;yield return Wait(.2f);Assert.That(p.Ball.Body.position.y,Is.GreaterThan(2));
            c.Restart(true);yield return Wait(.1f);Assert.That(c.Echoes.Echoes.Count,Is.Zero);Assert.That(p.FinalDoor.Command,Is.False);
        }
        [UnityTest] public IEnumerator InaccessibleRecordedRouteCannotSignalRemoteTerminal()
        {
            var position=new Vector3(-7,3,51);
            var frame=new EchoFrame(0,position,270,0);
            frame.Scan=new ScanFrame(true,position+Vector3.up*1.65f,Vector3.left,p.Terminal.StableId);
            var end=frame;end.Time=20;
            c.Echoes.Add(new EchoRecording(new System.Collections.Generic.List<EchoFrame>{frame,end}));
            var echo=c.Echoes.Echoes[0];
            Assert.That(echo.GetComponentsInChildren<Collider>().Length,Is.Zero,"Echo must not deflect cargo");
            yield return Wait(1);
            Assert.That(p.CanEchoSignal(echo,p.Terminal),Is.False);Assert.That(p.Terminal.IsSignaling,Is.False);
            Assert.That(p.IsRouteValid(echo),Is.False);
            p.Release.Release();yield return Wait(.3f);c.Game.SetState(GameState.Paused);
            var before=p.Ball.Body.position;float time=c.Elapsed;
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(p.Ball.Body.position,Is.EqualTo(before));Assert.That(c.Elapsed,Is.EqualTo(time));
            c.Game.Resume();c.Restart(false);yield return Wait(.1f);
            Assert.That(p.Release.Released,Is.False);Assert.That(p.Platform.Progress,Is.Zero);
        }
    }
}
