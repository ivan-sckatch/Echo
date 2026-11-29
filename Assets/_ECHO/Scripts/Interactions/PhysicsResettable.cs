using UnityEngine;
namespace EchoGame
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PhysicsResettable : MonoBehaviour, ICycleResettable
    {
        public float RecoveryHeight = -5;
        public Rigidbody Body { get; private set; }
        Vector3 position; Quaternion rotation;
        bool initialized, gravity, kinematic, collisions;
        RigidbodyConstraints constraints;
        void Awake() => Initialize();
        public void Initialize()
        {
            if (initialized) return;
            Body = GetComponent<Rigidbody>(); position = transform.position; rotation = transform.rotation;
            gravity = Body.useGravity; kinematic = Body.isKinematic; constraints = Body.constraints;
            collisions = Body.detectCollisions; initialized = true;
        }
        public void ResetCycle()
        {
            Initialize();
            Body.isKinematic = false; Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero;
            Body.position = position; Body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            Body.useGravity = gravity; Body.constraints = constraints; Body.detectCollisions = collisions;
            Body.isKinematic = kinematic; Body.Sleep();
        }
    }
}
