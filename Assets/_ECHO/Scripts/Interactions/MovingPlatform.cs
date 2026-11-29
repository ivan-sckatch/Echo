using UnityEngine;
namespace EchoGame
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class MovingPlatform : MonoBehaviour, ICycleResettable
    {
        public Vector3 StartPosition, EndPosition;
        public float Speed = 2, BoardingSeconds = 4;
        public PlayerController Player;
        public bool AtTarget => Vector3.Distance(transform.position, EndPosition) < .03f;
        public float Progress { get; private set; }
        public bool Command { get; private set; }
        Rigidbody body; BoxCollider deck; float waiting;
        void Ensure() { if (!body) body = GetComponent<Rigidbody>(); if (!deck) deck = GetComponent<BoxCollider>(); }
        public void Tick(bool signal, float dt)
        {
            Ensure(); Command = signal;
            waiting = signal ? waiting + dt : 0;
            float next = Mathf.MoveTowards(Progress, signal && waiting >= BoardingSeconds ? 1 : 0,
                dt * Speed / Mathf.Max(.01f, Vector3.Distance(StartPosition, EndPosition)));
            Vector3 destination = Vector3.Lerp(StartPosition, EndPosition, next);
            Vector3 delta = destination - body.position;
            var bounds = deck.bounds;
            var feet = Player.Feet;
            bool riding = Mathf.Abs(feet.x - bounds.center.x) < bounds.extents.x + .15f &&
                Mathf.Abs(feet.z - bounds.center.z) < bounds.extents.z + .15f &&
                feet.y >= bounds.max.y - .15f && feet.y <= bounds.max.y + .3f;
            body.MovePosition(destination); Progress = next;
            if (riding) Player.GetComponent<CharacterController>().Move(delta);
        }
        public void ResetCycle()
        {
            Ensure(); Progress = waiting = 0; Command = false;
            body.position = StartPosition; transform.position = StartPosition;
        }
    }
}
