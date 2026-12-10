using UnityEngine;

namespace EchoGame
{
    [DisallowMultipleComponent]
    public sealed class Scannable : MonoBehaviour
    {
        public enum Response { Highlight, Detour }

        public Response PulseResponse;
        [Tooltip("Optional passage from which this mechanism can be scanned on either side.")]
        public ScanPassage Passage;
        [Min(.05f)] public float DetourRadius = .69f;
        [Tooltip("Optional path for a custom outline, in local coordinates.")]
        public Vector3[] Outline;
    }
}
