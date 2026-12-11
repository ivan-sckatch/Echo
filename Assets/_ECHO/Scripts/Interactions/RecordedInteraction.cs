using UnityEngine;
namespace EchoGame
{
    public enum InteractionKind { Press, Grab, Drop }
    [System.Serializable] public struct RecordedInteraction
    {
        public float Time;
        public string TargetId;
        public InteractionKind Kind;
        public Vector3 Direction;
        public bool IncludeAtEnd;
        public RecordedInteraction(float time, string id, InteractionKind kind = InteractionKind.Press, Vector3 direction = default, bool includeAtEnd = false)
        { Time = time; TargetId = id; Kind = kind; Direction = direction; IncludeAtEnd = includeAtEnd; }
    }
    public static class InteractionAccess
    {
        public static IInteractable Trace(Vector3 origin, Vector3 direction, float range, int mask)
        {
            Physics.SyncTransforms();
            return Physics.Raycast(origin, direction, out var hit, range, mask, QueryTriggerInteraction.Ignore)
                ? hit.collider.GetComponentInParent<IInteractable>() : null;
        }
    }
}
