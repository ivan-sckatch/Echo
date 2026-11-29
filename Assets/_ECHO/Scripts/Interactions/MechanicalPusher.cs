using System.Collections.Generic;
using UnityEngine;
namespace EchoGame
{
    public sealed class MechanicalPusher : MonoBehaviour, ICycleResettable
    {
        public Vector3 HalfExtents = new Vector3(.8f, .7f, .5f);
        public Vector3 LocalDirection = Vector3.forward;
        [Min(0)] public float Impulse = 15;
        public bool Automatic = true;
        public Renderer Face;
        public Material ReadyMaterial, FiredMaterial;
        public int FireCount { get; private set; }
        readonly HashSet<Rigidbody> fired = new HashSet<Rigidbody>();
        public void Tick(bool signal)
        {
            if (!Automatic && !signal) return;
            foreach (var hit in Physics.OverlapBox(transform.position, HalfExtents, transform.rotation, ~0, QueryTriggerInteraction.Ignore))
            {
                var body = hit.attachedRigidbody;
                if (!body || body.isKinematic || !body.GetComponent<PhysicsResettable>() || !fired.Add(body)) continue;
                body.AddForce(transform.TransformDirection(LocalDirection).normalized * Impulse, ForceMode.Impulse);
                FireCount++; if (Face) Face.sharedMaterial = FiredMaterial;
            }
        }
        public void ResetCycle() { fired.Clear(); FireCount = 0; if (Face) Face.sharedMaterial = ReadyMaterial; }
    }
}
