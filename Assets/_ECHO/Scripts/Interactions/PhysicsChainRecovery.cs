using UnityEngine;
namespace EchoGame
{
    public sealed class PhysicsChainRecovery : MonoBehaviour, IInteractable
    {
        public Level06Controller Level;
        public string Prompt => "";
        public bool CanInteract => Level && Level.Cycles.Game.State == GameState.Playing;
        public void Interact() { if (CanInteract) Level.RecoverChain(); }
    }
}
