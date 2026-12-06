using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EchoGame.Tests
{
    public sealed class DiscoveryPulseTests
    {
        [UnityTest]
        public IEnumerator SceneMarkersCreateAScannerAndRouteTheWaveThroughASidePassage()
        {
            Time.timeScale = 1;
            var scene = SceneManager.CreateScene("Scan marker fixture");
            var first = MakeRoom("Start", Vector3.zero);
            var side = MakeRoom("Side", Vector3.right * 7);
            var distant = MakeRoom("Distant", Vector3.right * 14);
            var blocked = MakeRoom("Blocked", Vector3.forward * 7);
            AddPassage(first, side, Vector3.right * 3.5f);
            AddPassage(side, distant, Vector3.right * 10.5f);
            AddPassage(first, blocked, Vector3.forward * 3.5f).gameObject.AddComponent<DoorController>();

            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SceneManager.MoveGameObjectToScene(marker, scene);
            marker.transform.position = new Vector3(14, 1, 0);
            marker.AddComponent<Scannable>();
            var controller = MakeObject("Player").AddComponent<PlayerController>();
            var camera = MakeObject("View").AddComponent<Camera>();
            camera.enabled = false;
            camera.transform.SetParent(controller.transform);
            controller.View = camera.transform;

            var manager = MakeObject("Game manager");
            manager.SetActive(false);
            var cycles = manager.AddComponent<TimeCycleManager>();
            cycles.enabled = false;
            cycles.Player = controller;
            cycles.Spawn = controller.transform;
            cycles.Echoes = manager.AddComponent<EchoManager>();
            cycles.AutoStartRecording = false;
            var game = manager.AddComponent<GameManager>();
            game.Cycles = cycles;
            cycles.Game = game;
            try
            {
                manager.SetActive(true);
                yield return null;
                Assert.That(game.DiscoveryPulse, Is.SameAs(controller.GetComponent<DiscoveryPulse>()));
                Assert.That(game.DiscoveryPulse, Is.Not.Null);
                game.DiscoveryPulse.Emit(controller);
                yield return new WaitForSeconds(1);

                var waves = scene.GetRootGameObjects().Single(root => root.name == "Discovery pulse effects")
                    .GetComponentsInChildren<MeshFilter>();
                var sideWave = waves.Single(mesh => mesh.sharedMesh.bounds.center.x > 13);
                var blockedWave = waves.Single(mesh => mesh.sharedMesh.bounds.center.z > 6);
                Assert.That(sideWave.GetComponent<MeshRenderer>().enabled, Is.True);
                Assert.That(blockedWave.GetComponent<MeshRenderer>().enabled, Is.False);
                Assert.That(marker.GetComponentInChildren<LineRenderer>().enabled, Is.True);
            }
            finally
            {
                SceneManager.UnloadSceneAsync(scene);
            }
            yield return null;

            GameObject MakeObject(string name)
            {
                var instance = new GameObject(name);
                SceneManager.MoveGameObjectToScene(instance, scene);
                return instance;
            }

            ScanRoom MakeRoom(string name, Vector3 position)
            {
                var room = MakeObject(name).AddComponent<ScanRoom>();
                room.transform.position = position + Vector3.up * 2;
                room.Size = new Vector3(6, 4, 6);
                return room;
            }

            ScanPassage AddPassage(ScanRoom from, ScanRoom to, Vector3 position)
            {
                var portal = MakeObject("Passage").AddComponent<ScanPassage>();
                portal.FirstRoom = from;
                portal.SecondRoom = to;
                portal.transform.position = position;
                return portal;
            }
        }

        [UnityTest]
        public IEnumerator PulseRevealsThenHidesTheCableWithoutEndingTheRecording()
        {
            yield return SceneManager.LoadSceneAsync("Level_01");
            yield return null;
            var game = Object.FindAnyObjectByType<GameManager>();
            game.Cycles.Introduction.StartCycle();
            var pulse = game.DiscoveryPulse;
            var plate = game.Cycles.Puzzle.Plate;
            var door = game.Cycles.Puzzle.Door;
            var cable = Object.FindAnyObjectByType<ScanCable>();
            var effects = game.gameObject.scene.GetRootGameObjects().Single(root => root.name == "Discovery pulse effects").transform;
            Assert.That(pulse, Is.Not.Null);
            Assert.That(pulse.gameObject, Is.SameAs(game.Cycles.Player.gameObject));
            Assert.That(effects.Find("Discovery hexagons").GetComponent<Renderer>().sharedMaterial.shader.isSupported, Is.True);
            Assert.That(cable.Segments.Length, Is.EqualTo(3));
            Assert.That(cable.Segments.All(c => !c.enabled), Is.True);
            Assert.That(pulse.DarkeningSeconds, Is.EqualTo(2));
            Assert.That(pulse.HighlightSeconds, Is.EqualTo(4));

            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                float recordingStart = game.Cycles.RecordingStart;
                int cycle = game.Cycles.CycleNumber;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                var dark = game.Cycles.Player.View.Find("Discovery darkening").GetComponent<Renderer>();
                var wave = effects.Find("Discovery hexagons").GetComponent<Renderer>();
                Assert.That(dark.enabled && wave.enabled, Is.True);
                var grid = wave.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(grid.bounds.size.y, Is.GreaterThan(3.8f));
                var surfaceIds = grid.uv.Select(vertex => (int)vertex.y).Distinct().ToArray();
                Assert.That(surfaceIds, Is.EquivalentTo(new[] { 0, 1, 2, 3, 4, 5 }));
                Assert.That(game.Cycles.IsRecording, Is.True);
                Assert.That(game.Cycles.RecordingStart, Is.EqualTo(recordingStart));
                Assert.That(game.Cycles.CycleNumber, Is.EqualTo(cycle));
                Assert.That(plate.IsActive || door.Command, Is.False);

                yield return new WaitForSeconds(1.1f);
                Assert.That(wave.enabled, Is.True);
                Assert.That(effects.Find("Discovery adjacent room").GetComponent<Renderer>().enabled, Is.False);
                Assert.That(effects.Find("Discovery threshold").GetComponent<Renderer>().enabled, Is.False);
                yield return new WaitForSeconds(1f);
                Assert.That(dark.enabled || wave.enabled, Is.False);
                Assert.That(cable.Segments.All(c => c.enabled), Is.True);
                Assert.That(door.GetComponentInChildren<LineRenderer>().enabled, Is.True);
                yield return new WaitForSeconds(2f);
                Assert.That(cable.Segments.All(c => !c.enabled), Is.True);

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
                yield return null;
                yield return null;
                Assert.That(dark.enabled, Is.True);
                game.Cycles.Restart(false);
                Assert.That(dark.enabled || wave.enabled, Is.False);
                Assert.That(cable.Segments.All(c => !c.enabled), Is.True);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator OpenDoorLetsTheSamePulseReachTheAdjacentRoom()
        {
            yield return SceneManager.LoadSceneAsync("Level_01");
            yield return null;
            var game = Object.FindAnyObjectByType<GameManager>();
            game.Cycles.Introduction.StartCycle();
            var board = game.Cycles.Puzzle;
            Vector3 feet = board.Plate.transform.position;
            game.Cycles.Echoes.Add(new EchoRecording(new List<EchoFrame>
            {
                new EchoFrame(0, feet, 0, 0),
                new EchoFrame(12, feet, 0, 0)
            }));
            yield return new WaitForSeconds(.55f);
            Assert.That(board.Door.State, Is.EqualTo(DoorState.Open));
            var cable = Object.FindAnyObjectByType<ScanCable>();
            Assert.That(cable.Segments.All(segment => !segment.enabled), Is.True);

            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                var effects = game.gameObject.scene.GetRootGameObjects().Single(root => root.name == "Discovery pulse effects").transform;
                var threshold = effects.Find("Discovery threshold").GetComponent<Renderer>();
                var nextRoom = effects.Find("Discovery adjacent room").GetComponent<Renderer>();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForSeconds(.25f);
                Assert.That(threshold.enabled || nextRoom.enabled, Is.False);
                yield return new WaitForSeconds(.6f);
                Assert.That(threshold.enabled && nextRoom.enabled, Is.True);
                var tint = new MaterialPropertyBlock();
                var signal = cable.Segments.First(segment => segment.enabled);
                signal.GetPropertyBlock(tint);
                Assert.That(tint.GetColor("_Tint").g, Is.GreaterThan(tint.GetColor("_Tint").b));
                Assert.That(threshold.sharedMaterial, Is.SameAs(nextRoom.sharedMaterial));
                var grid = nextRoom.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(grid.bounds.min.z, Is.GreaterThan(board.Door.transform.position.z));
                Assert.That(grid.bounds.size.y, Is.GreaterThan(3.8f));
                game.Cycles.Restart(false);
                Assert.That(threshold.enabled || nextRoom.enabled, Is.False);
                Assert.That(cable.Segments.All(segment => !segment.enabled), Is.True);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
            }
        }
    }
}
