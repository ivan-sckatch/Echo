using UnityEngine;

namespace EchoGame
{
    // CharacterController contacts do not push rigidbodies automatically.
    public sealed class PhysicsDemoPush : MonoBehaviour
    {
        public PhysicsDemo Demo;
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var body = hit.rigidbody;
            if (!body || body.isKinematic || body == Demo.HeldBody || hit.moveDirection.y < -.3f) return;
            var horizontal = new Vector3(hit.moveDirection.x, 0, hit.moveDirection.z);
            body.AddForceAtPosition(horizontal * 35, hit.point, ForceMode.Force);
        }
    }
}
