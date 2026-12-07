using System.Collections;
using TMPro;
using UnityEngine;
namespace EchoGame.UI
{
    public sealed class HUDController : MonoBehaviour
    {
        public UIPanelMotion Motion, NoticePanel;
        public TMP_Text NoticeText, CompactTime;
        public CycleTimerUI Timer;
        public EchoStatusUI Echoes;
        public RecordingIndicatorUI Recording;
        public UISmoothFill CompactTimeline;
        public CompactEchoTimelineUI Schedule;
        int previousSaved = -1, previousCapacity = -1;
        RecordingRejection rejection;
        public CrosshairUI Crosshair;
        public InteractionPromptUI Prompt;
        public ScannerHUD Scanner;
        public bool ShowGameplayText = true;
        static readonly System.Collections.Generic.HashSet<string> learnedHints = new System.Collections.Generic.HashSet<string>();
        bool interaction;
        Coroutine noticeRoutine;
        TMP_Text checkpointStatus;
        EchoIntroductionUI introduction;
        bool introductionDismissed, research, gameplayVisible;
        static readonly string[] sectionNames = { "ОСНОВАНИЕ", "ПЕРЕСТРОЙКА", "СОГЛАСОВАНИЕ" };
        public void Apply(UISnapshot data)
        {
            research = data.ShowEchoIntroduction && data.IsResearch;
            if (data.ShowEchoIntroduction && data.Phase == SessionPhase.Playing) introductionDismissed = true;
            ShowIntroduction();
            Timer.Apply(data); Echoes.Apply(data); Recording.Apply(data);
            ShowCheckpoint(data.CheckpointSection);
            if (data.LimitModel == EchoLimitModel.SavedRecordingsLimit && data.Capacity > 0 && data.Echoes.Count >= data.Capacity &&
                (previousSaved < data.Capacity || previousCapacity != data.Capacity))
                Notice("Лимит записей достигнут. Следующая запись заменит старейшую.", false);
            previousSaved = data.Echoes.Count; previousCapacity = data.Capacity;
            if (data.Rejection != null && data.Rejection != rejection)
            {
                rejection = data.Rejection;
                string interval = rejection.Start.HasValue && rejection.End.HasValue ? $" {rejection.Start:0.#}–{rejection.End:0.#} с" : "";
                Notice(rejection.Reason + interval, true);
            }
            if (CompactTime) CompactTime.gameObject.SetActive(false);
            CompactTimeline.Fill.color = UITheme.Muted;
            CompactTimeline.Set(data.IsResearch ? 0 : data.Time / Mathf.Max(.001f, data.Duration));
            if (Schedule) Schedule.Apply(data);
            if (Scanner) Scanner.Apply(data.Scanner);
            Crosshair.SetInteractable(interaction || data.Scanner != null && data.Scanner.Enabled && data.Scanner.HasTarget);
            var noticeRect = (RectTransform)NoticePanel.transform;
            if (data.Scanner != null)
            {
                noticeRect.anchorMin = noticeRect.anchorMax = new Vector2(.5f, 1); noticeRect.pivot = new Vector2(.5f, 1);
                noticeRect.anchoredPosition = new Vector2(0, -38);
                noticeRect.sizeDelta = new Vector2(Mathf.Clamp(((RectTransform)Motion.transform).rect.width - 920, 460, 800), 132);
                NoticeText.fontSize = 24;
            }
            else
            {
                noticeRect.anchorMin = noticeRect.anchorMax = new Vector2(.5f, 0); noticeRect.pivot = new Vector2(.5f, 0);
                noticeRect.anchoredPosition = new Vector2(0, Schedule ? Mathf.Max(234, ((RectTransform)Schedule.transform).rect.height + 100) : 234); noticeRect.sizeDelta = new Vector2(960, 94); NoticeText.fontSize = 28;
            }
        }
        void ShowCheckpoint(int? section)
        {
            if (!section.HasValue)
            {
                if (checkpointStatus) checkpointStatus.gameObject.SetActive(false);
                return;
            }
            if (!checkpointStatus)
            {
                checkpointStatus = Instantiate(Echoes.Count, transform, false);
                checkpointStatus.name = "Checkpoint status";
                checkpointStatus.fontSize = 20;
                checkpointStatus.color = UITheme.Text;
                checkpointStatus.alignment = TextAlignmentOptions.BottomLeft;
                var rect = checkpointStatus.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
                rect.anchoredPosition = new Vector2(38, 110);
                rect.sizeDelta = new Vector2(640, 40);
            }
            checkpointStatus.gameObject.SetActive(true);
            checkpointStatus.text = $"КОНТРОЛЬНАЯ ТОЧКА {section.Value}/2 · {sectionNames[section.Value]}";
        }
        void ShowIntroduction()
        {
            bool visible = gameplayVisible && ShowGameplayText && research && !introductionDismissed;
            if (visible && !introduction) introduction = EchoIntroductionUI.Create(transform, NoticeText.font);
            if (introduction && introduction.gameObject.activeSelf != visible) introduction.gameObject.SetActive(visible);
        }
        public void Show(bool visible)
        {
            gameplayVisible = visible;
            ShowIntroduction();
            Motion.Show(visible); Crosshair.SetVisible(visible); Prompt.SetAllowed(visible && ShowGameplayText);
            if (!visible || !ShowGameplayText) NoticePanel.Show(false);
        }
        public void SetInteraction(bool available, string text) { available &= ShowGameplayText; interaction = available; Crosshair.SetInteractable(available); Prompt.SetPrompt(available, ShowGameplayText ? text : ""); }
        public void Notice(string text, bool error)
        {
            if (!ShowGameplayText) return;
            if (!error && (text.Contains("R —") || text.Contains("Tab —") || text.Contains("ПКМ")) && !learnedHints.Add(text)) return;
            NoticeText.text = text; NoticeText.color = error ? UITheme.Error : UITheme.Text;
            if (noticeRoutine != null) StopCoroutine(noticeRoutine);
            noticeRoutine = StartCoroutine(ShowNotice());
        }
        IEnumerator ShowNotice()
        { NoticePanel.Show(true); yield return new WaitForSecondsRealtime(4); NoticePanel.Show(false); noticeRoutine = null; }
    }
}
