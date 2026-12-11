using UnityEngine;
namespace EchoGame
{
    public sealed class PhysicsChainRecovery : MonoBehaviour, IRecordedInteractable
    {
        public Level06Controller Level;
        public string RecordingId => "L06_RecoverChain";
        public InteractionKind RecordingKind => InteractionKind.Press;
        public string Prompt => "";
        public bool CanInteract => Level && Level.Cycles.Game.State == GameState.Playing;
        public void Interact() { if (CanInteract) Level.RecoverChain(); }
    }
}
