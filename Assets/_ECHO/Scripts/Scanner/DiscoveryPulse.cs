using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace EchoGame
{
    [DisallowMultipleComponent]
    public sealed class DiscoveryPulse : MonoBehaviour
    {
        [Min(0)] public float DarkeningSeconds = 2;
        [Min(0)] public float HighlightSeconds = 4;
        [Tooltip("Shared upper walls and ceiling above several floor regions.")]
        public ScanRoom CeilingEnvelope;

        const float WaveSpeed = 16, FloorOffset = .04f, CeilingOffset = .095f, WaveTrail = 2.15f;
        const int WallMaskCapacity = 16;

        sealed class RoomWave
        {
            public ScanRoom Mark;
            public Bounds Bounds;
            public MeshRenderer Renderer;
            public Mesh Mesh;
            public readonly MaterialPropertyBlock Properties = new();
            public readonly List<Vector4> Openings = new(), Detours = new();
            public Vector3 Start;
            public float Distance, End;
            public int EntryWall;
            public bool Reached;
        }

        sealed class PassageWave
        {
            public ScanPassage Mark;
            public RoomWave First, Second;
            public MeshRenderer Renderer;
            public Mesh Mesh;
            public readonly MaterialPropertyBlock Properties = new();
            public bool AlongX, Resolved, Crossed;
            public float End;

            public int Wall(RoomWave from, RoomWave toward) => AlongX
                ? (toward.Bounds.center.x > from.Bounds.center.x ? 2 : 1)
                : (toward.Bounds.center.z > from.Bounds.center.z ? 4 : 3);

            public Vector3 Gate(RoomWave from, RoomWave toward, Vector3 waveStart)
            {
                Vector3 center = Mark.transform.position;
                float half = Mark.Width * .5f;
                Bounds bounds = from.Bounds;
                if (AlongX)
                    return new Vector3(toward.Bounds.center.x > bounds.center.x ? bounds.max.x : bounds.min.x,
                        Mark.UseRimHeight ? center.y : bounds.min.y, Mathf.Clamp(waveStart.z, center.z - half, center.z + half));
                float z = toward.Bounds.center.z > bounds.center.z ? bounds.max.z : bounds.min.z;
                return new Vector3(Mathf.Clamp(waveStart.x, center.x - half, center.x + half),
                    Mark.UseRimHeight ? center.y : TreadHeight(from, z), z);
            }
        }

        sealed class Target
        {
            public Scannable Mark;
            public PhaseNode Node;
            public LineRenderer Outline;
            public PassageWave Passage;
        }

        sealed class Cable
        {
            public ScanCable Mark;
            public float SignalStarted;
            public bool Signaling;
            public readonly List<CableSegment> Segments = new();
        }

        sealed class CableSegment
        {
            public Renderer Renderer;
            public Material OriginalMaterial;
            public bool OriginallyEnabled;
            public readonly MaterialPropertyBlock Properties = new();
            public RoomWave Room;
        }

        static readonly int Tint = Shader.PropertyToID("_Tint");
        static readonly int Radius = Shader.PropertyToID("_Radius");
        static readonly int WaveStart = Shader.PropertyToID("_WaveStart");
        static readonly int SignalAge = Shader.PropertyToID("_SignalAge");
        static readonly Color Cyan = new Color(.07f, 1.28f, 1.42f);
        static readonly Color Link = new Color(.02f, .78f, .93f);
        static readonly Color Signal = new Color(.22f, 1.5f, .42f);

        readonly List<RoomWave> rooms = new();
        readonly List<PassageWave> passages = new();
        readonly List<Target> targets = new();
        readonly List<Cable> cables = new();
        readonly List<CameraVisionFloor> cameraZones = new();
        RoomWave envelopeWave;
        Material waveMaterial, fallMaterial, outlineMaterial, cableMaterial, darkMaterial, cameraOutlineMaterial;
        GameObject effects;
        Mesh screenMesh;
        MeshRenderer dark;
        float started;
        bool running;
        internal int FloorRouteVersion { get; private set; }

        // Scene-local discovery also works when a level is loaded additively.
        internal static List<T> SceneMarkers<T>(Scene scene) where T : MonoBehaviour
        {
            var components = new List<T>();
            foreach (var root in scene.GetRootGameObjects()) components.AddRange(root.GetComponentsInChildren<T>());
            components.RemoveAll(marker => !marker.isActiveAndEnabled);
            return components;
        }

        internal bool Initialize(List<ScanRoom> markers)
        {
            if (effects) return rooms.Count > 0;
            if (markers.Count == 0) return false;
            var shader = Resources.Load<Shader>("DiscoveryPulse");
            if (!shader) return false;

            effects = new GameObject("Discovery pulse effects");
            SceneManager.MoveGameObjectToScene(effects, gameObject.scene);
            darkMaterial = MakeMaterial(0, 2980, CompareFunction.Always);
            waveMaterial = MakeMaterial(1, 3020);
            if (markers.Exists(marker => marker.FallDepth > 0))
            {
                fallMaterial = MakeMaterial(1, 3020);
                fallMaterial.EnableKeyword("ECHO_FALL_SURFACE");
            }
            outlineMaterial = MakeMaterial(0, 3030);
            cableMaterial = MakeMaterial(2, 3025);

            var byMarker = new Dictionary<ScanRoom, RoomWave>();
            markers.Sort((a, b) => a.Bounds.center.z.CompareTo(b.Bounds.center.z));
            foreach (var marker in markers)
            {
                var bounds = marker.Bounds;
                if (bounds.size.x <= 0 || bounds.size.y <= FloorOffset + CeilingOffset || bounds.size.z <= 0) continue;
                if (marker == CeilingEnvelope)
                {
                    var shell = BuildHexagons(bounds, marker, wallsAndCeilingOnly: true);
                    envelopeWave = new RoomWave { Mark = marker, Bounds = bounds, Mesh = shell,
                        Renderer = AddMesh("Discovery shared ceiling", shell, waveMaterial) };
                    continue;
                }
                var mesh = BuildHexagons(bounds, marker);
                int index = rooms.Count;
                string label = index == 0 ? "Discovery hexagons" : index == 1 ? "Discovery adjacent room" : $"Discovery room {index + 1}";
                var room = new RoomWave { Mark = marker, Bounds = bounds, Mesh = mesh,
                    Renderer = AddMesh(label, mesh, marker.FallDepth > 0 ? fallMaterial : waveMaterial) };
                byMarker.Add(marker, room);
                rooms.Add(room);
            }
            if (rooms.Count == 0) return false;

            foreach (var mark in SceneMarkers<ScanPassage>(gameObject.scene))
            {
                if (!mark.FirstRoom || !mark.SecondRoom || mark.FirstRoom == mark.SecondRoom ||
                    !byMarker.TryGetValue(mark.FirstRoom, out var first) ||
                    !byMarker.TryGetValue(mark.SecondRoom, out var second)) continue;
                ConfigurePassage(mark, first, second);
            }

            foreach (var mark in SceneMarkers<Scannable>(gameObject.scene))
            {
                if (mark.PulseResponse == Scannable.Response.Detour)
                {
                    var room = FindRoom(mark.transform.position);
                    var point = mark.transform.position;
                    float side = ClosestWall(room.Bounds, point);
                    room.Detours.Add(new Vector4(side < 3 ? point.z : point.x, point.y, mark.DetourRadius, side));
                }
                else
                {
                    var target = new Target
                    {
                        Mark = mark,
                        Node = mark.GetComponent<PhaseNode>(),
                        Passage = passages.Find(passage => mark.Passage
                            ? passage.Mark == mark.Passage
                            : passage.Mark.gameObject == mark.gameObject)
                    };
                    if (!target.Node) target.Outline = AddOutline(mark);
                    targets.Add(target);
                }
            }

            foreach (var room in rooms)
            {
                SetWallMasks(room, "_Openings", "_OpeningCount", room.Openings);
                SetWallMasks(room, "_Detours", "_DetourCount", room.Detours);
            }

            foreach (var mark in SceneMarkers<ScanCable>(gameObject.scene)) ConfigureCable(mark);
            if (rooms.Exists(room => room.Mark.ContinuousSurfaces))
            {
                cameraOutlineMaterial = MakeMaterial(3, 3050);
                foreach (var camera in SceneMarkers<SecurityCameraController>(gameObject.scene))
                    cameraZones.Add(camera.UsePulseOutline(this, cameraOutlineMaterial));
            }
            Clear();
            return true;

            Material MakeMaterial(float mode, int queue, CompareFunction depth = CompareFunction.LessEqual)
            {
                var material = new Material(shader) { renderQueue = queue, hideFlags = HideFlags.DontSave };
                material.SetFloat("_Mode", mode);
                material.SetFloat("_DepthTest", (float)depth);
                return material;
            }
        }

        void ConfigurePassage(ScanPassage mark, RoomWave first, RoomWave second)
        {
            Vector3 center = mark.transform.position;
            bool alongX = mark.Axis switch
            {
                ScanPassage.Direction.X => true,
                ScanPassage.Direction.Z => false,
                _ => ClosestWall(first.Bounds, center) < 3
            };
            var passage = new PassageWave { Mark = mark, First = first, Second = second, AlongX = alongX };
            Vector3 entry = passage.Gate(first, second, center), exit = passage.Gate(second, first, center);
            float depth = passage.AlongX ? Mathf.Abs(exit.x - entry.x) : Mathf.Abs(exit.z - entry.z);
            if (depth > .001f && !mark.UseRimHeight)
            {
                Vector3 size = passage.AlongX ? new Vector3(depth, 0, mark.Width) : new Vector3(mark.Width, 0, depth);
                passage.Mesh = BuildHexagons(new Bounds((entry + exit) * .5f, size), floorOnly: true);
                string name = passages.Count == 0 ? "Discovery threshold" : $"Discovery threshold {passages.Count + 1}";
                passage.Renderer = AddMesh(name, passage.Mesh, waveMaterial);
            }
            passages.Add(passage);

            float side = passage.Wall(first, second);
            float across = passage.AlongX ? center.z : center.x;
            if (mark.UseRimHeight) return;
            first.Openings.Add(new Vector4(across, mark.Width * .5f, entry.y + mark.Height, side));
            float otherSide = side % 2 == 0 ? side - 1 : side + 1;
            second.Openings.Add(new Vector4(across, mark.Width * .5f, exit.y + mark.Height, otherSide));
        }

        void SetWallMasks(RoomWave room, string array, string count, List<Vector4> masks)
        {
            if (masks.Count == 0) return;
            if (masks.Count > WallMaskCapacity) Debug.LogWarning($"Discovery pulse supports {WallMaskCapacity} {array} per scan room.", this);
            int length = Mathf.Min(masks.Count, WallMaskCapacity);
            var values = new Vector4[WallMaskCapacity];
            masks.CopyTo(0, values, 0, length);
            room.Properties.SetVectorArray(array, values);
            room.Properties.SetFloat(count, length);
        }

        void ConfigureCable(ScanCable mark)
        {
            var cable = new Cable { Mark = mark };
            if (mark.Segments != null && mark.Segments.Length > 0)
            {
                Vector3 previous = mark.SignalSource ? mark.SignalSource.transform.position : mark.transform.position;
                float distance = 0;
                foreach (var renderer in mark.Segments)
                {
                    if (!renderer) continue;
                    Bounds bounds = renderer.bounds;
                    Vector3 half = bounds.extents.x > bounds.extents.z ? Vector3.right * bounds.extents.x : Vector3.forward * bounds.extents.z;
                    Vector3 start = bounds.center - half, end = bounds.center + half;
                    if (FlatDistance(end, previous) < FlatDistance(start, previous)) (start, end) = (end, start);
                    var segment = AddSegment(renderer, bounds.center);
                    segment.Properties.SetVector("_RouteStart", new Vector4(start.x, 0, start.z, distance));
                    segment.Properties.SetVector("_RouteDirection", (end - start).normalized);
                    distance += Vector3.Distance(start, end);
                    previous = end;
                }
            }
            else if (mark.Points != null && mark.Points.Length >= 2)
            {
                // Use separate draw segments so each room can reveal its part of a cable.
                for (int i = 1; i < mark.Points.Length; i++)
                {
                    Vector3 a = mark.transform.TransformPoint(mark.Points[i - 1]);
                    Vector3 b = mark.transform.TransformPoint(mark.Points[i]);
                    var instance = new GameObject("Discovery cable segment");
                    instance.transform.SetParent(effects.transform, false);
                    var renderer = instance.AddComponent<LineRenderer>();
                    renderer.widthMultiplier = .045f;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.positionCount = 2;
                    renderer.SetPosition(0, a);
                    renderer.SetPosition(1, b);
                    AddSegment(renderer, (a + b) * .5f);
                }
            }
            if (cable.Segments.Count > 0) cables.Add(cable);

            CableSegment AddSegment(Renderer renderer, Vector3 center)
            {
                var segment = new CableSegment
                {
                    Renderer = renderer, OriginalMaterial = renderer.sharedMaterial,
                    OriginallyEnabled = renderer.enabled, Room = FindRoom(center)
                };
                renderer.sharedMaterial = cableMaterial;
                cable.Segments.Add(segment);
                return segment;
            }
        }

        public void Emit(PlayerController player)
        {
            if (rooms.Count == 0) return;
            if (!dark)
            {
                screenMesh = new Mesh { name = "Discovery screen cover" };
                screenMesh.vertices = new[] { new Vector3(-1, -1), new Vector3(1, -1), new Vector3(1, 1), new Vector3(-1, 1) };
                screenMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                dark = AddMesh("Discovery darkening", screenMesh, darkMaterial);
                var camera = player.View.GetComponent<Camera>();
                dark.transform.SetParent(camera.transform, false);
                float depth = camera.nearClipPlane + .08f;
                float halfHeight = Mathf.Tan(camera.fieldOfView * .5f * Mathf.Deg2Rad) * depth * 1.12f;
                dark.transform.localPosition = Vector3.forward * depth;
                dark.transform.localScale = new Vector3(halfHeight * Mathf.Max(3, camera.aspect), halfHeight, 1);
            }

            foreach (var room in rooms) room.Reached = false;
            if (envelopeWave != null) envelopeWave.Reached = false;
            foreach (var passage in passages) passage.Resolved = passage.Crossed = false;
            foreach (var zone in cameraZones) if (zone) zone.ClearPulseOutline();
            Vector3 feet = player.Feet;
            ConfigureRoom(FindRoom(feet), feet, 0);
            started = Time.time;
            foreach (var cable in cables)
            {
                cable.Signaling = cable.Mark && cable.Mark.IsSignaling;
                cable.SignalStarted = cable.Signaling ? started - 2 : started;
            }
            running = true;
            UpdateEffect(0);
        }

        RoomWave FindRoom(Vector3 position)
        {
            var nearest = rooms[0];
            foreach (var room in rooms)
                if (room.Bounds.SqrDistance(position) < nearest.Bounds.SqrDistance(position)) nearest = room;
            return nearest;
        }

        void ConfigureRoom(RoomWave room, Vector3 start, float distance, int entryWall = 0)
        {
            FloorRouteVersion++;
            Vector3 low = room.Bounds.min, high = room.Bounds.max;
            start.x = Mathf.Clamp(start.x, low.x + .025f, high.x - .025f);
            start.z = Mathf.Clamp(start.z, low.z + .025f, high.z - .025f);
            room.Reached = true;
            room.Start = start;
            room.Distance = distance;
            room.EntryWall = entryWall;
            float farthest = Mathf.Max(
                TravelDistance(room, low), TravelDistance(room, high),
                TravelDistance(room, new Vector3(low.x, 0, high.z)),
                TravelDistance(room, new Vector3(high.x, 0, low.z)));
            float wallTop = farthest + room.Bounds.size.y * .3f;
            float ceilingFinish = wallTop + room.Bounds.size.y * 1.65f;
            room.End = ceilingFinish + WaveTrail;
            var properties = room.Properties;
            SetRoute(properties, room);
            properties.SetVector("_RoomMin", low);
            properties.SetVector("_RoomMax", high);
            properties.SetVector("_SurfaceHeights", new Vector4(low.y + FloorOffset, high.y - CeilingOffset, 0, 0));
            properties.SetFloat("_FallEntryWall", entryWall);
            properties.SetVector("_CeilingTiming", new Vector4(wallTop, ceilingFinish, farthest, 0));
            if (room.Mark.ContinuousSurfaces)
            {
                properties.SetVector("_SurfaceSweep", new Vector4(1, room.Mark.FloorSteps,
                    room.Mark.FloorRise, room.Mark.FallDepth));
                var heights = room.Mark.WallHeights;
                var ceilingEdges = Vector4.zero;
                for (int side = 0; side < 4; side++)
                    ceilingEdges[side] = heights[side] == 0 || heights[side] >= high.y - low.y - CeilingOffset ? 1 : 0;
                properties.SetVector("_CeilingEdges", ceilingEdges);
                room.End = farthest + 2 * (room.Bounds.size.y + room.Bounds.size.magnitude) + WaveTrail;
            }
            room.Renderer.SetPropertyBlock(properties);
        }

        void TryStartEnvelope(float radius)
        {
            if (envelopeWave == null || envelopeWave.Reached) return;
            Bounds bounds = envelopeWave.Bounds;
            float firstArrival = float.PositiveInfinity;
            Vector3 entry = default;
            foreach (var room in rooms)
            {
                if (!room.Reached || room.Mark.CeilingWallSide == 0) continue;
                bool west = room.Mark.CeilingWallSide < 0;
                var join = new Vector3(west ? room.Bounds.min.x : room.Bounds.max.x,
                    bounds.min.y, room.Start.z);
                float arrival = TravelDistance(room, join);
                if (arrival >= firstArrival) continue;
                firstArrival = arrival;
                entry = join;
            }
            if (firstArrival <= radius) ConfigureRoom(envelopeWave, entry, firstArrival);
        }

        static float ClosestWall(Bounds bounds, Vector3 point)
        {
            float left = Mathf.Abs(point.x - bounds.min.x), right = Mathf.Abs(bounds.max.x - point.x);
            float near = Mathf.Abs(point.z - bounds.min.z), far = Mathf.Abs(bounds.max.z - point.z);
            if (Mathf.Min(left, right) < Mathf.Min(near, far)) return left < right ? 1 : 2;
            return near < far ? 3 : 4;
        }

        static void SetRoute(MaterialPropertyBlock properties, RoomWave room)
        {
            properties.SetVector(WaveStart, new Vector4(room.Start.x, room.Start.y, room.Start.z, room.Distance));
        }

        static float TreadHeight(RoomWave room, float z)
        {
            int steps = room.Mark.FloorSteps;
            if (!room.Mark.ContinuousSurfaces || steps <= 1) return room.Bounds.min.y;
            int step = Mathf.Clamp(Mathf.FloorToInt((z - room.Bounds.min.z) / room.Bounds.size.z * steps), 0, steps - 1);
            return room.Bounds.min.y + (step + 1) * room.Mark.FloorRise;
        }

        static float TravelDistance(RoomWave room, Vector3 target)
        {
            Vector3 start = room.Start;
            if (room.Mark.FallDepth > 0)
            {
                float floor = room.Bounds.min.y + FloorOffset;
                float vertical = Mathf.Max(0, start.y - floor) + Mathf.Max(0, target.y - floor);
                var horizontal = new Vector2(Mathf.Abs(start.x - target.x), Mathf.Abs(start.z - target.z));
                if (room.EntryWall == 0) return room.Distance + horizontal.magnitude + vertical;
                if (room.EntryWall <= 2)
                    horizontal.x = (room.EntryWall == 1 ? target.x - room.Bounds.min.x : room.Bounds.max.x - target.x) + vertical;
                else
                    horizontal.y = (room.EntryWall == 3 ? target.z - room.Bounds.min.z : room.Bounds.max.z - target.z) + vertical;
                return room.Distance + horizontal.magnitude;
            }
            if (room.Mark.ContinuousSurfaces && room.Mark.FloorSteps > 1)
            {
                float unfolded = Mathf.Abs(start.z - target.z) + Mathf.Abs(TreadHeight(room, start.z) - TreadHeight(room, target.z));
                return room.Distance + new Vector2(start.x - target.x, unfolded).magnitude;
            }
            return room.Distance + FlatDistance(start, target);
        }

        public void Clear()
        {
            running = false;
            if (envelopeWave != null && envelopeWave.Renderer) envelopeWave.Renderer.enabled = false;
            foreach (var room in rooms) if (room.Renderer) room.Renderer.enabled = false;
            foreach (var passage in passages) if (passage.Renderer) passage.Renderer.enabled = false;
            if (dark) dark.enabled = false;
            foreach (var zone in cameraZones) if (zone) zone.ClearPulseOutline();
            foreach (var target in targets)
            {
                if (target.Node) target.Node.SetPulseVisibility(0);
                if (target.Outline) target.Outline.enabled = false;
            }
            foreach (var cable in cables)
                foreach (var segment in cable.Segments)
                    if (segment.Renderer) segment.Renderer.enabled = false;
        }

        void LateUpdate()
        {
            if (running) UpdateEffect(Time.time - started);
        }

        bool TryCrossPassage(float radius)
        {
            PassageWave next = null;
            RoomWave from = null, to = null;
            Vector3 entry = Vector3.zero;
            float arrival = float.PositiveInfinity;
            foreach (var passage in passages)
            {
                if (passage.Resolved || !passage.Mark || passage.First.Reached == passage.Second.Reached) continue;
                var source = passage.First.Reached ? passage.First : passage.Second;
                var destination = passage.First.Reached ? passage.Second : passage.First;
                Vector3 gate = passage.Gate(source, destination, source.Start);
                float distance = TravelDistance(source, gate);
                if (distance > radius || distance >= arrival) continue;
                next = passage;
                from = source;
                to = destination;
                entry = gate;
                arrival = distance;
            }
            if (next == null) return false;

            next.Resolved = true;
            if (!next.Mark.isActiveAndEnabled || !next.Mark.IsOpen) return true;
            Vector3 exit = next.Gate(to, from, entry);
            float span = to.Mark.ContinuousSurfaces ? Vector3.Distance(entry, exit) : FlatDistance(entry, exit);
            ConfigureRoom(to, exit, arrival + span, next.Wall(to, from));
            next.Crossed = true;
            next.End = to.End;
            if (next.Renderer)
            {
                SetRoute(next.Properties, from);
                next.Renderer.SetPropertyBlock(next.Properties);
            }
            return true;
        }

        void UpdateEffect(float age)
        {
            float radius = age * WaveSpeed;
            while (TryCrossPassage(radius)) { }
            TryStartEnvelope(radius);

            bool waveActive = false;
            foreach (var room in rooms)
            {
                bool visibleWave = room.Reached && radius < room.End;
                room.Renderer.enabled = visibleWave;
                waveActive |= visibleWave;
            }
            if (envelopeWave != null)
            {
                bool visibleWave = envelopeWave.Reached && radius < envelopeWave.End;
                envelopeWave.Renderer.enabled = visibleWave;
                waveActive |= visibleWave;
            }
            foreach (var passage in passages)
                if (passage.Renderer) passage.Renderer.enabled = passage.Crossed && radius < passage.End;

            if (!waveActive && age >= Mathf.Max(DarkeningSeconds, HighlightSeconds))
            {
                Clear();
                return;
            }

            waveMaterial.SetFloat(Radius, radius);
            waveMaterial.SetColor(Tint, Cyan);
            if (fallMaterial) fallMaterial.SetFloat(Radius, radius);
            dark.enabled = age < DarkeningSeconds;
            darkMaterial.SetColor(Tint, new Color(.004f, .012f, .018f, .62f * Fade(age, DarkeningSeconds)));

            float visible = Fade(age, HighlightSeconds);
            if (cameraOutlineMaterial)
            {
                cameraOutlineMaterial.SetFloat(Radius, radius);
                cameraOutlineMaterial.SetColor(Tint, new Color(.2f, .85f, 1, .9f * visible));
            }
            foreach (var zone in cameraZones) if (zone) zone.UpdatePulseOutline(radius, visible);
            outlineMaterial.SetColor(Tint, WithAlpha(Cyan, .9f * visible));
            foreach (var target in targets)
            {
                if (!target.Mark) continue;
                Vector3 position = target.Mark.transform.position;
                var passage = target.Passage;
                bool reached = target.Mark.isActiveAndEnabled && (passage == null
                    ? Reached(FindRoom(position), position, radius)
                    : Reached(passage.First, position, radius) || Reached(passage.Second, position, radius));
                if (target.Node) target.Node.SetPulseVisibility(reached ? visible : 0);
                if (target.Outline) target.Outline.enabled = reached && visible > 0;
            }
            foreach (var cable in cables) UpdateCable(cable, radius, visible);
        }

        static bool Reached(RoomWave room, Vector3 position, float radius) =>
            room.Reached && radius >= TravelDistance(room, position);

        internal float FloorArrivalDistance(Vector3 position)
        {
            var room = FindRoom(position);
            return room.Reached ? TravelDistance(room, position) : 1e5f;
        }

        void UpdateCable(Cable cable, float radius, float visible)
        {
            bool enabled = cable.Mark && cable.Mark.isActiveAndEnabled && visible > 0;
            bool signaling = enabled && cable.Mark.IsSignaling;
            if (signaling && !cable.Signaling) cable.SignalStarted = Time.time;
            cable.Signaling = signaling;
            bool packet = cable.Mark && cable.Mark.Segments != null && cable.Mark.Segments.Length > 0;
            foreach (var segment in cable.Segments)
            {
                if (!segment.Renderer) continue;
                segment.Renderer.enabled = enabled && segment.Room.Reached;
                if (!segment.Renderer.enabled) continue;
                SetRoute(segment.Properties, segment.Room);
                segment.Properties.SetFloat(Radius, radius);
                segment.Properties.SetColor(Tint, WithAlpha(signaling ? Signal : Link, visible));
                segment.Properties.SetFloat(SignalAge, packet && signaling ? Time.time - cable.SignalStarted : -1);
                segment.Renderer.SetPropertyBlock(segment.Properties);
            }
        }

        Mesh BuildHexagons(Bounds room, ScanRoom marker = null, bool floorOnly = false, bool wallsAndCeilingOnly = false)
        {
            const float hexRadius = .31f, outerRadius = hexRadius - .012f, inset = .05f;
            float dx = hexRadius * 1.5f, dz = hexRadius * Mathf.Sqrt(3);
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var hexCenters = new List<Vector4>();
            var indices = new List<int>();
            Vector3 low = room.min, high = room.max, size = room.size;
            if (!wallsAndCeilingOnly)
            {
                int steps = marker ? Mathf.Max(1, marker.FloorSteps) : 1;
                float stepDepth = size.z / steps;
                for (int step = 0; step < steps; step++)
                {
                    var corner = low + Vector3.forward * (step * stepDepth) +
                        Vector3.up * (FloorOffset + (steps > 1 ? (step + 1) * marker.FloorRise : 0));
                    AddSurface(corner, Vector3.right, Vector3.forward, size.x, stepDepth, 0);
                    if (steps > 1 && marker.ContinuousSurfaces)
                        AddSurface(corner - Vector3.up * marker.FloorRise - Vector3.forward * .026f,
                            Vector3.right, Vector3.up, size.x, marker.FloorRise, 6);
                }
            }
            if (!floorOnly)
            {
                float bottom = low.y + FloorOffset, wallHeight = size.y - FloorOffset - CeilingOffset;
                AddWall(new Vector3(low.x, bottom, low.z), Vector3.forward, size.z, 1);
                AddWall(new Vector3(high.x, bottom, low.z), Vector3.forward, size.z, 2);
                AddWall(new Vector3(low.x, bottom, low.z), Vector3.right, size.x, 3);
                AddWall(new Vector3(low.x, bottom, high.z), Vector3.right, size.x, 4);
                if (!marker || marker.DrawCeiling)
                    AddSurface(new Vector3(low.x, high.y - CeilingOffset, low.z), Vector3.right, Vector3.forward, size.x, size.z, 5);

                void AddWall(Vector3 corner, Vector3 across, float width, int side)
                {
                    float requested = marker ? marker.WallHeights[side - 1] : 0;
                    if (requested < 0) return;
                    float height = requested > 0 ? Mathf.Min(wallHeight, requested - FloorOffset) : wallHeight;
                    if (height > 0) AddSurface(corner, across, Vector3.up, width, height, side);
                }
            }
            var mesh = new Mesh { name = "Discovery room grid", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, hexCenters);
            mesh.SetTriangles(indices, 0);
            return mesh;

            void AddSurface(Vector3 corner, Vector3 across, Vector3 up, float width, float height, int surface)
            {
                if (marker && marker.FallDepth > 0)
                {
                    int first = vertices.Count;
                    vertices.Add(corner);
                    vertices.Add(corner + across * width);
                    vertices.Add(corner + across * width + up * height);
                    vertices.Add(corner + up * height);
                    for (int i = 0; i < 4; i++)
                    {
                        uv.Add(new Vector2(0, surface));
                        hexCenters.Add(Vector4.zero);
                    }
                    indices.Add(first); indices.Add(first + 1); indices.Add(first + 2);
                    indices.Add(first); indices.Add(first + 2); indices.Add(first + 3);
                    return;
                }
                int columns = Mathf.FloorToInt(width / dx), rows = Mathf.FloorToInt(height / dz);
                for (int x = 0; x <= columns; x++)
                for (int y = 0; y <= rows; y++)
                {
                    var center = new Vector2(dx * x, dz * (y + .5f * (x & 1)));
                    Vector3 centerPosition = corner + across * center.x + up * center.y;
                    var hexCenter = new Vector4(centerPosition.x, centerPosition.y, centerPosition.z, outerRadius);
                    int first = vertices.Count;
                    for (int side = 0; side < 6; side++)
                    {
                        float angle = side * Mathf.PI / 3;
                        var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                        AddVertex(center + direction * outerRadius, 0);
                        AddVertex(center + direction * (outerRadius - inset), 1);
                        hexCenters.Add(hexCenter);
                        hexCenters.Add(hexCenter);
                        int a = first + 2 * side, b = first + 2 * ((side + 1) % 6);
                        indices.Add(a); indices.Add(b); indices.Add(a + 1);
                        indices.Add(a + 1); indices.Add(b); indices.Add(b + 1);
                    }
                }

                void AddVertex(Vector2 local, float edge)
                {
                    vertices.Add(corner + across * Mathf.Clamp(local.x, 0, width) + up * Mathf.Clamp(local.y, 0, height));
                    uv.Add(new Vector2(edge, surface));
                }
            }
        }


        MeshRenderer AddMesh(string objectName, Mesh mesh, Material material)
        {
            var instance = new GameObject(objectName);
            instance.transform.SetParent(effects.transform, false);
            instance.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = instance.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.enabled = false;
            return renderer;
        }

        LineRenderer AddOutline(Scannable mark)
        {
            var points = mark.Outline;
            bool loop = points != null && points.Length >= 2;
            if (!loop)
            {
                var renderer = mark.GetComponentInChildren<Renderer>();
                if (!renderer) return null;
                Bounds bounds = renderer.bounds;
                Vector3 min = bounds.min - Vector3.one * .025f, max = bounds.max + Vector3.one * .025f;
                var corners = new[]
                {
                    min, new Vector3(max.x, min.y, min.z), new Vector3(max.x, min.y, max.z), new Vector3(min.x, min.y, max.z),
                    new Vector3(min.x, max.y, min.z), new Vector3(max.x, max.y, min.z), max, new Vector3(min.x, max.y, max.z)
                };
                var path = new[] { 0, 1, 2, 3, 0, 4, 5, 6, 7, 4, 5, 1, 2, 6, 7, 3 };
                points = new Vector3[path.Length];
                for (int i = 0; i < path.Length; i++) points[i] = mark.transform.InverseTransformPoint(corners[path[i]]);
            }
            var instance = new GameObject("Scanned " + mark.name);
            instance.transform.SetParent(mark.transform, false);
            var line = instance.AddComponent<LineRenderer>();
            line.sharedMaterial = outlineMaterial;
            line.useWorldSpace = false;
            line.loop = loop;
            line.positionCount = points.Length;
            line.SetPositions(points);
            line.widthMultiplier = .028f;
            line.numCornerVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            return line;
        }

        static float Fade(float age, float duration) =>
            Mathf.Clamp01((duration - age) / Mathf.Max(.001f, Mathf.Min(.28f, duration)));

        static float FlatDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
        static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        void OnDisable() => Clear();

        void OnDestroy()
        {
            if (dark) Destroy(dark.gameObject);
            if (effects) Destroy(effects);
            foreach (var target in targets) if (target.Outline) Destroy(target.Outline.gameObject);
            foreach (var room in rooms) Destroy(room.Mesh);
            if (envelopeWave != null) Destroy(envelopeWave.Mesh);
            foreach (var passage in passages) if (passage.Mesh) Destroy(passage.Mesh);
            foreach (var cable in cables)
                foreach (var segment in cable.Segments)
                {
                    if (!segment.Renderer) continue;
                    segment.Renderer.SetPropertyBlock(null);
                    segment.Renderer.sharedMaterial = segment.OriginalMaterial;
                    segment.Renderer.enabled = segment.OriginallyEnabled;
                }
            Destroy(screenMesh);
            Destroy(darkMaterial);
            Destroy(waveMaterial);
            Destroy(fallMaterial);
            Destroy(outlineMaterial);
            Destroy(cableMaterial);
            Destroy(cameraOutlineMaterial);
        }
    }
}
