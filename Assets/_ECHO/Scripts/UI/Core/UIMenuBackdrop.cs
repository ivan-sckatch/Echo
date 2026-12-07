using UnityEngine;
using UnityEngine.UI;

namespace EchoGame.UI
{
    [RequireComponent(typeof(RawImage))]
    public sealed class UIMenuBackdrop : MonoBehaviour
    {
        public Material Blur;
        RawImage image;
        RenderTexture snapshot;
        bool softened;
        public void Show(bool visible, bool soften = false)
        {
            if (!image) image = GetComponent<RawImage>();
            if (!visible) { image.enabled = false; Release(); return; }
            if (!snapshot || softened != soften) { Release(); Capture(soften); softened = soften; }
            image.enabled = snapshot; image.texture = snapshot;
        }
        void Capture(bool soften)
        {
            var source = Camera.main ? Camera.main : Object.FindAnyObjectByType<Camera>();
            if (!source) return;
            int width = soften ? Mathf.Max(160, Screen.width / 8) : Mathf.Max(640, Screen.width / 2);
            int height = soften ? Mathf.Max(90, Screen.height / 8) : Mathf.Max(360, Screen.height / 2);
            var temporary = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var go = new GameObject("Paused scene snapshot") { hideFlags = HideFlags.HideAndDontSave };
            var camera = go.AddComponent<Camera>(); camera.enabled = false;
            camera.CopyFrom(source); camera.enabled = false;
            camera.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            camera.cullingMask = source.cullingMask & ~(1 << 5); // Exclude screen UI from the snapshot.
            camera.targetTexture = temporary;
            try
            {
                camera.Render();
                snapshot = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32) { name = "Menu blurred world", filterMode = FilterMode.Bilinear };
                snapshot.Create();
                if (Blur)
                {
                    var intermediate = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
                    try
                    {
                        int passes = soften ? 8 : 2;
                        for (int pass = 0; pass < passes; pass++)
                        {
                            var input = pass % 2 == 0 ? temporary : intermediate;
                            var output = pass == passes - 1 ? snapshot : pass % 2 == 0 ? intermediate : temporary;
                            Graphics.Blit(input, output, Blur);
                        }
                    }
                    finally { RenderTexture.ReleaseTemporary(intermediate); }
                }
                else Graphics.Blit(temporary, snapshot);
            }
            finally
            {
                camera.targetTexture = null; RenderTexture.ReleaseTemporary(temporary); Destroy(go);
            }
        }
        void Release()
        {
            if (image) image.texture = null;
            if (!snapshot) return;
            snapshot.Release(); Destroy(snapshot); snapshot = null;
        }
        void OnDestroy() => Release();
    }
}
