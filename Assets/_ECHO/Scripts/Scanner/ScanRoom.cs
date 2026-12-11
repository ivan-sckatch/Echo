using UnityEngine;

namespace EchoGame
{
    [DisallowMultipleComponent]
    public sealed class ScanRoom : MonoBehaviour
    {
        public Vector3 Center;
        public Vector3 Size = new Vector3(10, 4, 10);
        [Tooltip("Left, right, near and far wall heights. Zero uses the room height; negative omits the wall.")]
        public Vector4 WallHeights;
        public bool DrawCeiling = true;
        [Min(0)] public int FloorSteps;
        [Min(0)] public float FloorRise;
        public bool ContinuousSurfaces;
        [Tooltip("Depth from the rim to the bottom of a fall hazard. Zero is a normal room.")]
        [Min(0)] public float FallDepth;
        [Tooltip("Side where this room's wall meets the shared ceiling envelope.")]
        [Range(-1, 1)] public int CeilingWallSide;

        public Bounds Bounds => new Bounds(transform.position + Center, Size);

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(Bounds.center, Bounds.size);
        }
    }
}
