using UnityEngine;

namespace EchoGame
{
    [DisallowMultipleComponent]
    public sealed class ScanRoom : MonoBehaviour
    {
        public Vector3 Center;
        public Vector3 Size = new Vector3(10, 4, 10);

        public Bounds Bounds => new Bounds(transform.position + Center, Size);

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(Bounds.center, Bounds.size);
        }
    }
}
