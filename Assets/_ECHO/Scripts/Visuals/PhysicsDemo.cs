using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoGame
{
    // Standalone editor demonstration. No campaign services or persistent state.
    public sealed class PhysicsDemo : MonoBehaviour
    {
        public Rigidbody[] Bodies;
        public PhysicsDemoTrigger Trigger;
        public PlayerController Player;
        public Transform Spawn;
        public DoorController Door;
        public bool ShowColliders;
        public bool ControlsEnabled = true;
        public Rigidbody HeldBody { get; private set; }
        bool focused = true;
        Vector3[] positions;
        Quaternion[] rotations;
        readonly List<LineRenderer> outlines = new List<LineRenderer>();
        Material lineMaterial;

        void Awake() { CaptureInitialState(); CreateOutlines(); }
        void Start() { SetFocus(true); }

        void SetFocus(bool value)
        {
            focused = value; Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !value;
        }

        public void CaptureInitialState()
        {
            positions = new Vector3[Bodies.Length];
            rotations = new Quaternion[Bodies.Length];
            for (int i = 0; i < Bodies.Length; i++)
            { positions[i] = Bodies[i].position; rotations[i] = Bodies[i].rotation; }
        }

        public void ResetDemo()
        {
            HeldBody = null;
            if (positions == null) CaptureInitialState();
            for (int i = 0; i < Bodies.Length; i++)
            {
                var body = Bodies[i];
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.position = positions[i];
                body.rotation = rotations[i];
                body.WakeUp();
            }
            Physics.SyncTransforms();
            Trigger.ResetIndicator();
            Door.ResetMechanism();
            Player.Teleport(Spawn);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !ControlsEnabled) return;
            if (keyboard.escapeKey.wasPressedThisFrame) SetFocus(!focused);
            if (keyboard.rKey.wasPressedThisFrame) ResetDemo();
            if (keyboard.cKey.wasPressedThisFrame) ShowColliders = !ShowColliders;
            if (!focused) return;
            Player.Look(); Player.Simulate(Time.deltaTime);
            if (keyboard.eKey.wasPressedThisFrame) Interact();
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                if (HeldBody) { var body = HeldBody; HeldBody = null; Impulse(body, Player.View.forward, body.worldCenterOfMass); }
                else if (Trace(out var hit) && hit.rigidbody) Impulse(hit.rigidbody, Player.View.forward, hit.point);
            }
            Door.Tick(Time.deltaTime, Player.Feet);
        }

        bool Trace(out RaycastHit hit, bool interactions = false)
        {
            hit = default; float nearest = float.PositiveInfinity;
            foreach (var candidate in Physics.RaycastAll(Player.View.position, Player.View.forward, 3.5f, ~0, QueryTriggerInteraction.Collide))
            {
                if (candidate.collider.transform.IsChildOf(Player.transform)) continue;
                if (candidate.collider.isTrigger && (!interactions || candidate.collider.GetComponentInParent<DoorController>() != Door)) continue;
                if (candidate.distance < nearest) { hit = candidate; nearest = candidate.distance; }
            }
            return hit.collider;
        }

        public void Interact()
        {
            if (HeldBody) { HeldBody = null; return; }
            if (!Trace(out var hit, true)) return;
            if (hit.collider.GetComponentInParent<DoorController>() == Door) { Door.SetCommand(!Door.Command); return; }
            TryHold(hit.rigidbody);
        }

        public bool TryHold(Rigidbody body)
        {
            // Hinged platforms and heavy cargo remain on their supports.
            if (!body || body.isKinematic || body.mass > 20 || body.GetComponent<Joint>()) return false;
            HeldBody = body; body.WakeUp(); return true;
        }

        public void Impulse(Rigidbody body, Vector3 direction, Vector3 point)
        { if (body && !body.isKinematic) body.AddForceAtPosition(direction.normalized * 14, point, ForceMode.Impulse); }

        void FixedUpdate()
        {
            if (!HeldBody) return;
            Vector3 delta = Player.View.position + Player.View.forward * 2.1f - HeldBody.worldCenterOfMass;
            if (!focused || delta.magnitude > 4) { HeldBody = null; return; }
            HeldBody.AddForce(Vector3.ClampMagnitude(delta * 35 - HeldBody.linearVelocity * 9, 65), ForceMode.Acceleration);
        }

        void LateUpdate()
        {
            foreach (var outline in outlines) outline.enabled = ShowColliders;
        }

        void CreateOutlines()
        {
            lineMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            foreach (var collider in GetComponentsInChildren<Collider>())
            {
                Color color = collider.isTrigger ? new Color(1, .65f, .12f) : new Color(.15f, 1, .85f);
                if (collider is BoxCollider box)
                {
                    var c = box.center; var h = box.size * .5f;
                    var points = new Vector3[8];
                    for (int i = 0; i < 8; i++) points[i] = c + Vector3.Scale(h,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    for (int i = 0; i < 8; i++)
                    for (int bit = 1; bit <= 4; bit *= 2)
                        if ((i & bit) == 0) Line(collider.transform, new[] { points[i], points[i | bit] }, color, false);
                }
                else if (collider is SphereCollider sphere)
                {
                    for (int axis = 0; axis < 3; axis++)
                    {
                        var points = new Vector3[48];
                        for (int i = 0; i < points.Length; i++)
                        {
                            float angle = 2 * Mathf.PI * i / points.Length;
                            float a = Mathf.Cos(angle) * sphere.radius, b = Mathf.Sin(angle) * sphere.radius;
                            points[i] = sphere.center + (axis == 0 ? new Vector3(0, a, b) :
                                axis == 1 ? new Vector3(a, 0, b) : new Vector3(a, b, 0));
                        }
                        Line(collider.transform, points, color, true);
                    }
                }
                else if (collider is MeshCollider meshCollider && meshCollider.sharedMesh)
                {
                    var mesh = meshCollider.sharedMesh; var vertices = mesh.vertices; var triangles = mesh.triangles;
                    var edges = new HashSet<ulong>();
                    for (int i = 0; i < triangles.Length; i += 3)
                    for (int j = 0; j < 3; j++)
                    {
                        int a = triangles[i + j], b = triangles[i + (j + 1) % 3];
                        ulong key = ((ulong)Mathf.Min(a, b) << 32) | (uint)Mathf.Max(a, b);
                        if (edges.Add(key)) Line(collider.transform, new[] { vertices[a], vertices[b] }, color, false);
                    }
                }
            }
        }

        void Line(Transform parent, Vector3[] points, Color color, bool loop)
        {
            var go = new GameObject("Collider outline"); go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = lineMaterial; line.useWorldSpace = false;
            var properties = new MaterialPropertyBlock(); properties.SetColor("_BaseColor", color);
            line.SetPropertyBlock(properties);
            line.startColor = line.endColor = color;
            line.startWidth = line.endWidth = .018f;
            line.loop = loop; line.positionCount = points.Length; line.SetPositions(points);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false; outlines.Add(line);
            line.enabled = ShowColliders;
        }

        void OnDestroy()
        {
            if (lineMaterial) Destroy(lineMaterial);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
    }
}
