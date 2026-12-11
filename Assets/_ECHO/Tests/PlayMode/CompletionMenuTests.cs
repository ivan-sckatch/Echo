using System.Collections;
using System.IO;
using System.Linq;
using EchoGame.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EchoGame.Tests
{
    public class CompletionMenuTests
    {
        const string Reports = "C:/Users/user/Desktop/4-ый курс/Диплом/.work-gdd/validation/2026-12-07-CompletionReadability";
        [UnityTest]
        public IEnumerator ResultRetainsStatisticsFrozenViewAndAllThreeCommands()
        {
            yield return SceneManager.LoadSceneAsync("Level_01"); yield return null;
            var cycles = Object.FindAnyObjectByType<TimeCycleManager>();
            var ui = Object.FindAnyObjectByType<UIManager>();
            cycles.Introduction.StartCycle(); yield return null;
            var camera = cycles.Player.View.GetComponent<Camera>();
            // Review the bright exit sign behind the heading, as in the author's screenshot.
            camera.transform.SetPositionAndRotation(new Vector3(0, 1.65f, 20.5f), Quaternion.identity);
            Vector3 position = camera.transform.position; Quaternion rotation = camera.transform.rotation;
            cycles.Game.SetState(GameState.LevelCompleted);
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(ui.State, Is.EqualTo(UIState.Completed));
            Assert.That(ui.Complete.Summary.text, Does.Contain(ui.Provider.Current.Level));
            Assert.That(ui.Complete.Summary.text, Does.Contain("Использовано Эхо: " + ui.Provider.Current.EchoesUsed));
            Assert.That(ui.Complete.Summary.text, Does.Contain("Временных циклов: " + ui.Provider.Current.Cycle));
            Assert.That(ui.Complete.Summary.text, Does.Not.Contain("Попыток"));
            Assert.That(ui.Complete.GetComponentsInChildren<Button>().All(b => b.GetComponent<Image>().color.a == 0), Is.True);
            Assert.That(ui.Backdrop.GetComponent<RawImage>().texture, Is.Not.Null);
            Assert.That(ui.Backdrop.GetComponent<RawImage>().enabled, Is.True);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(ui.Complete.NextLevel.gameObject));
            var pointer = new PointerEventData(EventSystem.current);
            var button = (RectTransform)ui.Complete.NextLevel.transform;
            pointer.position = RectTransformUtility.WorldToScreenPoint(null, button.TransformPoint(button.rect.center));
            var hits = new System.Collections.Generic.List<RaycastResult>();
            ui.GetComponent<GraphicRaycaster>().Raycast(pointer, hits);
            Assert.That(hits.Any(h => h.gameObject == button.gameObject), Is.True);
            float elapsed = cycles.Elapsed;
            ui.Escape(); yield return null;
            Assert.That(ui.State, Is.EqualTo(UIState.Completed));
            yield return Capture(ui, "Completed");
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(cycles.Elapsed, Is.EqualTo(elapsed));
            Assert.That(camera.transform.position, Is.EqualTo(position));
            Assert.That(camera.transform.rotation, Is.EqualTo(rotation));
            ui.Complete.NextLevel.onClick.Invoke();
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "Level_02");
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Level_02"));

            yield return SceneManager.LoadSceneAsync("Level_01"); yield return null;
            cycles = Object.FindAnyObjectByType<TimeCycleManager>(); ui = Object.FindAnyObjectByType<UIManager>();
            cycles.Game.SetState(GameState.LevelCompleted); yield return null;
            ui.Complete.Replay.onClick.Invoke(); yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Level_01"));
            Assert.That(cycles.Game.State, Is.EqualTo(GameState.Research));
            Assert.That(ui.State, Is.EqualTo(UIState.Gameplay));
            Assert.That(ui.Backdrop.GetComponent<RawImage>().enabled, Is.False);
            Assert.That(ui.Backdrop.GetComponent<RawImage>().texture, Is.Null);
            cycles.Game.SetState(GameState.LevelCompleted); yield return null;
            ui.Complete.MainMenu.onClick.Invoke(); yield return null; yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));
        }

        [UnityTest]
        public IEnumerator EveryCampaignSceneUsesTheUpdatedResult()
        {
            foreach (string scene in new[] { "Level_01", "Level_02", "Level_03", "Level_04", "Level_05_Soglasie", "Level_06" })
            {
                yield return SceneManager.LoadSceneAsync(scene); yield return null;
                var cycles = Object.FindAnyObjectByType<TimeCycleManager>();
                var ui = Object.FindAnyObjectByType<UIManager>();
                cycles.Game.SetState(GameState.LevelCompleted); yield return null;
                Assert.That(ui.State, Is.EqualTo(UIState.Completed), scene);
                Assert.That(ui.Complete.GetComponentInChildren<UIStrokeTitle>(), Is.Not.Null, scene);
                Assert.That(ui.Complete.Summary.text, Does.Contain(cycles.LevelName), scene);
                Assert.That(ui.Complete.NextLevel.gameObject.activeSelf, Is.EqualTo(
                    !string.IsNullOrEmpty(ui.Provider.Current.NextScene) && Application.CanStreamedLevelBeLoaded(ui.Provider.Current.NextScene)), scene);
            }
        }

        [UnityTest]
        public IEnumerator FinalLevelHidesNextAndCompactsRemainingCommands()
        {
            yield return SceneManager.LoadSceneAsync("Level_06"); yield return null;
            var cycles = Object.FindAnyObjectByType<TimeCycleManager>();
            var ui = Object.FindAnyObjectByType<UIManager>();
            cycles.Game.SetState(GameState.LevelCompleted);
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(ui.Complete.NextLevel.gameObject.activeSelf, Is.False);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(ui.Complete.Replay.gameObject));
            Canvas.ForceUpdateCanvases();
            var commands = (RectTransform)ui.Complete.Replay.transform.parent;
            var row = (RectTransform)ui.Complete.Replay.transform;
            var corners = new Vector3[4]; row.GetWorldCorners(corners);
            Assert.That(commands.InverseTransformPoint(corners[1]).y, Is.EqualTo(commands.rect.yMax).Within(.1f));
            yield return Capture(ui, "CompletedLastLevel");
            // Deliberately different fixture values ensure the result is driven by its snapshot.
            ui.Complete.Apply(new UISnapshot { Level = "Проверка результата", EchoesUsed = 3, Cycle = 7, NextScene = "Missing_scene" });
            Assert.That(ui.Complete.Summary.text, Does.Contain("Использовано Эхо: 3"));
            Assert.That(ui.Complete.Summary.text, Does.Contain("Временных циклов: 7"));
            Assert.That(ui.Complete.NextLevel.gameObject.activeSelf, Is.False);
            cycles.Game.EndSession();
        }

        static IEnumerator Capture(UIManager ui, string name)
        {
            var canvas = ui.GetComponent<Canvas>(); var source = Camera.main;
            var camera = new GameObject("Completion review").AddComponent<Camera>();
            camera.CopyFrom(source); camera.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            var mode = canvas.renderMode; var previousCamera = canvas.worldCamera;
            string original = JsonUtility.ToJson(UISettingsManager.Current);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = .5f;
                foreach (var sample in new[] { new Vector3(1920, 1080, 1), new Vector3(1280, 720, 1.25f), new Vector3(1920, 1200, .75f), new Vector3(3440, 1440, 1) })
                {
                    var settings = JsonUtility.FromJson<UISettingsData>(original); settings.Scale = sample.z;
                    UISettingsManager.Save(settings, false);
                    var texture = new RenderTexture((int)sample.x, (int)sample.y, 24); texture.Create();
                    try
                    {
                        camera.targetTexture = texture; yield return null; Canvas.ForceUpdateCanvases(); camera.Render();
                        var title = ui.Complete.GetComponentInChildren<UIStrokeTitle>();
                        Assert.That(title.Title, Is.EqualTo("УРОВЕНЬ ПРОЙДЕН"));
                        Assert.That(title.canvasRenderer.GetColor().a, Is.GreaterThan(0));
                        foreach (var control in ui.Complete.GetComponentsInChildren<Selectable>().Select(c => (RectTransform)c.transform)
                            .Concat(new[] { ui.Complete.Summary.rectTransform }))
                        {
                            var corners = new Vector3[4]; control.GetWorldCorners(corners);
                            foreach (var corner in corners)
                            {
                                var p = camera.WorldToScreenPoint(corner);
                                Assert.That(p.x, Is.InRange(0, sample.x), control.name + " x");
                                Assert.That(p.y, Is.InRange(0, sample.y), control.name + " y");
                            }
                        }
                        if (sample.z == 1 || sample.x == 1280)
                        {
                            var active = RenderTexture.active; RenderTexture.active = texture;
                            var image = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
                            image.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0); image.Apply();
                            Directory.CreateDirectory(Reports);
                            File.WriteAllBytes(Reports + "/" + name + "-" + texture.width + "x" + texture.height + ".png", image.EncodeToPNG());
                            RenderTexture.active = active; Object.Destroy(image);
                        }
                    }
                    finally { camera.targetTexture = null; texture.Release(); Object.Destroy(texture); }
                }
            }
            finally
            {
                canvas.renderMode = mode; canvas.worldCamera = previousCamera;
                UISettingsManager.Save(JsonUtility.FromJson<UISettingsData>(original), false); Object.Destroy(camera.gameObject);
            }
        }
        [UnityTearDown] public IEnumerator Cleanup() { Time.timeScale = 1; yield return null; }
    }
}
