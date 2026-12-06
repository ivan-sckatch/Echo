using UnityEngine;

namespace EchoGame.Editor
{
    static class ScanSceneAuthoring
    {
        static Transform Group(Transform parent, string name)
        {
            var group = parent.Find(name);
            if (group) return group;

            group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        static T GetOrAdd<T>(GameObject owner) where T : Component =>
            owner.TryGetComponent<T>(out var component) ? component : owner.AddComponent<T>();

        static ScanRoom Room(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var room = GetOrAdd<ScanRoom>(Group(parent, name).gameObject);
            room.transform.position = center;
            room.Size = size;
            return room;
        }

        static void Passage(DoorController door, ScanRoom first, ScanRoom second)
        {
            var passage = GetOrAdd<ScanPassage>(door.gameObject);
            passage.FirstRoom = first;
            passage.SecondRoom = second;
        }

        public static void Level01(Transform environment, PlayerController player, PressurePlate plate,
            DoorController door, ScanCable cable, Renderer[] segments)
        {
            var rooms = Group(environment, "ScanRooms");
            var first = Room(rooms, "Load Interface", new Vector3(0, 2, 6.975f), new Vector3(19.1f, 4, 13.05f));
            var second = Room(rooms, "Temporal Test", new Vector3(0, 2, 19.025f), new Vector3(19.1f, 4, 9.05f));
            Passage(door, first, second);
            GetOrAdd<DiscoveryPulse>(player.gameObject);

            var size = plate.HalfExtents;
            float top = plate.Surface
                ? plate.transform.InverseTransformPoint(plate.Surface.bounds.center + Vector3.up * plate.Surface.bounds.extents.y).y
                : .12f;
            top += .025f;
            GetOrAdd<Scannable>(plate.gameObject).Outline = new[]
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
            GetOrAdd<Scannable>(door.gameObject).Outline = new[]
            {
                new Vector3(-side, .057f, depth), new Vector3(-side, 3.42f, depth),
                new Vector3(side, 3.42f, depth), new Vector3(side, .057f, depth)
            };
            cable.SignalSource = plate;
            cable.Segments = segments;
        }

        public static void Level02(Transform environment, Transform mechanisms, PlayerController player,
            PhaseNode hidden, PhaseNode a, PhaseNode b, DoorController firstDoor, DoorController secondDoor,
            Transform controllerPanel)
        {
            var rooms = Group(environment, "ScanRooms");
            var first = Room(rooms, "Hidden Signal", new Vector3(0, 2, 5), new Vector3(17.16f, 4, 9.28f));
            var second = Room(rooms, "Dual Resonance", new Vector3(0, 2, 17), new Vector3(17.16f, 4, 13.28f));
            var third = Room(rooms, "Exit", new Vector3(0, 2, 27), new Vector3(17.16f, 4, 5.28f));
            Passage(firstDoor, first, second);
            Passage(secondDoor, second, third);
            player.gameObject.AddComponent<DiscoveryPulse>();
            hidden.gameObject.AddComponent<Scannable>().PulseResponse = Scannable.Response.Detour;
            a.gameObject.AddComponent<Scannable>().PulseResponse = Scannable.Response.Detour;
            b.gameObject.AddComponent<Scannable>().PulseResponse = Scannable.Response.Detour;

            var cables = Group(mechanisms, "SignalCables");
            Vector3 hiddenPosition = hidden.transform.position;
            Vector3 doorPosition = firstDoor.transform.position;
            const float floorHeight = .055f;
            float wallCableZ = doorPosition.z - .31f;
            float plinthCableZ = doorPosition.z - .36f;
            Cable(cables, "Hidden Node to Door", firstDoor,
                new Vector3(hiddenPosition.x, hiddenPosition.y - .385f, wallCableZ),
                new Vector3(hiddenPosition.x, .38f, wallCableZ),
                new Vector3(hiddenPosition.x, .33f, plinthCableZ),
                new Vector3(hiddenPosition.x, floorHeight, plinthCableZ),
                new Vector3(doorPosition.x + 1.62f, floorHeight, plinthCableZ));
            const float sideWallX = 8.58f, sidePlinthX = 8.56f;
            const float plinthTop = .33f, wallBend = .38f;
            Vector3 nodeA = a.transform.position;
            Vector3 nodeB = b.transform.position;
            Vector3 panel = controllerPanel.position;
            Vector3 exit = secondDoor.transform.position;
            float panelBottom = panel.y - 1.05f;
            float rearWallZ = exit.z - .31f;
            float rearPlinthZ = exit.z - .36f;
            float thresholdZ = exit.z - .52f;
            float leftPort = panel.x - .35f, rightPort = panel.x + .35f;
            float leftRiserZ = rearPlinthZ - .05f;

            Cable(cables, "Node A to Controller", a,
                new Vector3(-sideWallX, nodeA.y - .43f, nodeA.z),
                new Vector3(-sideWallX, wallBend, nodeA.z),
                new Vector3(-sidePlinthX, plinthTop, nodeA.z),
                new Vector3(-sidePlinthX, floorHeight, nodeA.z),
                new Vector3(-sidePlinthX, floorHeight, thresholdZ),
                new Vector3(leftPort, floorHeight, thresholdZ),
                new Vector3(leftPort, floorHeight, leftRiserZ),
                new Vector3(leftPort, plinthTop, leftRiserZ),
                new Vector3(leftPort, wallBend, rearWallZ),
                new Vector3(leftPort, panelBottom, rearWallZ));
            Cable(cables, "Node B to Controller", b,
                new Vector3(sideWallX, nodeB.y - .43f, nodeB.z),
                new Vector3(sideWallX, wallBend, nodeB.z),
                new Vector3(sidePlinthX, plinthTop, nodeB.z),
                new Vector3(sidePlinthX, floorHeight, nodeB.z),
                new Vector3(sidePlinthX, floorHeight, rearPlinthZ),
                new Vector3(rightPort, floorHeight, rearPlinthZ),
                new Vector3(rightPort, plinthTop, rearPlinthZ),
                new Vector3(rightPort, wallBend, rearWallZ),
                new Vector3(rightPort, panelBottom, rearWallZ));
            Cable(cables, "Controller to Exit Door", secondDoor,
                new Vector3(panel.x, panelBottom, rearWallZ),
                new Vector3(panel.x, wallBend, rearWallZ),
                new Vector3(panel.x, plinthTop, rearPlinthZ),
                new Vector3(panel.x, floorHeight, rearPlinthZ),
                new Vector3(exit.x + 1.62f, floorHeight, rearPlinthZ));
        }

        static void Cable(Transform parent, string name, MonoBehaviour signal, params Vector3[] points)
        {
            var cable = Group(parent, name).gameObject.AddComponent<ScanCable>();
            cable.SignalSource = signal;
            cable.Points = points;
        }
    }
}
