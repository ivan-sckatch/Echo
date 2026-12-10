using UnityEngine;

namespace EchoGame
{
    [DisallowMultipleComponent]
    public sealed class ScanCable : MonoBehaviour
    {
        [Tooltip("The plate, button, door or phase node that drives the cable.")]
        public MonoBehaviour SignalSource;
        [Tooltip("Optional mesh segments, ordered from the source along the cable.")]
        public Renderer[] Segments;
        [Tooltip("Path in local coordinates. Used when no mesh segments are assigned.")]
        public Vector3[] Points;

        public bool IsSignaling => SignalSource switch
        {
            PressurePlate plate => plate.IsActive,
            PulseButton button => button.Door && button.Level && button.Door.IsOpenAt(button.Level.Cycles.Elapsed),
            DoorController door => door.Command,
            PhaseNode node => node.IsSignaling,
            _ => false
        };

        void OnDrawGizmosSelected()
        {
            if (Points == null) return;
            Gizmos.color = Color.cyan;
            for (int i = 1; i < Points.Length; i++)
                Gizmos.DrawLine(transform.TransformPoint(Points[i - 1]), transform.TransformPoint(Points[i]));
        }
    }
}
