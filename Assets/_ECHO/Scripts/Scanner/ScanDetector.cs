using UnityEngine;
namespace EchoGame
{
    public static class ScanDetector
    {
        static readonly RaycastHit[] hits = new RaycastHit[16];

        public static bool Raycast(ScanFrame frame, float range, LayerMask mask, QueryTriggerInteraction triggers,
            Transform emitter, out RaycastHit hit)
        {
            hit = default;
            if (!frame.Enabled || frame.Direction.sqrMagnitude < .5f) return false;
            if (!Physics.Raycast(frame.Origin, frame.Direction, out hit, range, mask, triggers)) return false;
            if (!emitter || !hit.collider.transform.IsChildOf(emitter)) return true;

            // The camera can sit above its own capsule even when the beam is aimed straight down.
            int count = Physics.RaycastNonAlloc(frame.Origin, frame.Direction, hits, range, mask, triggers);
            var candidates = hits;
            if (count == hits.Length)
            {
                candidates = Physics.RaycastAll(frame.Origin, frame.Direction, range, mask, triggers);
                count = candidates.Length;
            }

            hit = default;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var candidate = candidates[i];
                if (candidate.distance >= nearest || candidate.collider.transform.IsChildOf(emitter)) continue;
                hit = candidate;
                nearest = candidate.distance;
            }
            return hit.collider != null;
        }

        public static PhaseNode Trace(ScanFrame frame, float range, LayerMask mask, ScanRegistry registry,
            bool replay, out Vector3 end, Transform emitter = null)
        {
            end = frame.Origin + frame.Direction * range;
            if (!Raycast(frame, range, mask, QueryTriggerInteraction.Collide, emitter, out var hit)) return null;
            end = hit.point;
            var node = hit.collider.GetComponentInParent<PhaseNode>();
            if (!node || !registry.TryGet(node.StableId, out var registered) || registered != node) return null;
            // The recorded identifier is a constraint, never permission to activate through geometry.
            if (replay && (!registry.TryGet(frame.TargetId, out var expected) || expected != node)) return null;
            return node;
        }
    }
}
