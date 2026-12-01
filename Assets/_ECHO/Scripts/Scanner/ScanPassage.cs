using UnityEngine;

namespace EchoGame
{
    [DisallowMultipleComponent]
    public sealed class ScanPassage : MonoBehaviour
    {
        public ScanRoom FirstRoom;
        public ScanRoom SecondRoom;
        [Min(.05f)] public float Width = 3.1f;
        [Min(.05f)] public float Height = 3.42f;

        public bool IsOpen => !TryGetComponent<DoorController>(out var door) || door.State == DoorState.Open;
    }
}
