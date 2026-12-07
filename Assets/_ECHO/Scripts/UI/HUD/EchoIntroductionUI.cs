using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoGame.UI
{
    public sealed class EchoIntroductionUI : MonoBehaviour
    {
        const float Duration = 4;
        const float ReturnTime = 1.55f;
        const float ReplayTime = 2;
        const string Explanation = "В следующем цикле Эхо повторит то, что ты сделал во время записи.\nПока оно повторяет твои действия, ты можешь делать что-то другое.";
        static readonly Vector2 start = new Vector2(-242, 16);
        static readonly Vector2 recordedEnd = new Vector2(220, 16);
        static readonly Vector2 playerEnd = new Vector2(-28, -12);

        RectTransform player, echo, alternateRoute;
        TMP_Text phase;
        float elapsed;

        public static EchoIntroductionUI Create(Transform parent, TMP_FontAsset font)
        {
            var panel = Rect("Echo introduction", parent, Vector2.right * .5f, new Vector2(0, 96), new Vector2(720, 198));
            panel.pivot = Vector2.right * .5f;
            Fill(panel, new Color(.035f, .061f, .08f, .96f));
            var lesson = panel.gameObject.AddComponent<EchoIntroductionUI>();
            lesson.Build(font, panel);
            return lesson;
        }

        void Build(TMP_FontAsset font, RectTransform panel)
        {
            var title = Text("Title", panel, font, "Как работает Эхо", 24, UITheme.Text, TextAlignmentOptions.Left);
            Place(title.rectTransform, new Vector2(.5f, 1), new Vector2(-154, -27), new Vector2(356, 34));
            phase = Text("Phase", panel, font, "", 18, UITheme.Muted, TextAlignmentOptions.Right);
            Place(phase.rectTransform, new Vector2(.5f, 1), new Vector2(182, -27), new Vector2(308, 34));

            var diagram = Rect("Routes", panel, new Vector2(.5f, 1), new Vector2(0, -89), new Vector2(620, 68));
            Line("Recorded route", diagram, start, recordedEnd);
            alternateRoute = Line("New route", diagram, start, playerEnd);
            echo = Actor("Эхо", diagram, font, UITheme.Cyan, true);
            player = Actor("Ты", diagram, font, UITheme.Text, false);

            var text = Text("Explanation", panel, font, Explanation, 19, UITheme.Text, TextAlignmentOptions.Left);
            Place(text.rectTransform, new Vector2(.5f, 0), new Vector2(0, 37), new Vector2(672, 57));
            if (!UISettingsManager.Current.Animations) elapsed = Duration;
            RenderFrame();
        }

        void Update()
        {
            if (elapsed >= Duration) return;
            elapsed = UISettingsManager.Current.Animations ? Mathf.Min(Duration, elapsed + Time.unscaledDeltaTime) : Duration;
            RenderFrame();
        }

        void RenderFrame()
        {
            bool replay = elapsed >= ReplayTime;
            bool returned = elapsed >= ReturnTime;
            string label = replay ? "Следующий цикл" : returned ? "Возврат на старт" : "Запись";
            if (phase.text != label) phase.text = label;
            if (echo.gameObject.activeSelf != replay) echo.gameObject.SetActive(replay);
            if (alternateRoute.gameObject.activeSelf != replay) alternateRoute.gameObject.SetActive(replay);
            player.anchoredPosition = replay ? Vector2.Lerp(start, playerEnd, (elapsed - ReplayTime) / 1.7f) :
                returned ? start : Vector2.Lerp(start, recordedEnd, elapsed / 1.35f);
            echo.anchoredPosition = Vector2.Lerp(start, recordedEnd, (elapsed - ReplayTime) / 1.35f);
        }

        static RectTransform Actor(string name, RectTransform parent, TMP_FontAsset font, Color color, bool ghost)
        {
            var actor = Rect(name, parent, Vector2.one * .5f, Vector2.zero, Vector2.zero);
            Fill(Rect("Marker", actor, Vector2.one * .5f, Vector2.zero, new Vector2(12, 20)), color);
            if (ghost)
                Fill(Rect("Translucent core", actor, Vector2.one * .5f, Vector2.zero, new Vector2(8, 16)), new Color(.13f, .32f, .37f));
            var label = Text("Label", actor, font, name, 16, color, TextAlignmentOptions.Center);
            Place(label.rectTransform, Vector2.one * .5f, new Vector2(0, -23), new Vector2(72, 20));
            return actor;
        }

        static RectTransform Line(string name, RectTransform parent, Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            var rect = Rect(name, parent, Vector2.one * .5f, (from + to) * .5f, new Vector2(delta.magnitude, 2));
            rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            Fill(rect, new Color(.25f, .37f, .41f));
            return rect;
        }

        static TMP_Text Text(string name, Transform parent, TMP_FontAsset font, string value, float size, Color color, TextAlignmentOptions alignment)
        {
            var text = Rect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        static void Fill(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            Place(rect, anchor, position, size);
            return rect;
        }

        static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
