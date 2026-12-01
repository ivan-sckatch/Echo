using UnityEngine;

namespace EchoGame.Editor
{
    static class ScanSceneAuthoring
    {
        static ScanRoom Room(string name, Vector3 center, Vector3 size)
        {
            var room = new GameObject(name).AddComponent<ScanRoom>();
            room.transform.position = center;
            room.Size = size;
            return room;
        }

        static void Passage(DoorController door, ScanRoom first, ScanRoom second)
        {
            var passage = door.gameObject.AddComponent<ScanPassage>();
            passage.FirstRoom = first;
            passage.SecondRoom = second;
        }

        public static void Level01(PlayerController player, PressurePlate plate, DoorController door, Renderer[] segments)
        {
            var first = Room("Scan Room · Load Interface", new Vector3(0, 2, 6.975f), new Vector3(19.1f, 4, 13.05f));
            var second = Room("Scan Room · Temporal Test", new Vector3(0, 2, 19.025f), new Vector3(19.1f, 4, 9.05f));
            Passage(door, first, second);
            player.gameObject.AddComponent<DiscoveryPulse>();

            var size = plate.HalfExtents;
            float top = plate.Surface
                ? plate.transform.InverseTransformPoint(plate.Surface.bounds.center + Vector3.up * plate.Surface.bounds.extents.y).y
                : .12f;
            top += .025f;
            plate.gameObject.AddComponent<Scannable>().Outline = new[]
            {
                new Vector3(-size.x, top, -size.z), new Vector3(size.x, top, -size.z),
                new Vector3(size.x, top, size.z), new Vector3(-size.x, top, size.z)
            };

            float side = 1.51f, depth = -.37f;
            if (segments.Length > 0 && segments[segments.Length - 1])
            {
                Bounds end = segments[segments.Length - 1].bounds;
                Vector3 localEnd = door.transform.InverseTransformPoint(end.center);
                side = Mathf.Max(side, Mathf.Abs(localEnd.x));
                depth = Mathf.Min(depth, localEnd.z + end.extents.z);
            }
            door.gameObject.AddComponent<Scannable>().Outline = new[]
            {
                new Vector3(-side, .057f, depth), new Vector3(-side, 3.42f, depth),
                new Vector3(side, 3.42f, depth), new Vector3(side, .057f, depth)
            };
            var cable = new GameObject("Scan Cable · Plate to Door").AddComponent<ScanCable>();
            cable.SignalSource = plate;
            cable.Segments = segments;
        }

        public static void Level02(PlayerController player, PhaseNode hidden, PhaseNode a, PhaseNode b,
            DoorController firstDoor, DoorController secondDoor)
        {
            var first = Room("Scan Room · Hidden Signal", new Vector3(0, 2, 5), new Vector3(17.16f, 4, 9.28f));
            var second = Room("Scan Room · Dual Resonance", new Vector3(0, 2, 17), new Vector3(17.16f, 4, 13.28f));
            var third = Room("Scan Room · Exit", new Vector3(0, 2, 27), new Vector3(17.16f, 4, 5.28f));
            Passage(firstDoor, first, second);
            Passage(secondDoor, second, third);
            player.gameObject.AddComponent<DiscoveryPulse>();
            hidden.gameObject.AddComponent<Scannable>().PulseResponse = Scannable.Response.Detour;
            a.gameObject.AddComponent<Scannable>();
            b.gameObject.AddComponent<Scannable>();

            Cable("Hidden Node to Door", firstDoor,
                new Vector3(2.2f, 1.24f, 9.10f), new Vector3(2.2f, .075f, 9.10f),
                new Vector3(1.62f, .075f, 9.10f), new Vector3(1.62f, .075f, 9.60f));
            Cable("Node A to Controller", a,
                new Vector3(-8.15f, 1.24f, 17), new Vector3(-8.15f, .075f, 17), new Vector3(-8.15f, .075f, 22.70f),
                new Vector3(4.55f, .075f, 22.70f), new Vector3(4.55f, 1.15f, 23.23f));
            Cable("Node B to Controller", b,
                new Vector3(8.15f, 1.24f, 17), new Vector3(8.15f, .075f, 17), new Vector3(8.15f, .075f, 23.15f),
                new Vector3(5.05f, .075f, 23.15f), new Vector3(5.05f, 1.15f, 23.23f));
            Cable("Controller to Exit Door", secondDoor,
                new Vector3(4.8f, 1.15f, 23.23f), new Vector3(4.8f, .075f, 23.23f),
                new Vector3(1.62f, .075f, 23.23f), new Vector3(1.62f, .075f, 23.60f));
        }

        static void Cable(string name, MonoBehaviour signal, params Vector3[] points)
        {
            var cable = new GameObject("Scan Cable · " + name).AddComponent<ScanCable>();
            cable.SignalSource = signal;
            cable.Points = points;
        }
    }
}
