namespace EchoGame
{
    // Reset before Echoes.Evaluate(0); references are serialized, never searched each frame.
    public interface ICycleResettable { void ResetCycle(); }
    public interface IRecordedInteractable : IInteractable
    {
        string RecordingId { get; }
        InteractionKind RecordingKind { get; }
    }
}
