using UnityEngine;

namespace EchoGame
{
    [DisallowMultipleComponent]
    public sealed class ScanPassage : MonoBehaviour
    {
        public enum Direction { Auto, X, Z }

        public ScanRoom FirstRoom;
        public ScanRoom SecondRoom;
        [Min(.05f)] public float Width = 3.1f;
        [Min(.05f)] public float Height = 3.42f;
        public Direction Axis;
        [Tooltip("Use this height on both sides of a fall edge instead of the rooms' floors.")]
        public bool UseRimHeight;

        public bool IsOpen => !TryGetComponent<DoorController>(out var door) || door.State == DoorState.Open;
    }
}
