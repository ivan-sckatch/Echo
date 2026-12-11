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

        static ScanPassage Passage(GameObject owner, ScanRoom first, ScanRoom second)
        {
            var passage = GetOrAdd<ScanPassage>(owner);
            passage.FirstRoom = first;
            passage.SecondRoom = second;
            return passage;
        }

        static void Passage(DoorController door, ScanRoom first, ScanRoom second) =>
            Passage(door.gameObject, first, second);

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

        public static void Level03(Level03Controller puzzle)
        {
            var root = puzzle.transform.root;
            var rooms = Group(root.Find("Environment"), "ScanRooms");
            var passages = Group(rooms, "Open passages");
            var gate = puzzle.BridgeGate;
            var exit = puzzle.Doors[0].Door;
            var button = puzzle.Buttons[0];
            var entrance = puzzle.Chambers[0].Entrance;

            var start = Region("Start", -11.76f, 3.76f, .24f, 5.76f);
            var gallery = Region("Plate gallery", -11.76f, -9.24f, 6.24f, 13.16f);
            var plateRoom = Region("Plate chamber", -8.76f, -.24f, 6.24f, 13.76f);
            var approach = Region("Bridge approach", .24f, 3.76f, 5.77f, 10.125f);
            var landing = Region("Bridge landing", .24f, 3.76f, 15.125f, exit.transform.position.z - .39f);
            var crossing = Region("Cross passage", -11.76f, -.24f, 14.24f, 17.76f);
            var returnGallery = Region("Button gallery", -11.76f, -9.24f, 17.77f, 26.16f);
            var buttonRoom = Region("Button chamber", -8.76f, -.24f, 18.24f, 25.76f);
            var exitRoom = Region("Exit", .24f, 3.76f, exit.transform.position.z + .39f, 28.25f);

            Open("Start to gallery", start, gallery, -10.5f, 6, 2.52f, ScanPassage.Direction.Z);
            Open("Start to corridor", start, approach, 2, 5.765f, 3.52f, ScanPassage.Direction.Z);
            Open("Plate chamber opening", gallery, plateRoom, -9, 10, 3, ScanPassage.Direction.X, 3.4f);
            var bridgePassage = Passage(gate.gameObject, approach, landing);
            bridgePassage.Axis = ScanPassage.Direction.Z;
            bridgePassage.Width = puzzle.BridgeDeck.size.x * Mathf.Abs(puzzle.BridgeDeck.transform.lossyScale.x);
            Open("Corridor to cross passage", landing, crossing, 0, 16.5f, 2.5f, ScanPassage.Direction.X);
            Open("Cross passage to gallery", crossing, returnGallery, -10.5f, 17.765f, 2.52f, ScanPassage.Direction.Z);
            Passage(entrance.gameObject, returnGallery, buttonRoom).Axis = ScanPassage.Direction.X;
            Passage(exit.gameObject, landing, exitRoom).Axis = ScanPassage.Direction.Z;

            GetOrAdd<DiscoveryPulse>(puzzle.Cycles.Player.gameObject);
            var plate = puzzle.BridgePlate;
            float plateTop = plate.transform.InverseTransformPoint(plate.Surface.bounds.center +
                Vector3.up * plate.Surface.bounds.extents.y).y + .025f;
            Outline(plate.gameObject, plate.HalfExtents.x, plate.HalfExtents.z, plateTop);
            var deck = Outline(puzzle.BridgeDeck.gameObject, .49f, .49f, .53f);
            deck.Passage = bridgePassage;
            GetOrAdd<Scannable>(button.gameObject);
            foreach (var door in new[] { gate, entrance, exit })
            {
                GetOrAdd<Scannable>(door.gameObject).Outline = new[]
                {
                    new Vector3(-1.48f, .045f, -.38f), new Vector3(-1.48f, 3.4f, -.38f),
                    new Vector3(1.48f, 3.4f, -.38f), new Vector3(1.48f, .045f, -.38f)
                };
            }

            var cables = Group(root.Find("Mechanisms"), "Discovery signal cables");
            Vector3 platePosition = plate.transform.position, gatePosition = gate.transform.position;
            Vector3 buttonPosition = button.transform.position, exitPosition = exit.transform.position;
            const float floor = .06f, chamberEdge = -.28f;
            var pedestal = button.transform.parent.Find("Button pedestal");
            Vector3 buttonCable = pedestal.position - Vector3.right * .15f;
            buttonCable.y = floor;
            Cable(cables, "Plate to bridge gate", plate,
                new Vector3(platePosition.x + plate.HalfExtents.x, floor, platePosition.z),
                new Vector3(chamberEdge, floor, platePosition.z),
                new Vector3(chamberEdge, .25f, gatePosition.z - .4f),
                new Vector3(.46f, .25f, gatePosition.z - .4f),
                new Vector3(.46f, .53f, gatePosition.z - .4f));
            Cable(cables, "Button to chamber lock", button,
                buttonCable,
                new Vector3(-8.48f, floor, buttonPosition.z),
                new Vector3(-8.48f, floor, entrance.transform.position.z + 1.53f),
                new Vector3(-8.48f, .4f, entrance.transform.position.z + 1.53f));
            Cable(cables, "Button to exit gate", button,
                buttonCable,
                new Vector3(chamberEdge, floor, buttonPosition.z),
                new Vector3(chamberEdge, floor, exitPosition.z - .53f),
                new Vector3(.54f, floor, exitPosition.z - .53f),
                new Vector3(.54f, .42f, exitPosition.z - .53f));

            ScanRoom Region(string name, float left, float right, float near, float far) =>
                Room(rooms, name, new Vector3((left + right) * .5f, 2.19f, (near + far) * .5f),
                    new Vector3(right - left, 4.38f, far - near));

            void Open(string name, ScanRoom first, ScanRoom second, float x, float z, float width,
                ScanPassage.Direction axis, float height = 4.38f)
            {
                var marker = Group(passages, name);
                marker.position = new Vector3(x, 0, z);
                var passage = Passage(marker.gameObject, first, second);
                passage.Width = width;
                passage.Height = height;
                passage.Axis = axis;
            }

            Scannable Outline(GameObject owner, float x, float z, float top)
            {
                var outline = GetOrAdd<Scannable>(owner);
                outline.Outline = new[]
                {
                    new Vector3(-x, top, -z), new Vector3(x, top, -z),
                    new Vector3(x, top, z), new Vector3(-x, top, z)
                };
                return outline;
            }
        }

        public static void Level04(Level04Controller puzzle)
        {
            var root = puzzle.transform.root;
            var atrium = root.Find("Atrium");
            var rooms = Group(atrium, "ScanRooms");
            var openings = Group(rooms, "Open passages");
            Bounds roof = atrium.Find("Atrium roof").GetComponent<BoxCollider>().bounds;
            const float shellInset = .20f;
            var envelope = Region("Shared atrium ceiling and walls", roof.min.x + shellInset, roof.max.x - shellInset,
                roof.min.z + shellInset, roof.max.z - shellInset, 3, roof.min.y, Vector4.zero, true);
            var corridor = Region("Lower corridor", -2.205f, 2.205f, .18f, 12, 0, 2.95f,
                new Vector4(0, 0, 0, -1), true);
            var stairs = Region("Staircase", -2.205f, 2.205f, 12, 18, 0, 7.65f,
                new Vector4(3, 3, -1, -1));
            stairs.FloorSteps = 15;
            stairs.FloorRise = .2f;
            var approach = Region("Jump approach", -2.22f, 2.22f, 18, 24, 3, 7.65f,
                new Vector4(-1, 1.4f, -1, -1));
            var balcony = Region("Bait balcony", -4.205f, -2.22f, 19.02f, 23.51f, 3, 7.65f,
                new Vector4(1.4f, -1, -1, 1.3f));
            var landing = Region("Jump landing", -2.205f, 2.205f, 26, 28.4f, 3, 7.65f,
                new Vector4(1.4f, 1.4f, -1, -1));
            float pitFloor = atrium.Find("Pit bottom").GetComponent<BoxCollider>().bounds.max.y;
            var shaft = Region("Jump fall zone", -2.23f, 2.23f, 24.025f, 25.975f, pitFloor, 7.65f,
                Vector4.one * (2.965f - pitFloor));
            shaft.FallDepth = 3 - pitFloor;
            const float serviceDeck = -2.55f;
            var westBay = Region("West service bay", -7.30f, -2.58f, .18f, 17.82f, serviceDeck, 7.65f,
                new Vector4(3 - serviceDeck, 3 - serviceDeck, 3 - serviceDeck, -1));
            var eastBay = Region("East service bay", 2.58f, 7.30f, .18f, 17.82f, serviceDeck, 7.65f,
                new Vector4(3 - serviceDeck, 3 - serviceDeck, 3 - serviceDeck, -1));
            westBay.FallDepth = eastBay.FallDepth = 3 - serviceDeck;
            westBay.CeilingWallSide = -1;
            eastBay.CeilingWallSide = 1;
            var firstNode = Region("Phase wall", -2.205f, 2.205f, 28.4f, 31.2f, 3, 7.65f,
                new Vector4(1.4f, 3.6f, -1, -1));
            var portal = Region("D1 approach", -2.205f, 2.205f, 31.2f, 31.8f, 3, 7.65f,
                new Vector4(1.4f, 1.4f, -1, -1));
            var fork = Region("Final fork", -2.255f, 2.255f, 32.2f, 44.3f, 3, 7.65f,
                new Vector4(3.6f, 3.6f, -1, 3.4f));
            var nodeRoom = Region("U2 room", -6.755f, -2.545f, 36.12f, 41.88f, 3, 7.65f,
                new Vector4(3.6f, 3.6f, 3.6f, 3.6f));
            var shelter = Region("Waiting niche", 2.545f, 5.155f, 37, 39.85f, 3, 7.65f,
                new Vector4(3.6f, 3.6f, 3.6f, 3.6f));
            var exitRoom = Region("Exit", -2.22f, 2.22f, 44.7f, 46.86f, 3, 7.65f,
                new Vector4(-1, -1, -1, 3.6f));

            Connect("Lower stair entry", corridor, stairs, 0, 12, 4.41f);
            Connect("Upper stair entry", stairs, approach, 0, 18, 4.41f);
            ServiceEdge("West stair rim", westBay, -2.25f);
            ServiceEdge("East stair rim", eastBay, 2.25f);
            Connect("Balcony opening", approach, balcony, -2.22f, 21.25f, 4.46f, ScanPassage.Direction.X);
            Connect("Jump near rim", approach, shaft, 0, 24, 4.41f).UseRimHeight = true;
            Connect("Jump far rim", shaft, landing, 0, 26, 4.41f).UseRimHeight = true;
            Connect("Landing to U1", landing, firstNode, 0, 28.4f, 4.40f);
            Connect("U1 to D1", firstNode, portal, 0, 31.2f, 4.40f);
            Connect("U2 doorway", fork, nodeRoom, -2.4f, 38, 1.98f, ScanPassage.Direction.X);
            Connect("Niche opening", fork, shelter, 2.4f, 38, 1.98f, ScanPassage.Direction.X);
            Door(puzzle.FirstDoor, portal, fork);
            Door(puzzle.ExitDoor, fork, exitRoom);

            GetOrAdd<DiscoveryPulse>(puzzle.Cycles.Player.gameObject).CeilingEnvelope = envelope;
            foreach (var node in new[] { puzzle.FirstNode, puzzle.ExitNode })
                GetOrAdd<Scannable>(node.gameObject).PulseResponse = Scannable.Response.Detour;
            foreach (var camera in puzzle.Cameras)
                GetOrAdd<Scannable>(camera.Head.gameObject);

            var cables = Group(root.Find("Mechanisms"), "Discovery signal cables");
            Cable(cables, "U1 to D1", puzzle.FirstDoor,
                new Vector3(2.16f, 4.23f, 29.8f), new Vector3(2.16f, 3.06f, 29.8f),
                new Vector3(1.66f, 3.06f, 31.55f));
            Cable(cables, "U2 to exit", puzzle.ExitDoor,
                new Vector3(-5, 4.23f, 41.83f), new Vector3(-5, 3.06f, 41.83f),
                new Vector3(-2.60f, 3.06f, 38.55f), new Vector3(-2.16f, 3.06f, 38.55f),
                new Vector3(-1.68f, 3.06f, 44.05f));

            ScanRoom Region(string name, float left, float right, float near, float far, float floor, float top,
                Vector4 wallHeights, bool ceiling = false)
            {
                var room = Room(rooms, name, new Vector3((left + right) / 2, (floor + top) / 2, (near + far) / 2),
                    new Vector3(right - left, top - floor, far - near));
                room.WallHeights = wallHeights;
                room.DrawCeiling = ceiling;
                room.ContinuousSurfaces = true;
                return room;
            }

            ScanPassage Connect(string name, ScanRoom from, ScanRoom to, float x, float z, float width,
                ScanPassage.Direction axis = ScanPassage.Direction.Z)
            {
                var marker = Group(openings, name);
                marker.position = new Vector3(x, Mathf.Max(from.Bounds.min.y, to.Bounds.min.y), z);
                var passage = Passage(marker.gameObject, from, to);
                passage.Axis = axis;
                passage.Width = width;
                return passage;
            }

            void ServiceEdge(string name, ScanRoom bay, float x)
            {
                var passage = Connect(name, stairs, bay, x, 17.5f, .6f, ScanPassage.Direction.X);
                passage.UseRimHeight = true;
                passage.transform.position = new Vector3(x, 3, 17.5f);
            }

            void Door(DoorController door, ScanRoom from, ScanRoom to)
            {
                var passage = Passage(door.gameObject, from, to);
                passage.Axis = ScanPassage.Direction.Z;
                passage.Width = 2.96f;
                var mark = GetOrAdd<Scannable>(door.gameObject);
                mark.Passage = passage;
                mark.Outline = new[]
                {
                    new Vector3(-1.48f, .045f, -.47f), new Vector3(-1.48f, 3.40f, -.47f),
                    new Vector3(1.48f, 3.40f, -.47f), new Vector3(1.48f, .045f, -.47f)
                };
            }
        }

        static void Cable(Transform parent, string name, MonoBehaviour signal, params Vector3[] points)
        {
            var cable = GetOrAdd<ScanCable>(Group(parent, name).gameObject);
            cable.SignalSource = signal;
            cable.Points = points;
        }
    }
}
