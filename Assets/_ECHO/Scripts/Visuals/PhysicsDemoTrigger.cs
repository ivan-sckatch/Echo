using TMPro;
using UnityEngine;

namespace EchoGame
{
    public sealed class PhysicsDemoTrigger : MonoBehaviour
    {
        public TMP_Text Indicator;
        public Rigidbody Target;
        public Renderer Lamp;
        public int Entries { get; private set; }
        public void ResetIndicator()
        {
            Entries = 0;
            Indicator.text = "ЗОНА ДОСТАВКИ / ПУСТО";
            Indicator.color = new Color(1, .65f, .12f);
            SetLamp(Indicator.color);
        }
        void OnTriggerEnter(Collider other)
        {
            if (other.attachedRigidbody != Target) return;
            Entries++;
            Indicator.text = "ГРУЗ ПРИНЯТ / " + Entries;
            Indicator.color = new Color(.15f, 1, .65f);
            SetLamp(Indicator.color);
        }
        void SetLamp(Color color)
        {
            if (!Lamp) return;
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", color); properties.SetColor("_EmissionColor", color * 2);
            Lamp.SetPropertyBlock(properties);
        }
    }
}
