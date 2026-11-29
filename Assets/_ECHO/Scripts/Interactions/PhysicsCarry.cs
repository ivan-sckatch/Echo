using UnityEngine;
namespace EchoGame
{
    [RequireComponent(typeof(Rigidbody), typeof(PhysicsResettable))]
    public sealed class PhysicsCarry : MonoBehaviour, IRecordedInteractable
    {
        public TimeCycleManager Cycles;
        public string StableId = "L06_Cube";
        [Min(1)] public float HoldDistance = 2;
        [Min(1)] public float FollowSpeed = 8;
        public int HolderId { get; private set; } = -1;
        public bool IsHeld => HolderId >= 0;
        public bool IsHeldByPlayer => HolderId == 0;
        public string RecordingId => StableId;
        public InteractionKind RecordingKind => IsHeldByPlayer ? InteractionKind.Grab : InteractionKind.Drop;
        public Vector3 PlayerTarget => Cycles.Player.View.position + Cycles.Player.View.forward * HoldDistance;
        public string Prompt => "";
        public bool CanInteract => Cycles && Cycles.Game.State == GameState.Playing && HolderId <= 0 &&
            (!Cycles.PhysicsPuzzle || Cycles.PhysicsPuzzle.ActiveCheckpoint == 0);
        Rigidbody body;
        EchoPlayback echoHolder;
        void Awake() => body = GetComponent<Rigidbody>();
        void Ensure() { if (!body) body = GetComponent<Rigidbody>(); }
        public void Interact() { if (!CanInteract) return; if (IsHeldByPlayer) Drop(); else Grab(null); }
        public bool Grab(EchoPlayback echo)
        {
            if (IsHeld || !Cycles || Cycles.Game.State != GameState.Playing) return false;
            if (Cycles.PhysicsPuzzle && Cycles.PhysicsPuzzle.ActiveCheckpoint != 0) return false;
            if (echo && !echo.IsActive) return false;
            Ensure(); echoHolder = echo; HolderId = echo ? echo.Id : 0;
            body.useGravity = false; body.WakeUp(); return true;
        }
        public bool Release(EchoPlayback echo)
        {
            if (!IsHeld || HolderId != (echo ? echo.Id : 0)) return false;
            Drop(); return true;
        }
        public void Drop() { Ensure(); HolderId = -1; echoHolder = null; body.useGravity = true; body.WakeUp(); }
        public void Tick()
        {
            if (!IsHeld) return;
            Vector3 target, origin;
            if (HolderId == 0) { target = PlayerTarget; origin = Cycles.Player.View.position; }
            else
            {
                if (!echoHolder || !echoHolder.IsActive || echoHolder.CurrentFrame.HeldObjectId != StableId ||
                    Cycles.PhysicsPuzzle && !Cycles.PhysicsPuzzle.IsRouteValid(echoHolder)) { Drop(); return; }
                target = echoHolder.CurrentFrame.CarryTarget;
                origin = echoHolder.Feet + Vector3.up * 1.65f;
            }
            // Both participants drive the same dynamic body; collisions still constrain its motion.
            body.linearVelocity = Vector3.ClampMagnitude((target - body.position) * FollowSpeed, FollowSpeed);
            body.angularVelocity = Vector3.zero;
            if (Vector3.Distance(body.position, origin) > HoldDistance + 2) Drop();
        }
    }
}
