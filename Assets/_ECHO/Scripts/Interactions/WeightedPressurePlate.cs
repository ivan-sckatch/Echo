using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
namespace EchoGame
{
    public sealed class WeightedPressurePlate : MonoBehaviour, ICycleResettable
    {
        [Min(.01f)] public float MinimumMass = 4;
        public Vector3 HalfExtents = new Vector3(1, .35f, 1);
        public LayerMask MassMask = ~0;
        public Renderer Face;
        public Material IdleMaterial, ActiveMaterial;
        public UnityEvent<bool> ActiveChanged = new UnityEvent<bool>();
        public bool IsActive { get; private set; }
        public float TotalMass { get; private set; }
        readonly HashSet<Rigidbody> bodies = new HashSet<Rigidbody>();
        public void Evaluate()
        {
            bodies.Clear(); TotalMass = 0;
            // A per-step overlap avoids stale trigger entries after teleports or destruction.
            foreach (var hit in Physics.OverlapBox(transform.position + transform.up * HalfExtents.y,
                HalfExtents, transform.rotation, MassMask, QueryTriggerInteraction.Ignore))
            {
                var body = hit.attachedRigidbody;
                if (!body || body.isKinematic || !body.useGravity) continue;
                if (hit.bounds.min.y > transform.position.y + .18f) continue;
                if (bodies.Add(body)) TotalMass += body.mass;
            }
            SetActive(TotalMass >= MinimumMass);
        }
        void SetActive(bool value)
        {
            if (Face) Face.sharedMaterial = value ? ActiveMaterial : IdleMaterial;
            if (value == IsActive) return;
            IsActive = value; ActiveChanged.Invoke(value);
        }
        public void ResetCycle() { bodies.Clear(); TotalMass = 0; SetActive(false); }
    }
}
