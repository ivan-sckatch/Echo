using System.Collections;
using System.Collections.Generic;
using System.IO;
using EchoGame.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
namespace EchoGame.Tests
{
    public sealed class UITestInteractable : MonoBehaviour, IInteractable
    {
        public string Prompt => "Проверить механизм";
        public bool CanInteract => true;
        public int Count;
        public void Interact() => Count++;
    }
    public sealed class UITestContext : MonoBehaviour, IUIContextSource
    {
        public bool IsResearch => true;
        public EchoLimitModel LimitModel => EchoLimitModel.ConcurrentEchoLimit;
        public int ConcurrentEchoCapacity => 2;
        public int ActiveEchoCount => 1;
        public RecordingRejection CurrentRejection => null;
    }
    public class UITests
    {
        UIManager ui;
        TimeCycleManager cycles;
        InputSettings.BackgroundBehavior previousBackground;
        InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
        [UnitySetUp] public IEnumerator Load()
        {
            // Synthetic keyboards must reach player Update in a hidden batch Game View too.
            previousBackground = InputSystem.settings.backgroundBehavior;
            previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Time.timeScale = 1; yield return SceneManager.LoadSceneAsync("Level_01"); yield return null;
            ui = Object.FindAnyObjectByType<UIManager>(); cycles = Object.FindAnyObjectByType<TimeCycleManager>();
            Assert.That(ui, Is.Not.Null); Assert.That(ui.Provider, Is.Not.Null);
            cycles.Introduction.StartCycle();
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (cycles) cycles.Game.SetState(GameState.Playing);
            Time.timeScale = 1;
            InputSystem.settings.backgroundBehavior = previousBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            yield return null;
        }
        [UnityTest] public IEnumerator CompactHUDCountsSavedEchoesWithoutStatusRows()
        {
            cycles.AutoStartRecording = false; cycles.Restart(true);
            cycles.Echoes.Add(Recording());
            cycles.Echoes.Evaluate(cycles.Duration);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(ui.HUD.Echoes.Count.text, Is.EqualTo("ЗАПИСИ: 1/" + cycles.Echoes.MaximumEchoes));
            Assert.That(ui.HUD.Echoes.GetComponentsInChildren<ScrollRect>().Length, Is.Zero);
            Assert.That(ui.HUD.Timer.Clock.text, Is.EqualTo(UITheme.Clock(Mathf.Ceil(cycles.Duration - cycles.Elapsed))));
            Assert.That(ui.HUD.Recording.Motion.GetComponent<CanvasGroup>().alpha, Is.Zero);
        }
        [UnityTest] public IEnumerator TimelineFitsContentAndBoundsWithOverflow()
        {
            cycles.AutoStartRecording = false; cycles.Restart(true);
            ui.SetState(UIState.Timeline); yield return null;
            var scroll = ui.Timeline.Content.GetComponentInParent<ScrollRect>();
            var panel = (RectTransform)scroll.transform.parent;
            float emptyHeight = panel.rect.height;
            int capacity = cycles.Echoes.MaximumEchoes;
            cycles.Echoes.MaximumEchoes = 12;
            for (int i = 0; i < 10; i++) cycles.Echoes.Add(Recording());
            ui.SetState(UIState.Timeline); yield return null;
            Assert.That(panel.rect.height, Is.GreaterThan(emptyHeight));
            Assert.That(panel.rect.height, Is.LessThanOrEqualTo(((RectTransform)ui.Timeline.Motion.transform).rect.height * .4f + 1));
            Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height));
            cycles.Echoes.MaximumEchoes = capacity;
        }
        [UnityTest] public IEnumerator CountdownResearchAndConcurrentScheduleUseSnapshot()
        {
            cycles.Game.SetState(GameState.Paused); ui.SetState(UIState.Gameplay);
            var echoes = new List<EchoUIData>();
            for (int i = 0; i < 4; i++) echoes.Add(new EchoUIData {
                Id = i + 1, Start = i * 8, End = Mathf.Min(30, (i + 1) * 8), State = EchoState.Playback,
                Intervals = new List<ActionInterval>() });
            var data = new UISnapshot { Time = 7, Duration = 30, Phase = SessionPhase.Playing,
                Recording = RecordingState.Recording, RecordStart = 5, RecordEnd = 7,
                Echoes = echoes, LimitModel = EchoLimitModel.ConcurrentEchoLimit, ConcurrentEchoCapacity = 1, ActiveEchoCount = 1 };
            ui.HUD.Apply(data); yield return new WaitForSecondsRealtime(.2f);
            Assert.That(ui.HUD.Timer.Clock.text, Is.EqualTo("00:23"));
            Assert.That(ui.HUD.Echoes.Count.text, Is.EqualTo("АКТИВНО: 1/1"));
            Assert.That(ui.HUD.Schedule.LaneCount, Is.EqualTo(1));
            Assert.That(ui.HUD.Schedule.SegmentCount, Is.EqualTo(4));
            Assert.That(ui.HUD.CompactTimeline.Marker.anchorMin.x, Is.EqualTo(7f/30).Within(.001));
            Assert.That(ui.HUD.Recording.Progress.Fill.rectTransform.anchorMin.x, Is.EqualTo(5f/30).Within(.001));
            Assert.That(ui.HUD.Recording.Progress.Fill.rectTransform.anchorMax.x, Is.EqualTo(7f/30).Within(.001));
            Assert.That(ui.HUD.Recording.Motion.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1));
            yield return CaptureShell(ui, "CompactScheduleSequential");
            var rejection = new RecordingRejection { Reason = "Лимит Эхо превышен:", Start = 10, End = 15 };
            data.Rejection = rejection; ui.HUD.Apply(data); ui.Timeline.Apply(data);
            Assert.That(ui.HUD.Schedule.Conflict.gameObject.activeSelf, Is.True);
            Assert.That(ui.HUD.Schedule.Conflict.rectTransform.anchorMin.x, Is.EqualTo(10f/30).Within(.001));
            Assert.That(ui.Timeline.Conflict.gameObject.activeSelf, Is.True);
            Assert.That(data.Echoes.Count, Is.EqualTo(4));
            yield return CaptureShell(ui, "CompactScheduleConflict");
            data.IsResearch = true; data.Rejection = null;
            ui.HUD.Apply(data); yield return new WaitForSecondsRealtime(.2f);
            Assert.That(ui.HUD.Timer.Clock.text, Is.EqualTo("ИССЛЕДОВАНИЕ"));
            Assert.That(ui.HUD.CompactTimeline.Marker.gameObject.activeSelf, Is.False);
            Assert.That(ui.HUD.Recording.Motion.GetComponent<CanvasGroup>().alpha, Is.Zero);
            ui.Timeline.Apply(data);
            Assert.That(ui.Timeline.Summary.text, Does.Contain("Сохранено: 4"));
        }
        [UnityTest] public IEnumerator SavedLimitWarnsAndReplacementKeepsRealSchedule()
        {
            cycles.AutoStartRecording = false; cycles.Restart(true);
            for (int i = 0; i < cycles.Echoes.MaximumEchoes; i++) cycles.Echoes.Add(Recording());
            int oldest = ui.Provider.Current.Echoes[0].Id;
            Assert.That(ui.HUD.NoticeText.text, Does.Contain("заменит старейшую"));
            cycles.Echoes.Add(Recording()); yield return null;
            Assert.That(ui.Provider.Current.Echoes.Count, Is.EqualTo(cycles.Echoes.MaximumEchoes));
            Assert.That(ui.Provider.Current.Echoes[0].Id, Is.Not.EqualTo(oldest));
            Assert.That(ui.HUD.Schedule.SegmentCount, Is.EqualTo(cycles.Echoes.MaximumEchoes));
            Assert.That(ui.HUD.Schedule.LaneCount, Is.EqualTo(cycles.Echoes.MaximumEchoes));
            yield return CaptureShell(ui, "CompactScheduleOverlap");
        }
        [UnityTest] public IEnumerator OptionalContextAdapterUsesExplicitModeAndCanBeDisconnected()
        {
            var bridge = (UIEventBridge)ui.DataProvider;
            var context = bridge.gameObject.AddComponent<UITestContext>();
            bridge.ContextSource = context; bridge.Publish(); yield return null;
            Assert.That(ui.Provider.Current.IsResearch, Is.True);
            Assert.That(ui.HUD.Timer.Clock.text, Is.EqualTo("ИССЛЕДОВАНИЕ"));
            Assert.That(ui.HUD.Echoes.Count.text, Is.EqualTo("АКТИВНО: 1/2"));
            cycles.Game.SetState(GameState.Timeline); yield return null;
            Assert.That(ui.Provider.Current.IsResearch, Is.True);
            Assert.That(ui.Timeline.Summary.text, Does.Contain("ИССЛЕДОВАНИЕ"));
            Assert.That(ui.Timeline.Clock.text, Is.EqualTo("—"));
            cycles.Game.SetState(GameState.Playing);
            bridge.ContextSource = null; bridge.Publish();
            Assert.That(ui.Provider.Current.IsResearch, Is.False);
            Assert.That(ui.Provider.Current.LimitModel, Is.EqualTo(EchoLimitModel.SavedRecordingsLimit));
            Assert.That(ui.Provider.Current.Phase, Is.EqualTo(SessionPhase.Playing));
            Object.Destroy(context);
        }
        static EchoRecording Recording() => new EchoRecording(new List<EchoFrame> {
            new EchoFrame(0, Vector3.zero, 0, 0), new EchoFrame(4, Vector3.right * 6, 0, 0),
            new EchoFrame(8, Vector3.right * 6, 0, 0) });
        [UnityTest] public IEnumerator ManualRecordingStartsAtActualCycleTime()
        {
            cycles.AutoStartRecording = false; cycles.Restart(true);
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(ui.Provider.Current.Recording, Is.EqualTo(RecordingState.Waiting));
            cycles.ToggleRecording(); float started = cycles.RecordingStart;
            Assert.That(started, Is.GreaterThan(0));
            cycles.Player.GetComponent<CharacterController>().Move(Vector3.right * 2);
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            cycles.ToggleRecording();
            Assert.That(cycles.Echoes.Echoes.Count, Is.EqualTo(1));
            var echo = cycles.Echoes.Echoes[0];
            Assert.That(echo.Recording.Frames[0].Time, Is.EqualTo(started));
            Assert.That(echo.State, Is.EqualTo(EchoPlaybackState.Waiting));
            echo.Evaluate(started + .001f); Assert.That(echo.State, Is.EqualTo(EchoPlaybackState.Playback));
        }
        [UnityTest] public IEnumerator TimelinePauseTracksAndUniqueIds()
        {
            // Exercise three UI lanes independently of Level_01's campaign capacity of one.
            cycles.Echoes.MaximumEchoes = 3;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                for (int i = 0; i < 5; i++) cycles.Echoes.Add(Recording());
                var snapshot = ui.Provider.Current;
                Assert.That(snapshot.Echoes.Count, Is.EqualTo(3));
                Assert.That(snapshot.Echoes[0].Id, Is.EqualTo(3));
                Assert.That(snapshot.Echoes[2].Id, Is.EqualTo(5));
                Assert.That(snapshot.Echoes[0].Intervals.Count, Is.GreaterThanOrEqualTo(2));
                float scale = Time.timeScale = .7f;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab)); yield return null; yield return null;
                Assert.That(ui.State, Is.EqualTo(UIState.Timeline));
                Assert.That(Time.timeScale, Is.Zero); Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.None));
                yield return CaptureShell(ui, "Timeline");
                float paused = cycles.Elapsed; yield return null; Assert.That(cycles.Elapsed, Is.EqualTo(paused));
                var tracks = ui.Timeline.Content.GetComponentsInChildren<TimelineTrackUI>();
                Assert.That(tracks.Length, Is.EqualTo(4));
                tracks[0].Visibility.isOn = false; Assert.That(tracks[0].Lane.gameObject.activeSelf, Is.False);
                tracks[0].Visibility.isOn = true;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab)); yield return null; yield return null;
                Assert.That(cycles.Game.State, Is.EqualTo(GameState.Playing)); Assert.That(Time.timeScale, Is.EqualTo(scale));
                cycles.Game.TogglePause(); yield return null;
                yield return CaptureShell(ui, "Pause");
                ui.OpenSettings(); Assert.That(ui.State, Is.EqualTo(UIState.Settings));
                yield return CaptureShell(ui, "Settings");
                ui.Escape(); Assert.That(ui.State, Is.EqualTo(UIState.Paused)); Assert.That(Time.timeScale, Is.Zero);
                ui.Pause.Resume.onClick.Invoke(); Assert.That(cycles.Game.State, Is.EqualTo(GameState.Playing));
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }
        [UnityTest] public IEnumerator GameplayInteractionDrivesCrosshairAndPrompt()
        {
            var target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                target.transform.position = cycles.Player.View.position + cycles.Player.View.forward * 2;
                target.transform.localScale = Vector3.one * .5f;
                var interactable = target.AddComponent<UITestInteractable>(); Physics.SyncTransforms();
                yield return new WaitForSecondsRealtime(.25f);
                Assert.That(ui.HUD.Crosshair.Dot.color, Is.EqualTo(UITheme.Cyan));
                Assert.That(ui.HUD.Prompt.Label.text, Does.Contain("[F] Проверить механизм"));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F)); yield return null; yield return null;
                Assert.That(interactable.Count, Is.EqualTo(1));
                Assert.That(ui.Timeline.InteractionCount, Is.EqualTo(1));
                cycles.Game.SetState(GameState.Timeline); yield return null;
                Assert.That(ui.HUD.Crosshair.gameObject.activeSelf, Is.False);
                Assert.That(ui.Timeline.Content.GetComponentsInChildren<Image>(), Has.Some.Matches<Image>(marker => marker.name == "F interaction tick"));
                cycles.Restart(false); Assert.That(ui.Timeline.InteractionCount, Is.Zero);
            }
            finally { Object.Destroy(target); InputSystem.RemoveDevice(keyboard); }
        }
        [UnityTest] public IEnumerator SettingsApplyAndRoundTripWithoutChangingDisplay()
        {
            string original = JsonUtility.ToJson(UISettingsManager.Current);
            try
            {
                var changed = JsonUtility.FromJson<UISettingsData>(original);
                changed.Scale = 1.25f; changed.Sensitivity = .23f; changed.Master = .42f; changed.Animations = false;
                UISettingsManager.Save(changed, false); yield return null;
                Assert.That(AudioListener.volume, Is.EqualTo(.42f).Within(.001));
                Assert.That(cycles.Player.MouseSensitivity, Is.EqualTo(.23f));
                Assert.That(ui.Scaler.referenceResolution, Is.EqualTo(new Vector2(1536, 864)));
                var stored = JsonUtility.FromJson<UISettingsData>(PlayerPrefs.GetString("ECHO.UI.Settings.v1"));
                Assert.That(stored.Scale, Is.EqualTo(1.25f)); Assert.That(stored.Animations, Is.False);
                cycles.Game.TogglePause(); ui.OpenSettings(); ui.Settings.Master.value = .6f; ui.Settings.Apply.onClick.Invoke();
                Assert.That(UISettingsManager.Current.Master, Is.EqualTo(.6f).Within(.001));
            }
            finally { UISettingsManager.Save(JsonUtility.FromJson<UISettingsData>(original), false); }
        }
        [UnityTest] public IEnumerator ResponsiveLayoutsAndVisualCaptures()
        {
            string original = JsonUtility.ToJson(UISettingsManager.Current);
            var canvas = ui.GetComponent<Canvas>(); var camera = cycles.Player.View.GetComponent<Camera>();
            Assert.That(ui.HUD.CompactTimeline.Fill.sprite, Is.Not.Null, "Filled images require a sprite to render partial progress");
            Assert.That(ui.HUD.Recording.Progress.Fill.sprite, Is.Not.Null);
            var sizes = new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440), new Vector2Int(1920, 1200), new Vector2Int(3440, 1440) };
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = .5f;
                foreach (var size in sizes)
                {
                    var texture = new RenderTexture(size.x, size.y, 24); texture.Create(); camera.targetTexture = texture;
                    foreach (float scale in new[] { .75f, 1f, 1.25f })
                    {
                        var settings = JsonUtility.FromJson<UISettingsData>(original); settings.Scale = scale; settings.Animations = false;
                        UISettingsManager.Save(settings, false); yield return null; Canvas.ForceUpdateCanvases();
                        foreach (var rect in new[] { ui.HUD.Timer.GetComponent<RectTransform>(), ui.HUD.Echoes.GetComponent<RectTransform>(), ui.HUD.CompactTimeline.transform.parent.GetComponent<RectTransform>(), ui.Settings.Motion.transform.GetChild(0).GetComponent<RectTransform>(), ui.Timeline.Motion.transform.GetChild(0).GetComponent<RectTransform>() })
                            AssertInside(rect, camera, size);
                        if (scale == 1)
                        {
                            camera.Render(); SaveCapture(texture, "HUD_" + size.x + "x" + size.y);
                        }
                    }
                    camera.targetTexture = null; Object.Destroy(texture);
                }
            }
            finally { camera.targetTexture = null; canvas.renderMode = RenderMode.ScreenSpaceOverlay; UISettingsManager.Save(JsonUtility.FromJson<UISettingsData>(original), false); }
        }
        [UnityTest] public IEnumerator Level01IntroductionControlsFitAtEveryUIScale()
        {
            string original = JsonUtility.ToJson(UISettingsManager.Current);
            try
            {
                foreach (float scale in new[] { .75f, 1f, 1.25f })
                {
                    var settings = JsonUtility.FromJson<UISettingsData>(original);
                    settings.Scale = scale;
                    settings.Animations = false;
                    UISettingsManager.Save(settings, false);
                    cycles.Introduction.EnterResearch();
                    yield return null;
                    AssertLabelFits(ui.HUD.Timer.Clock);
                    AssertLabelFits(ui.HUD.Timer.Cycle, expectedLines: 2);
                    yield return Level02Tests.CaptureWorld(ui, $"L01_Research_{scale * 100:0}");
                    cycles.Introduction.StartCycle();
                    yield return null;
                    AssertLabelFits(ui.HUD.Recording.Status);
                    if (scale == 1) yield return Level02Tests.CaptureWorld(ui, "L01_Recording");
                }
            }
            finally { UISettingsManager.Save(JsonUtility.FromJson<UISettingsData>(original), false); }

        }
        [UnityTest] public IEnumerator Level01ExplainsEchoBeforeTheFirstCycle()
        {
            string original = JsonUtility.ToJson(UISettingsManager.Current);
            try
            {
                var settings = JsonUtility.FromJson<UISettingsData>(original);
                settings.Animations = true;
                UISettingsManager.Save(settings, false);
                yield return SceneManager.LoadSceneAsync("Level_01");
                yield return null;
                ui = Object.FindAnyObjectByType<UIManager>();
                cycles = Object.FindAnyObjectByType<TimeCycleManager>();
                var lesson = ui.HUD.GetComponentInChildren<EchoIntroductionUI>(true);
                Assert.That(lesson, Is.Not.Null);
                Assert.That(lesson.gameObject.activeSelf, Is.True);
                var phase = lesson.transform.Find("Phase").GetComponent<TMP_Text>();
                Assert.That(phase.text, Is.EqualTo("Запись"));
                AssertLabelFits(lesson.transform.Find("Explanation").GetComponent<TMP_Text>(), expectedLines: 2);
                var echo = lesson.transform.Find("Routes/Эхо");
                Assert.That(echo.gameObject.activeSelf, Is.False);
                cycles.Game.TogglePause();
                Assert.That(lesson.gameObject.activeSelf, Is.False);
                yield return new WaitForSecondsRealtime(.25f);
                cycles.Game.Resume();
                Assert.That(phase.text, Is.EqualTo("Запись"));
                yield return new WaitForSecondsRealtime(4.1f);
                Assert.That(phase.text, Is.EqualTo("Следующий цикл"));
                Assert.That(echo.gameObject.activeSelf, Is.True);
                var player = (RectTransform)lesson.transform.Find("Routes/Ты");
                Assert.That(player.anchoredPosition.y, Is.LessThan(((RectTransform)echo).anchoredPosition.y));
                Assert.That(cycles.Elapsed, Is.Zero);
                Assert.That(cycles.Echoes.Echoes, Is.Empty);
                yield return Level02Tests.CaptureWorld(ui, "L01_EchoIntroduction");

                cycles.Introduction.StartCycle();
                Assert.That(lesson.gameObject.activeSelf, Is.False);
                cycles.Introduction.EnterResearch();
                Assert.That(lesson.gameObject.activeSelf, Is.False, "The lesson has already played for this visit");

                settings.Animations = false;
                UISettingsManager.Save(settings, false);
                yield return SceneManager.LoadSceneAsync("Level_01");
                yield return null;
                ui = Object.FindAnyObjectByType<UIManager>();
                cycles = Object.FindAnyObjectByType<TimeCycleManager>();
                lesson = ui.HUD.GetComponentInChildren<EchoIntroductionUI>();
                Assert.That(lesson.transform.Find("Phase").GetComponent<TMP_Text>().text, Is.EqualTo("Следующий цикл"));
                cycles.Introduction.StartCycle();
                Assert.That(lesson.gameObject.activeSelf, Is.False);
                Assert.That(cycles.IsRecording, Is.True);
            }
            finally { UISettingsManager.Save(JsonUtility.FromJson<UISettingsData>(original), false); }
        }
        [UnityTest] public IEnumerator CampaignHUDUsesTheSameControlsLayoutAndRespectsEachLevel()
        {
            string original = JsonUtility.ToJson(UISettingsManager.Current);
            try
            {
                var cases = new[]
                {
                    ("Level_03", "F — кнопка"),
                    ("Level_04", "Space — прыжок"),
                    ("Level_05_Soglasie", "F — рычаг")
                };
                foreach (var (scene, action) in cases)
                {
                    yield return SceneManager.LoadSceneAsync(scene);
                    yield return null;
                    ui = Object.FindAnyObjectByType<UIManager>();
                    cycles = Object.FindAnyObjectByType<TimeCycleManager>();
                    var label = ui.HUD.Timer.Cycle;
                    Assert.That(cycles.Game.State, Is.EqualTo(GameState.Research));
                    string analysis = cycles.SecurityPuzzle ? "Q — импульс  ·  ПКМ — анализ" : "ПКМ — анализ";
                    Assert.That(label.text, Is.EqualTo(analysis + "\nR — начать прохождение\nTab — следы"));
                    Assert.That(ui.HUD.transform.Find("Level03 controls"), Is.Null);
                    Assert.That(ui.HUD.transform.Find("Level04 controls"), Is.Null);
                    if (cycles.GeometryPuzzle)
                    {
                        var status = ui.HUD.transform.Find("Checkpoint status").GetComponent<TMP_Text>();
                        Assert.That(status.text, Is.EqualTo("КОНТРОЛЬНАЯ ТОЧКА 0/2 · ОСНОВАНИЕ"));
                    }
                    foreach (float scale in new[] { .75f, 1f, 1.25f })
                    {
                        var settings = JsonUtility.FromJson<UISettingsData>(original);
                        settings.Scale = scale;
                        settings.Animations = false;
                        UISettingsManager.Save(settings, false);
                        yield return null;
                        AssertLabelFits(label, expectedLines: 3);
                    }
                    yield return Level02Tests.CaptureWorld(ui, $"SharedHUD_{scene}_Research");
                    cycles.Game.SetState(GameState.Timeline);
                    Assert.That(ui.Timeline.Summary.text, Does.Contain("Del — удалить последний фрагмент"));
                    cycles.Game.Resume();
                    Assert.That(cycles.Game.State, Is.EqualTo(GameState.Research));
                    cycles.ResearchLevel.StartCycle();
                    if (!cycles.IsRecording) cycles.ToggleRecording();
                    Assert.That(label.text, Does.Contain(action).And.Contain("ПКМ — сканер"));
                    if (cycles.SecurityPuzzle) Assert.That(label.text, Does.Contain("Q — импульс"));
                    AssertLabelFits(label, expectedLines: 4);
                    AssertLabelFits(ui.HUD.Recording.Status);
                    Assert.That(ui.HUD.Recording.Status.text, Does.Contain("R — сохранить фрагмент"));
                    yield return Level02Tests.CaptureWorld(ui, $"SharedHUD_{scene}_Playing");
                    cycles.Game.TogglePause();
                    Assert.That(ui.State, Is.EqualTo(UIState.Paused));
                    cycles.Game.Resume();
                    Assert.That(label.text, Does.Contain(action));
                }

                yield return SceneManager.LoadSceneAsync("Level_06");
                yield return null;
                ui = Object.FindAnyObjectByType<UIManager>();
                cycles = Object.FindAnyObjectByType<TimeCycleManager>();
                Assert.That(ui.HUD.Timer.Clock.text, Is.EqualTo("ИССЛЕДОВАНИЕ"));
                Assert.That(ui.HUD.Timer.Cycle.text, Is.Empty);
                cycles.ResearchLevel.StartCycle();
                Assert.That(ui.HUD.Recording.Status.text, Is.EqualTo("● ЗАПИСЬ"));
            }
            finally { UISettingsManager.Save(JsonUtility.FromJson<UISettingsData>(original), false); }
        }
        static void AssertLabelFits(TMP_Text label, int expectedLines = 1)
        {
            label.ForceMeshUpdate();
            Assert.That(label.textInfo.lineCount, Is.EqualTo(expectedLines), label.text);
            Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width), label.text);
            Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height), label.text);
        }
        static void AssertInside(RectTransform rect, Camera camera, Vector2Int size)
        {
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                var point = camera.WorldToScreenPoint(corner);
                Assert.That(point.x, Is.InRange(-2f, size.x + 2f), rect.name + " horizontal bounds");
                Assert.That(point.y, Is.InRange(-2f, size.y + 2f), rect.name + " vertical bounds");
            }
        }
        public static void SaveCapture(RenderTexture texture, string name)
        {
            var previous = RenderTexture.active; RenderTexture.active = texture;
            var image = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0); image.Apply();
            var sampled = new HashSet<Color32>();
            for (int x = 20; x < texture.width; x += 37) for (int y = 20; y < texture.height; y += 37) sampled.Add(image.GetPixel(x, y));
            Assert.That(sampled.Count, Is.GreaterThan(4), "UI capture must contain rendered content, not a blank camera background");
            string directory = name.StartsWith("SharedHUD_")
                ? "C:/Users/user/Desktop/4-ый курс/Диплом/.work-gdd/shared-campaign-hud-20261207/Captures"
                : name.StartsWith("L01_")
                ? "C:/Users/user/Desktop/4-ый курс/Диплом/.work-gdd/level01-introduction-20261207/Captures"
                : "C:/Users/user/Desktop/4-ый курс/Диплом/.work-gdd/validation/2026-10-28-" + (name.StartsWith("L04_") ? "Level04" : "Level03") + "/Captures";
            Directory.CreateDirectory(directory); File.WriteAllBytes(directory + "/" + name + ".png", image.EncodeToPNG());
            Object.Destroy(image); RenderTexture.active = previous;
        }
        public static IEnumerator CaptureShell(UIManager shell, string name)
        {
            yield return new WaitForSecondsRealtime(.2f);
            var canvas = shell.GetComponent<Canvas>(); var originalMode = canvas.renderMode; var originalCamera = canvas.worldCamera;
            var cameraObject = new GameObject("UI capture camera"); var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = UITheme.Background; camera.cullingMask = 1 << 5;
            var texture = new RenderTexture(1920, 1080, 24); texture.Create(); camera.targetTexture = texture;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            yield return null; Canvas.ForceUpdateCanvases(); camera.Render(); SaveCapture(texture, name);
            canvas.renderMode = originalMode; canvas.worldCamera = originalCamera; camera.targetTexture = null;
            Object.Destroy(texture); Object.Destroy(cameraObject);
        }
        [UnityTest] public IEnumerator MainMenuOnlyExposesExistingLevel()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu"); yield return null;
            ui = Object.FindAnyObjectByType<UIManager>();
            Assert.That(ui.State, Is.EqualTo(UIState.MainMenu)); Assert.That(ui.Main.Continue.interactable, Is.False);
            yield return CaptureShell(ui, "MainMenu");
            ui.Main.LevelSelect.onClick.Invoke(); Assert.That(ui.State, Is.EqualTo(UIState.LevelSelect));
            ui.Levels.Back.onClick.Invoke(); Assert.That(ui.State, Is.EqualTo(UIState.MainMenu));
            ui.Main.Settings.onClick.Invoke(); Assert.That(ui.State, Is.EqualTo(UIState.Settings));
            ui.Settings.Back.onClick.Invoke(); ui.Main.NewGame.onClick.Invoke(); yield return null; yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Level_01"));
            Assert.That(Object.FindAnyObjectByType<GameManager>().State, Is.EqualTo(GameState.Research));
        }
    }
}
