#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EchoGame.Tests
{
    public class PhysicsDemoTests
    {
        const string Path = "Assets/_ECHO/Scenes/Demos/PhysicsCollidersDemo.unity";
        const string Reports = "C:/Users/user/Desktop/4-ый курс/Диплом/.work-gdd/validation/2026-11-28-PhysicsWorkshop";

        [UnityTest]
        public IEnumerator PlayableWorkshopHasSolidRoomInteractiveCargoAndReset()
        {
            Time.timeScale = 1;
            Assert.That(EditorBuildSettings.scenes.Any(s => s.path == Path), Is.False);
            Assert.That(Application.CanStreamedLevelBeLoaded("PhysicsCollidersDemo"), Is.False);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Path, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var demo = Object.FindAnyObjectByType<PhysicsDemo>(); demo.ControlsEnabled = false;
            Assert.That(demo.Player.GetComponent<CharacterController>(), Is.Not.Null);
            Assert.That(Camera.main.orthographic, Is.False);
            Assert.That(demo.Bodies.Length, Is.GreaterThanOrEqualTo(14));
            Assert.That(demo.GetComponentsInChildren<MeshCollider>().Count(), Is.GreaterThanOrEqualTo(3));
            Assert.That(demo.GetComponentsInChildren<HingeJoint>().Count(), Is.EqualTo(1));
            Assert.That(demo.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("ECHO_Floor_")), Is.EqualTo(48));
            var lines = demo.GetComponentsInChildren<LineRenderer>();
            Assert.That(lines.Length, Is.GreaterThan(100)); Assert.That(lines.All(l => !l.enabled), Is.True);
            yield return new WaitForSeconds(2);
            Assert.That(demo.Bodies.All(b => b.position.y > .1f), Is.True, "Cargo must remain above the floor.");
            Capture("01-entry");
            var view = demo.Player.View;
            view.position = new Vector3(-.6f, 1.65f, 5.2f); view.LookAt(new Vector3(-3.7f, 1.2f, 7));
            Capture("02-cargo");
            view.position = new Vector3(1, 1.65f, 6); view.LookAt(new Vector3(4, .9f, 9));
            Capture("03-ramp");
            view.position = new Vector3(.3f, 1.65f, 14.4f); view.LookAt(new Vector3(-3.7f, .9f, 16.5f));
            Capture("04-rear-room");
            view.localPosition = Vector3.up * 1.65f; view.localRotation = Quaternion.identity;

            var crate = demo.Bodies.Single(b => b.name == "Carry crate / 4 kg");
            PlacePlayer(demo, new Vector3(1.8f, .03f, 3));
            view.LookAt(crate.worldCenterOfMass); demo.Interact();
            Assert.That(demo.HeldBody, Is.EqualTo(crate), "E ray must select cargo. Hits: " + string.Join(", ",
                Physics.RaycastAll(view.position, view.forward, 3.5f).Select(h => h.collider.name + " at " + h.distance + " rb=" + h.rigidbody)));
            demo.Interact(); Assert.That(demo.HeldBody, Is.Null);
            Vector3 before = crate.position;
            demo.Impulse(crate, Vector3.forward, crate.worldCenterOfMass);
            yield return new WaitForSeconds(.4f);
            Assert.That(Vector3.Distance(crate.position, before), Is.GreaterThan(.15f));
            Assert.That(demo.TryHold(crate), Is.True); Assert.That(demo.HeldBody, Is.EqualTo(crate));
            demo.Interact(); Assert.That(demo.HeldBody, Is.Null);
            Assert.That(demo.TryHold(demo.Bodies.Single(b => b.mass == 35)), Is.False);
            Assert.That(demo.TryHold(demo.Bodies.Single(b => b.GetComponent<HingeJoint>())), Is.False);

            PlacePlayer(demo, new Vector3(0, .03f, 10));
            demo.Interact(); demo.Door.Tick(1, demo.Player.Feet);
            Assert.That(demo.Door.State, Is.EqualTo(DoorState.Open));
            Physics.SyncTransforms();
            demo.Interact(); demo.Door.Tick(1, demo.Player.Feet);
            Assert.That(demo.Door.State, Is.EqualTo(DoorState.Closed));
            var delivery = demo.Trigger.Target;
            delivery.position = demo.Trigger.transform.position; delivery.linearVelocity = Vector3.zero;
            Physics.SyncTransforms(); yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            Assert.That(demo.Trigger.Entries, Is.EqualTo(1));
            Assert.That(demo.Trigger.Indicator.text, Does.Contain("ГРУЗ ПРИНЯТ"));

            // Exercise the actual campaign controller against the room's solid collision shell.
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                demo.Player.transform.position = new Vector3(7, .03f, 2);
                Physics.SyncTransforms();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D)); InputSystem.Update();
                for (int i = 0; i < 90; i++) demo.Player.Simulate(1f / 60);
                Assert.That(demo.Player.Feet.x, Is.LessThan(7.3f), "Room wall must block the controller.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
            }
            finally { InputSystem.RemoveDevice(keyboard); }
            demo.ResetDemo();
            Assert.That(demo.Trigger.Entries, Is.Zero); Assert.That(demo.Door.State, Is.EqualTo(DoorState.Closed));
            Assert.That(Vector3.Distance(demo.Player.Feet, demo.Spawn.position), Is.LessThan(.001f));
            Assert.That(demo.Bodies.All(b => b.linearVelocity == Vector3.zero), Is.True);
            demo.ShowColliders = true; yield return null; yield return null;
            Assert.That(lines.All(l => l.enabled), Is.True);
            Capture("05-colliders");
            LogAssert.NoUnexpectedReceived();
        }

        static void PlacePlayer(PhysicsDemo demo, Vector3 position)
        {
            var cc = demo.Player.GetComponent<CharacterController>(); cc.enabled = false;
            demo.Player.transform.SetPositionAndRotation(position, Quaternion.identity);
            demo.Player.View.localPosition = Vector3.up * 1.65f; demo.Player.View.localRotation = Quaternion.identity;
            cc.enabled = true; Physics.SyncTransforms();
        }

        static void Capture(string name)
        {
            var camera = Camera.main; var previous = RenderTexture.active;
            var target = new RenderTexture(1600, 1000, 24); var image = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1600, 1000), 0, 0); image.Apply();
                System.IO.Directory.CreateDirectory(Reports); System.IO.File.WriteAllBytes(Reports + "/" + name + ".png", image.EncodeToPNG());
            }
            finally { camera.targetTexture = null; RenderTexture.active = previous; Object.Destroy(image); target.Release(); Object.Destroy(target); }
        }
    }
}
#endif
