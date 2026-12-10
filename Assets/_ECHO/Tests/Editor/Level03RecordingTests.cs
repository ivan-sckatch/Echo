using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace EchoGame.Tests
{
    public class Level03RecordingTests
    {
        [Test]
        public void FloorSeamBackingCoversTheSolidFloorAndLeavesTheBridgeGapOpen()
        {
            var scene = EditorSceneManager.OpenScene(EchoGame.Editor.Level03Builder.Path);
            var level = scene.GetRootGameObjects().Single(root => root.name == "Level_03");
            var environment = level.transform.Find("Environment");
            var strips = environment.Cast<Transform>().Where(child => child.name == "Tutorial floor").ToArray();
            Assert.That(strips, Has.Length.EqualTo(3));
            Physics.SyncTransforms();

            var bridge = level.GetComponentInChildren<Level03Controller>().BridgeDeck.transform.position;
            foreach (var strip in strips)
            {
                var backing = strip.Find("Floor seam backing");
                Assert.That(backing, Is.Not.Null);
                var renderer = backing.GetComponent<MeshRenderer>();
                Assert.That(renderer.enabled && backing.gameObject.activeInHierarchy, Is.True);
                Assert.That(backing.GetComponent<Collider>(), Is.Null);
                var bounds = renderer.bounds;
                var physical = strip.GetComponent<BoxCollider>().bounds;
                Assert.That(bounds.min.x, Is.EqualTo(physical.min.x).Within(.001f));
                Assert.That(bounds.max.x, Is.EqualTo(physical.max.x).Within(.001f));
                Assert.That(bounds.min.z, Is.EqualTo(physical.min.z).Within(.001f));
                Assert.That(bounds.max.z, Is.EqualTo(physical.max.z).Within(.001f));
                Assert.That(bounds.max.y, Is.EqualTo(physical.max.y - .02f).Within(.001f));
                Assert.That(bounds.Contains(new Vector3(bridge.x, bounds.center.y, bridge.z)), Is.False);
            }
        }

        [Test]
        public void CorridorDoorsStayWithinTheirJambsAndClearThePassage()
        {
            var scene = EditorSceneManager.OpenScene(EchoGame.Editor.Level03Builder.Path);
            var puzzle = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Level03Controller>())
                .Single();

            foreach (var door in puzzle.Doors.Select(timed => timed.Door).Prepend(puzzle.BridgeGate))
            {
                var colliders = door.Panel.GetComponentsInChildren<Collider>();
                Assert.That(colliders, Is.Not.Empty, door.name);
                var outside = door.transform.TransformPoint(0, 0, -3);
                var passage = new Ray(outside + Vector3.up * 1.65f, door.transform.forward);

                try
                {
                    door.ResetMechanism();
                    Physics.SyncTransforms();
                    Assert.That(colliders.Any(c => c.Raycast(passage, out _, 6)), Is.True, door.name);
                    var closedBounds = colliders.Select(c => c.bounds).ToArray();

                    for (int step = 1; step <= 20; step++)
                    {
                        bool opening = step <= 10;
                        door.SetCommand(opening);
                        door.Tick((opening ? door.OpenSeconds : door.CloseSeconds) * .1001f, outside);
                        Physics.SyncTransforms();
                        for (int i = 0; i < colliders.Length; i++)
                        {
                            var bounds = colliders[i].bounds;
                            Assert.That(bounds.center.x, Is.EqualTo(closedBounds[i].center.x).Within(.001f), door.name);
                            Assert.That(bounds.center.z, Is.EqualTo(closedBounds[i].center.z).Within(.001f), door.name);
                        }

                        if (step == 10)
                        {
                            Assert.That(door.State, Is.EqualTo(DoorState.Open), door.name);
                            Assert.That(colliders.Min(c => c.bounds.min.y),
                                Is.GreaterThanOrEqualTo(door.transform.position.y + 3.4f), door.name);
                        }
                    }

                    Assert.That(door.State, Is.EqualTo(DoorState.Closed), door.name);
                    Assert.That(colliders.Any(c => c.Raycast(passage, out _, 6)), Is.True, door.name);
                }
                finally
                {
                    door.ResetMechanism();
                }
            }
        }

        [Test] public void BuilderRebuildsOnlyThirdScene()
        {
            var one = System.IO.File.ReadAllBytes("Assets/_ECHO/Scenes/Levels/Level_01.unity");
            var two = System.IO.File.ReadAllBytes("Assets/_ECHO/Scenes/Levels/Level_02.unity");
            EchoGame.Editor.Level03Builder.BuildScene(false); EchoGame.Editor.Level03Builder.BuildScene(false);
            Assert.That(Object.FindObjectsByType<PulseButton>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<TimedDoor>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(Object.FindAnyObjectByType<Level03Controller>().BridgePlate, Is.Not.Null);
            Assert.That(Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(System.IO.File.ReadAllBytes("Assets/_ECHO/Scenes/Levels/Level_01.unity"), Is.EqualTo(one));
            Assert.That(System.IO.File.ReadAllBytes("Assets/_ECHO/Scenes/Levels/Level_02.unity"), Is.EqualTo(two));
        }
        static EchoRecording Clip(float start, float end) => new EchoRecording(new List<EchoFrame> { new EchoFrame(start, Vector3.zero, 0, 0), new EchoFrame(end, Vector3.zero, 0, 0) });
        [Test] public void CompositeKeepsHalfOpenGapsAndActions()
        {
            var a = new EchoRecording(new List<EchoFrame> { new EchoFrame(3, Vector3.left,0,0),new EchoFrame(5,Vector3.left,0,0) },new List<RecordedInteraction>{new RecordedInteraction(4,"A")});
            var b = new EchoRecording(new List<EchoFrame> { new EchoFrame(11,Vector3.right,0,0),new EchoFrame(13,Vector3.right,0,0) },new List<RecordedInteraction>{new RecordedInteraction(12,"B")});
            var combined = EchoRecording.Combine(new[]{b,a});
            Assert.That(combined.Fragments.Count,Is.EqualTo(2)); Assert.That(combined.Actions.Count,Is.EqualTo(2));
            Assert.That(combined.IsActiveAt(3),Is.True); Assert.That(combined.IsActiveAt(5),Is.False); Assert.That(combined.IsActiveAt(10),Is.False); Assert.That(combined.IsActiveAt(11),Is.True); Assert.That(combined.IsActiveAt(13),Is.False);
            Assert.That(combined.Sample(11).Position,Is.EqualTo(Vector3.right)); Assert.That(a.Actions.Count,Is.EqualTo(1));
            Assert.Throws<System.ArgumentException>(()=>EchoRecording.Combine(new[]{a,Clip(4,6)}));
        }
        [Test] public void LateStationaryPressIsMeaningfulAndHalfOpen()
        {
            var r = new EchoRecording(new List<EchoFrame> { new EchoFrame(10, Vector3.one, 20, 0), new EchoFrame(13, Vector3.one, 20, 0) },
                new List<RecordedInteraction> { new RecordedInteraction(12, "B"), new RecordedInteraction(13, "B") });
            Assert.That(r.StartTime, Is.EqualTo(10)); Assert.That(r.EndTime, Is.EqualTo(13)); Assert.That(r.Length, Is.EqualTo(3));
            Assert.That(r.Actions.Count, Is.EqualTo(1)); Assert.That(r.HasActivity(.75f), Is.True);
            Assert.That(Clip(10, 13).HasActivity(.75f), Is.False);
        }
        [Test] public void IntervalTouchAllowedOverlapRejectedWithoutEviction()
        {
            var root = new GameObject("Interval test"); var prefab = new GameObject("Playback");
            try
            {
                var manager = root.AddComponent<EchoManager>(); manager.Container = root.transform; manager.ConcurrentIntervals = true;
                manager.Prefab = prefab.AddComponent<EchoPlayback>(); manager.Prefab.Body = new GameObject("Body").transform; manager.Prefab.Body.SetParent(prefab.transform);
                manager.Add(Clip(0, 8)); manager.Add(Clip(8, 16));
                Assert.That(manager.Echoes.Count, Is.EqualTo(2)); Assert.That(manager.FindConflict(Clip(7.99f, 8.01f)), Is.Not.Null);
                manager.Add(Clip(2, 3)); Assert.That(manager.Echoes.Count, Is.EqualTo(2));
                Assert.That(manager.Echoes[0].Id, Is.EqualTo(1)); Assert.That(manager.Echoes[1].Id, Is.EqualTo(2));
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(prefab); }
        }
    }
}
