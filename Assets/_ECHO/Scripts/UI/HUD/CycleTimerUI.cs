using TMPro;
using UnityEngine;
namespace EchoGame.UI
{
    public sealed class CycleTimerUI : MonoBehaviour
    {
        public TMP_Text Cycle, Clock;
        string previous;
        bool styledCommands;
        public void Apply(UISnapshot data)
        {
            bool research = data.IsResearch;
            string clock = research ? "ИССЛЕДОВАНИЕ" : UITheme.Clock(Mathf.Ceil(data.Remaining));
            if (clock != previous) { Clock.text = clock; previous = clock; }
            bool fragments = (data.Commands & HudCommands.Fragments) != 0;
            string text;
            float height;
            if (research)
            {
                const string begin = "R — начать прохождение";
                bool pulse = (data.Commands & HudCommands.ScanPulse) != 0;
                text = fragments ? "ПКМ — анализ\n" + begin + "\nTab — следы" :
                    pulse ? "Q — сканировать\n" + begin : "";
                height = fragments ? 70 : pulse ? 48 : 30;
            }
            else
            {
                text = (data.PlayerCaptured ? "ЗАХВАТ  ·  " : "") + "ЦИКЛ " + data.Cycle.ToString("00");
                if (fragments)
                {
                    text += "\nПКМ — сканер";
                    if ((data.Commands & HudCommands.Button) != 0) text += "  ·  F — кнопка";
                    if ((data.Commands & HudCommands.Lever) != 0) text += "  ·  F — рычаг";
                    if ((data.Commands & HudCommands.Jump) != 0) text += "  ·  Space — прыжок";
                    text += "\nT — повтор  ·  Tab — следы\nBackspace — осмотр";
                    if (data.Recording != RecordingState.Recording) text += "\nR — начать запись";
                }
                height = !fragments ? 30 : data.Recording == RecordingState.Recording ? 96 : 118;
            }
            if (Cycle.text != text) Cycle.text = text;
            var rect = Cycle.rectTransform;
            if (rect.rect.height != height) rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            float width = fragments && !research ? 340 : 280;
            if (rect.rect.width != width)
                rect.offsetMin = new Vector2(rect.offsetMax.x - width, rect.offsetMin.y);
            if (!styledCommands && data.Commands != HudCommands.None)
            {
                Cycle.outlineColor = UITheme.Background;
                Cycle.outlineWidth = .16f;
                styledCommands = true;
            }
            Cycle.color = fragments || (research && (data.Commands & HudCommands.ScanPulse) != 0) ? UITheme.Text : UITheme.Muted;
            Clock.fontSize = research ? 24 : 36;
            Clock.color = !research && data.Remaining <= 5 ? UITheme.Error : UITheme.Text;
        }
    }
}
