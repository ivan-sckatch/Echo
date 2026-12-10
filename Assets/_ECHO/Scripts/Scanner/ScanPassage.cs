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

        public bool IsOpen => !TryGetComponent<DoorController>(out var door) || door.State == DoorState.Open;
    }
}
