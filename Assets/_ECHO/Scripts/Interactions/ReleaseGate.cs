using UnityEngine;
namespace EchoGame
{
    public sealed class ReleaseGate : MonoBehaviour, IRecordedInteractable, ICycleResettable
    {
        public string StableId = "L06_Release";
        public Level06Controller Level;
        public GeometryMechanism Gate;
        public string RecordingId => StableId;
        public InteractionKind RecordingKind => InteractionKind.Press;
        public string Prompt => "";
        public bool CanInteract => Level && Level.Cycles.Game.State == GameState.Playing;
        public bool Released { get; private set; }
        public void Interact() => Release();
        public void Release()
        {
            if (!CanInteract || Released) return;
            Released = true; Gate.SetCommand(true);
            // Moving a static retention collider does not wake a body restored asleep.
            Level.Ball.Body.WakeUp();
        }
        public void ResetCycle() { Released = false; Gate.ResetMechanism(); }
    }
}
