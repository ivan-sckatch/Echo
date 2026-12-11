using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EchoGame.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace EchoGame.Tests
{
    public class Level03Tests
    {
        TimeCycleManager c; Level03Controller p; Mouse mouse; Keyboard keyboard;
        static readonly WaitForFixedUpdate Step = new WaitForFixedUpdate();
        [UnitySetUp] public IEnumerator Load()
        {
            Time.timeScale = 1; yield return SceneManager.LoadSceneAsync("Level_03"); yield return null;
            c = Object.FindAnyObjectByType<TimeCycleManager>(); p = c.TimedPuzzle;
            mouse = InputSystem.AddDevice<Mouse>(); keyboard = InputSystem.AddDevice<Keyboard>(); Time.timeScale = 8;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        { InputSystem.RemoveDevice(mouse); InputSystem.RemoveDevice(keyboard); c.Game.SetState(GameState.Playing); Time.timeScale = 1; yield return null; }
        IEnumerator Wait(float seconds) { for(int i=0;i<Mathf.CeilToInt(seconds/Time.fixedDeltaTime);i++) yield return Step; }
        IEnumerator Until(float time) { for(int i=0;c.Elapsed<time && i<1800;i++) yield return Step; Assert.That(c.Elapsed, Is.GreaterThanOrEqualTo(time)); }
        IEnumerator Walk(float x, float z, int steps=700)
        {
            var cc=c.Player.GetComponent<CharacterController>();
            for(int i=0;i<steps;i++)
            {
                if(c.Game.State==GameState.LevelCompleted) yield break;
                var delta=new Vector3(x,c.Player.Feet.y,z)-c.Player.Feet;
                if(delta.magnitude<.12f) yield break;
                cc.Move(Vector3.ClampMagnitude(delta,c.Player.Speed*Time.fixedDeltaTime)); yield return Step;
            }
            Assert.Fail("Blocked route at "+c.Player.Feet);
        }
        IEnumerator ToBridgePlate()
        {
            yield return Walk(-10.5f, 2);
            yield return Walk(-10.5f, 10);
            yield return Walk(-2, 10);
            yield return Walk(-2, 11);
        }

        IEnumerator Aim(Vector3 target)
        {
            Vector3 d=target-c.Player.View.position;
            float yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg, pitch=-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg;
            c.Player.transform.rotation=Quaternion.Euler(0,yaw,0);
            InputSystem.QueueStateEvent(mouse,new MouseState{delta=new Vector2(0,-(pitch-c.Player.Pitch)/c.Player.MouseSensitivity)});
            yield return null; yield return null;
        }
        void Press(int i) => c.Game.Interaction.TryInteract();
        [UnityTest] public IEnumerator FallReturnsToSameModeAndPreservesFragments()
        {
            var saved=new EchoRecording(new List<EchoFrame>{new EchoFrame(.7f,Vector3.zero,0,0),new EchoFrame(2,Vector3.right,0,0)});c.Echoes.Add(saved);
            int cycle=c.CycleNumber;var marker=new GameObject("Fall test");marker.transform.position=new Vector3(0,c.FallResetHeight-1,2);c.Player.Teleport(marker.transform);
            yield return Step;yield return Step;Assert.That(c.Game.State,Is.EqualTo(GameState.Research));Assert.That(c.Elapsed,Is.Zero);Assert.That(c.CycleNumber,Is.EqualTo(cycle));Assert.That(c.Player.Feet.y,Is.GreaterThan(c.FallResetHeight));
            p.StartCycle();cycle=c.CycleNumber;c.Player.Teleport(marker.transform);yield return Step;yield return Step;
            Assert.That(c.Game.State,Is.EqualTo(GameState.Playing));Assert.That(c.CycleNumber,Is.EqualTo(cycle+1));Assert.That(c.Echoes.Echoes[0].Recording,Is.SameAs(saved));Object.Destroy(marker);
        }
        IEnumerator RecordBridge(float end = 10)
        {
            yield return ToBridgePlate();
            yield return Until(6.5f);
            c.ToggleRecording();
            yield return Until(end);
            c.SaveAndRestart();
            Time.timeScale = 8;
            Assert.That(c.Echoes.Echoes.Count, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator QScansTheLevelInResearchAndDuringRecording()
        {
            Time.timeScale = 1;
            var pulse = c.Game.DiscoveryPulse;
            Assert.That(pulse, Is.Not.Null);
            var scene = c.gameObject.scene;
            var rooms = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ScanRoom>()).ToArray();
            var cables = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ScanCable>()).ToArray();
            Assert.That(rooms.Length, Is.EqualTo(9));
            Assert.That(cables.Count(cable => cable.SignalSource == p.BridgePlate), Is.EqualTo(1));
            Assert.That(cables.Count(cable => cable.SignalSource == p.Buttons[0]), Is.EqualTo(2));
            var plate = p.BridgePlate;
            Vector3[] outline = plate.GetComponent<Scannable>().Outline;
            var plateFrame = plate.transform.Find("Graphite frame").GetComponent<Renderer>().bounds;
            var corners = outline.Select(plate.transform.TransformPoint).ToArray();
            Assert.That(corners.Length, Is.EqualTo(4));
            Assert.That(corners.Min(point => point.x), Is.EqualTo(plateFrame.min.x).Within(.02f));
            Assert.That(corners.Max(point => point.x), Is.EqualTo(plateFrame.max.x).Within(.02f));
            Assert.That(corners.Min(point => point.z), Is.EqualTo(plateFrame.min.z).Within(.02f));
            Assert.That(corners.Max(point => point.z), Is.EqualTo(plateFrame.max.z).Within(.02f));
            var effects = scene.GetRootGameObjects().Single(root => root.name == "Discovery pulse effects");
            var landing = Grid("Bridge landing");
            var cross = Grid("Cross passage");
            var exitRoom = Grid("Exit");

            yield return TapQ();
            Assert.That(c.Player.View.Find("Discovery darkening").GetComponent<Renderer>().enabled, Is.True);
            yield return new WaitForSeconds(.65f);
            Assert.That(Grid("Bridge approach").enabled, Is.True);
            yield return new WaitForSeconds(1.15f);
            Assert.That(landing.enabled && cross.enabled && Grid("Button gallery").enabled, Is.True);
            Assert.That(exitRoom.enabled, Is.False);
            Assert.That(p.BridgeDeck.enabled, Is.True);
            Assert.That(p.BridgeGate.State, Is.EqualTo(DoorState.Open));
            Assert.That(p.Chambers[0].Entrance.State, Is.EqualTo(DoorState.Open));
            Assert.That(p.Doors[0].Door.State, Is.EqualTo(DoorState.Closed));

            Time.timeScale = 8;
            yield return Walk(2, 9.5f);
            yield return Walk(2, 16.5f);
            yield return Walk(-10.5f, 16.5f);
            yield return Walk(-10.5f, 22);
            yield return Walk(-2, 22);
            Assert.That(c.Player.Feet.x, Is.EqualTo(-2).Within(.12f));
            Assert.That(c.Elapsed, Is.Zero);
            Assert.That(p.BridgeLatched || p.BridgePlate.IsActive || c.IsRecording, Is.False);

            Time.timeScale = 1;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Assert.That(c.Game.State, Is.EqualTo(GameState.Playing));
            Assert.That(c.IsRecording, Is.True);
            Assert.That(c.RecordingStart, Is.Zero);
            Assert.That(Vector3.Distance(c.Player.Feet, c.Spawn.position), Is.LessThan(.05f));
            Assert.That(p.BridgeDeck.enabled || p.BridgeLatched, Is.False);
            Assert.That(p.BridgeGate.State, Is.EqualTo(DoorState.Closed));
            Assert.That(p.Chambers[0].Entrance.State, Is.EqualTo(DoorState.Open));
            Assert.That(p.Doors[0].Door.State, Is.EqualTo(DoorState.Closed));

            var feet = p.BridgePlate.transform.position;
            c.Echoes.Add(new EchoRecording(new List<EchoFrame>
            {
                new EchoFrame(0, feet, 0, 0),
                new EchoFrame(12, feet, 0, 0)
            }));
            for (int step = 0; step < 100 && p.BridgeGate.State != DoorState.Open; step++) yield return Step;
            Assert.That(p.BridgeGate.State, Is.EqualTo(DoorState.Open));
            int cycle = c.CycleNumber;
            float start = c.RecordingStart;
            yield return TapQ();
            yield return new WaitForSeconds(1.8f);
            Assert.That(landing.enabled && cross.enabled && Grid("Button gallery").enabled, Is.True);
            Assert.That(exitRoom.enabled, Is.False);
            Assert.That(p.BridgeDeck.GetComponentInChildren<LineRenderer>().enabled, Is.True);
            var tint = new MaterialPropertyBlock();
            Assert.That(effects.GetComponentsInChildren<LineRenderer>().Any(segment =>
            {
                segment.GetPropertyBlock(tint);
                var color = tint.GetColor("_Tint");
                return segment.enabled && color.g > color.b && color.a > 0;
            }), Is.True);
            Assert.That(c.IsRecording, Is.True);
            Assert.That(c.RecordingStart, Is.EqualTo(start));
            Assert.That(c.CycleNumber, Is.EqualTo(cycle));
            Assert.That(p.Buttons[0].PressCount, Is.Zero);

            p.Buttons[0].Press(c.Elapsed);
            for (int step = 0; step < 100 &&
                (p.Doors[0].Door.State != DoorState.Open || p.Chambers[0].Entrance.State != DoorState.Closed); step++)
                yield return Step;
            Assert.That(p.Doors[0].Door.State, Is.EqualTo(DoorState.Open));
            Assert.That(p.Chambers[0].Entrance.State, Is.EqualTo(DoorState.Closed));
            Assert.That(cables.Where(cable => cable.SignalSource == p.Buttons[0]).All(cable => cable.IsSignaling), Is.True);
            yield return TapQ();
            yield return new WaitForSeconds(2.15f);
            Assert.That(exitRoom.enabled, Is.True);
            Assert.That(Grid("Button chamber").enabled, Is.False);

            MeshRenderer Grid(string name)
            {
                var bounds = rooms.Single(room => room.name == name).Bounds;
                return effects.GetComponentsInChildren<MeshFilter>().Single(filter =>
                    filter.name.StartsWith("Discovery ") &&
                    Mathf.Abs(filter.sharedMesh.bounds.center.x - bounds.center.x) < .02f &&
                    Mathf.Abs(filter.sharedMesh.bounds.center.z - bounds.center.z) < .02f)
                    .GetComponent<MeshRenderer>();
            }

            IEnumerator TapQ()
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator TwoRealFragmentsOnOneEchoCompleteTheLevel()
        {
            Assert.That(c.Game.State, Is.EqualTo(GameState.Research));
            p.StartCycle();
            Time.timeScale = 8;
            yield return RecordBridge();
            yield return Walk(2, 9.5f);
            yield return Until(7);
            Assert.That(p.BridgeDeck.enabled, Is.True);
            Assert.That(p.FragmentSignals[0].text, Does.Contain("ВОСПРОИЗВОДИТСЯ"));
            yield return Walk(2, 16.5f);
            Assert.That(p.BridgeLatched, Is.True);
            yield return Until(10.2f);
            Assert.That(p.BridgeDeck.enabled, Is.True);
            Assert.That(p.FragmentSignals[0].text, Does.Contain("ЗАВЕРШЁН"));
            yield return Walk(-10.5f, 16.5f);
            yield return Walk(-10.5f, 22);
            yield return Walk(-2, 22);
            if (p.FragmentSignals.Length > 1 && p.FragmentSignals[1])
                Assert.That(p.FragmentSignals[1].text, Does.Contain("ЗАВЕРШЁН"));
            var button = p.Buttons[0];
            Assert.That(button.Face.name, Is.EqualTo("A_Cassette_Face"));
            Assert.That(button.Face.sharedMaterial, Is.SameAs(button.ReadyMaterial));
            Assert.That(button.GetComponent<Scannable>().Outline.Length, Is.EqualTo(32));
            yield return Aim(button.transform.position);
            c.ToggleRecording();
            yield return Wait(.18f);
            Press(0);
            Assert.That(p.Chambers[0].Isolated, Is.True);
            Assert.That(button.Face.sharedMaterial, Is.SameAs(button.PressedMaterial));
            yield return Wait(.2f);
            c.SaveAndRestart();
            Time.timeScale = 8;
            Assert.That(button.Face.sharedMaterial, Is.SameAs(button.ReadyMaterial));

            var echo = c.Echoes.Echoes[0];
            Assert.That(echo.Id, Is.EqualTo(1));
            Assert.That(echo.Recording.Fragments.Count, Is.EqualTo(2));
            Assert.That(echo.Recording.Actions.Count, Is.EqualTo(1));
            yield return Walk(2, 9.5f);
            yield return Until(7);
            yield return Walk(2, 16.5f);
            yield return Walk(2, 22.8f);
            yield return Until(echo.Recording.EndTime + .5f);
            Assert.That(p.Doors[0].Door.Command, Is.True);
            Assert.That(button.Face.sharedMaterial, Is.SameAs(button.PressedMaterial));
            yield return Walk(2, 27);
            Assert.That(c.Game.State, Is.EqualTo(GameState.LevelCompleted));
            Assert.That(c.UsedEchoCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator LateLandingKeepsTheBridgeDeployedAndResetRetractsIt()
        {
            p.StartCycle();
            Time.timeScale = 8;
            yield return RecordBridge();
            yield return Walk(2, 9.5f);
            yield return Until(7);
            yield return Walk(2, 14.9f);
            var echo = c.Echoes.Echoes[0];
            yield return Until(echo.Recording.EndTime - .15f);
            yield return Walk(2, 15.3f);
            yield return Until(echo.Recording.EndTime + .08f);
            Assert.That(echo.IsActive, Is.False);
            Assert.That(p.BridgeLatched, Is.True);
            Assert.That(p.BridgeDeck.enabled, Is.True);
            c.Restart(false);
            Assert.That(p.BridgeLatched, Is.False);
            Assert.That(p.BridgeDeck.enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator OverlappingPlateRecordingKeepsTheFirstFragment()
        {
            p.StartCycle();
            Time.timeScale = 8;
            yield return RecordBridge();
            var saved = c.Echoes.Echoes[0].Recording;
            yield return ToBridgePlate();
            yield return Until(8);
            c.ToggleRecording();
            yield return Wait(.25f);
            c.SaveAndRestart();
            Assert.That(p.CurrentRejection, Is.Not.Null);
            Assert.That(c.Echoes.Echoes[0].Recording, Is.SameAs(saved));
            p.EnterResearch();
            Assert.That(c.Echoes.Echoes[0].Recording, Is.SameAs(saved));
            p.DeleteLast();
            Assert.That(c.Echoes.Echoes.Count, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ResearchPlateWindowAndPausedCycleRetainTheRecording()
        {
            yield return ToBridgePlate();
            Assert.That(p.BridgeDeck.enabled, Is.True);
            Assert.That(p.BridgePlate.IsActive, Is.False);
            Assert.That(c.Elapsed, Is.Zero);
            Vector3 origin = c.Player.View.position;
            Assert.That(Physics.Raycast(origin, Vector3.right, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore), Is.True);
            Assert.That(hit.collider.name, Is.EqualTo("Observation glass A"));
            p.StartCycle();
            Time.timeScale = 8;
            yield return RecordBridge();
            var recording = c.Echoes.Echoes[0].Recording;
            c.Game.SetState(GameState.Paused);
            float time = c.Elapsed;
            yield return null;
            Assert.That(c.Elapsed, Is.EqualTo(time));
            c.Game.Resume();
            p.EnterResearch();
            Assert.That(c.Echoes.Echoes[0].Recording, Is.SameAs(recording));
        }
    }
}
