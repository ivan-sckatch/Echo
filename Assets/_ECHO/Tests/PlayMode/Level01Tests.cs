using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EchoGame.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace EchoGame.Tests
{
    public class Level01Tests
    {
        TimeCycleManager c;
        InputSettings.BackgroundBehavior previousBackground;
        InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
        static readonly WaitForFixedUpdate Step = new WaitForFixedUpdate();
        [UnitySetUp] public IEnumerator Load()
        {
            previousBackground = InputSystem.settings.backgroundBehavior;
            previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("Level_01");
            yield return null;
            c = Object.FindAnyObjectByType<TimeCycleManager>();
            Assert.That(c, Is.Not.Null);
            Time.timeScale = 8;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (c) c.Game.SetState(GameState.Playing);
            Time.timeScale = 1;
            InputSystem.settings.backgroundBehavior = previousBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            yield return null;
        }
        IEnumerator Walk(Vector3 target, int maximumSteps = 400)
        {
            var cc = c.Player.GetComponent<CharacterController>();
            for (int i = 0; i < maximumSteps; i++)
            {
                if (c.Game.State != GameState.Playing) yield break;
                var delta = target - c.Player.Feet; delta.y = 0;
                if (delta.magnitude < .12f) yield break;
                cc.Move(Vector3.ClampMagnitude(delta, c.Player.Speed * Time.fixedDeltaTime));
                yield return Step;
            }
        }
        IEnumerator WaitSeconds(float seconds)
        {
            int steps = Mathf.CeilToInt(seconds / Time.fixedDeltaTime);
            for (int i = 0; i < steps; i++) yield return Step;
        }
        [UnityTest] public IEnumerator CannotPassDoorAloneButOneEchoSolvesLevel()
        {
            c.Introduction.StartCycle();
            yield return Walk(new Vector3(6, 0, 9));
            yield return WaitSeconds(.5f);
            Assert.That(c.Puzzle.Plate.IsActive, Is.True);
            Assert.That(c.Puzzle.Door.State, Is.EqualTo(DoorState.Open));
            yield return Walk(new Vector3(0, 0, 16), 180);
            Assert.That(c.Player.Feet.z, Is.LessThan(13.6f), "Closed door must block the solo player");
            Assert.That(c.Game.State, Is.EqualTo(GameState.Playing));
            c.Restart(true); Time.timeScale = 8;
            yield return Walk(new Vector3(6, 0, 9));
            yield return WaitSeconds(14);
            c.SaveAndRestart(); Time.timeScale = 8;
            Assert.That(c.Echoes.Echoes.Count, Is.EqualTo(1));
            Assert.That(c.Player.Feet.z, Is.EqualTo(2).Within(.1f));
            yield return Walk(new Vector3(0, 0, 12));
            yield return WaitSeconds(1);
            Assert.That(c.Puzzle.Plate.IsActive, Is.True, "Recorded echo should hold the platform");
            yield return Walk(new Vector3(0, 0, 20));
            Assert.That(c.Game.State, Is.EqualTo(GameState.LevelCompleted));
            Assert.That(c.UsedEchoCount, Is.EqualTo(1));
            yield return UITests.CaptureShell(Object.FindAnyObjectByType<EchoGame.UI.UIManager>(), "LevelComplete");
            float finished = c.Elapsed;
            yield return null; yield return null;
            Assert.That(c.Elapsed, Is.EqualTo(finished));
        }
        [UnityTest] public IEnumerator TenCyclesLimitResetPauseAndExpiry()
        {
            c.Introduction.StartCycle();
            for (int i = 0; i < 10; i++)
            {
                yield return Walk(new Vector3(2, 0, 3));
                c.SaveAndRestart(); Time.timeScale = 8;
                Assert.That(c.Echoes.Echoes.Count, Is.EqualTo(1));
                c.Restart(false); Time.timeScale = 8;
                Assert.That(c.Elapsed, Is.Zero);
                Assert.That(c.Echoes.Echoes.Count, Is.EqualTo(1));
                yield return Step;
            }
            var oldest = c.Echoes.Echoes[0];
            Assert.That(c.Echoes.MaximumEchoes, Is.EqualTo(1));
            c.Game.SetState(GameState.Paused);
            float paused = c.Elapsed; Vector3 echoPosition = oldest.Feet;
            yield return null; yield return null;
            Assert.That(c.Elapsed, Is.EqualTo(paused)); Assert.That(oldest.Feet, Is.EqualTo(echoPosition));
            c.Game.Resume(); Time.timeScale = 8;
            yield return WaitSeconds(2);
            foreach (var echo in c.Echoes.Echoes) Assert.That(echo.IsActive, Is.False);
            c.Restart(false); Time.timeScale = 8;
            foreach (var echo in c.Echoes.Echoes) Assert.That(echo.IsActive, Is.True);
            c.Restart(true); Time.timeScale = 8;
            Assert.That(c.Echoes.Echoes.Count, Is.Zero); Assert.That(c.CycleNumber, Is.EqualTo(1));
            Assert.That(c.Puzzle.Plate.IsActive, Is.False); Assert.That(c.Puzzle.Door.State, Is.EqualTo(DoorState.Closed));
            yield return null;
            Assert.That(c.Echoes.Container.childCount, Is.Zero);
            yield return Walk(new Vector3(2, 0, 3));
            c.SaveAndRestart(); Time.timeScale = 8;
            Assert.That(c.Echoes.Echoes[0].Id, Is.EqualTo(1), "Full reset must restart echo numbering");
            Assert.That(c.CycleNumber, Is.EqualTo(2));
            c.Restart(false); Time.timeScale = 8;
            Assert.That(c.CycleNumber, Is.EqualTo(3), "Each restart is a temporal cycle, not a failed attempt");
            Assert.That(c.Echoes.Echoes[0].Id, Is.EqualTo(1));
        }
        [UnityTest] public IEnumerator AutoTimeoutAndSingleEchoReplacement()
        {
            c.Introduction.StartCycle();
            var record = new EchoRecording(new List<EchoFrame> { new EchoFrame(0, new Vector3(6, .1f, 9), 0, 0), new EchoFrame(2, new Vector3(6, .1f, 9), 0, 0) });
            c.Echoes.Add(record); var replaced = c.Echoes.Echoes[0]; c.Echoes.Add(record);
            Assert.That(c.Echoes.Echoes.Count, Is.EqualTo(1));
            Assert.That(c.Echoes.Echoes[0], Is.Not.SameAs(replaced));
            yield return Step;
            Assert.That(c.Puzzle.Plate.IsActive, Is.True);
            c.Echoes.Echoes[0].Evaluate(2);
            c.Puzzle.Plate.Evaluate(c.Player, c.Echoes);
            Assert.That(c.Puzzle.Plate.IsActive, Is.False);
            c.Restart(true); Time.timeScale = 8;
            c.Duration = 1;
            yield return Walk(new Vector3(2, 0, 2), 30);
            yield return WaitSeconds(1);
            Assert.That(c.CycleNumber, Is.GreaterThan(1));
            Assert.That(c.Echoes.Echoes.Count, Is.GreaterThanOrEqualTo(1));
        }
        [UnityTest] public IEnumerator KeyboardMovementJumpAndCycleCommands()
        {
            c.Introduction.StartCycle();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                yield return null;
                yield return WaitSeconds(.8f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                Assert.That(c.Player.Feet.z, Is.GreaterThan(4), "W should move the player forward");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                yield return null; yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return WaitSeconds(.12f);
                Assert.That(c.Player.Feet.y, Is.GreaterThan(.2f), "Space should jump");
                yield return WaitSeconds(1.5f);
                Assert.That(c.Player.Feet.y, Is.LessThan(.1f), "Gravity should return to floor");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
                yield return null; yield return null;
                Assert.That(c.Echoes.Echoes.Count, Is.EqualTo(1));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.T)); yield return null; yield return null;
                Assert.That(c.Echoes.Echoes.Count, Is.EqualTo(1));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape)); yield return null; yield return null;
                Assert.That(c.Game.State, Is.EqualTo(GameState.Paused));
                float paused = c.Elapsed;
                yield return null; yield return null;
                Assert.That(c.Elapsed, Is.EqualTo(paused));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape)); yield return null; yield return null;
                Assert.That(c.Game.State, Is.EqualTo(GameState.Playing));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift, Key.R)); yield return null; yield return null;
                Assert.That(c.Echoes.Echoes.Count, Is.Zero);
                Assert.That(c.Game.State, Is.EqualTo(GameState.Research));
                Assert.That(c.Player.Feet.z, Is.EqualTo(2).Within(.1f));
                var controller = c.Player.GetComponent<CharacterController>();
                controller.Move(Vector3.right * 30);
                Assert.That(c.Player.Feet.x, Is.LessThan(9.5f), "Outer wall must block movement");
                controller.Move(Vector3.up * 20);
                Assert.That(c.Player.Feet.y, Is.LessThan(2.3f), "Ceiling must prevent jumping over walls");
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        [UnityTest] public IEnumerator IntroductionKeepsTimeStoppedAndRecordsPlateContact()
        {
            var bridge = Object.FindAnyObjectByType<UIEventBridge>();
            var ui = Object.FindAnyObjectByType<UIManager>();
            var cable = Object.FindAnyObjectByType<ScanCable>();
            var plate = c.Puzzle.Plate;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                Assert.That(c.Game.State, Is.EqualTo(GameState.Research));
                Assert.That(ui.HUD.Timer.Clock.text, Is.EqualTo("ИССЛЕДОВАНИЕ"));
                Assert.That(ui.HUD.Timer.Cycle.text, Does.Contain("Q — сканировать").And.Contain("R — начать прохождение"));
                var controller = c.Player.GetComponent<CharacterController>();
                controller.Move(plate.transform.position - c.Player.Feet);
                yield return WaitSeconds(.3f);
                Assert.That(plate.Contains(c.Player.Feet), Is.True);
                Assert.That(plate.IsActive || c.Puzzle.Door.Command || c.IsRecording, Is.False);
                Assert.That(c.Elapsed, Is.Zero);
                Assert.That(c.CycleNumber, Is.Zero);
                Assert.That(cable.Segments.All(segment => !segment.enabled), Is.True);
                yield return Press(keyboard, Key.Q);
                yield return WaitSeconds(.7f);
                Assert.That(cable.Segments.Any(segment => segment.enabled), Is.True);
                yield return Press(keyboard, Key.Tab);
                Assert.That(c.Game.State, Is.EqualTo(GameState.Timeline));
                yield return Press(keyboard, Key.Tab);
                Assert.That(c.Game.State, Is.EqualTo(GameState.Research));
                yield return Press(keyboard, Key.Escape);
                Assert.That(c.Game.State, Is.EqualTo(GameState.Paused));
                ui.Pause.Restart.onClick.Invoke();
                Assert.That(c.Game.State, Is.EqualTo(GameState.Research));
                Assert.That(c.Elapsed, Is.Zero);
                Assert.That(cable.Segments.All(segment => !segment.enabled), Is.True);
                yield return Press(keyboard, Key.R);
                Assert.That(c.Game.State, Is.EqualTo(GameState.Playing));
                Assert.That(c.IsRecording, Is.True);
                Assert.That(c.CycleNumber, Is.EqualTo(1));
                Assert.That(c.Player.Feet.z, Is.EqualTo(c.Spawn.position.z).Within(.1f));
                Assert.That(ui.HUD.Recording.Status.text, Does.Contain("R — сохранить Эхо"));

                yield return Walk(plate.transform.position);
                yield return WaitSeconds(.5f);
                Assert.That(plate.IsActive, Is.True);
                Assert.That(cable.Segments.All(segment => !segment.enabled), Is.True);
                yield return Press(keyboard, Key.Q);
                yield return WaitSeconds(.5f);
                Assert.That(cable.Segments.Any(segment => segment.enabled), Is.True);
                yield return Press(keyboard, Key.R);
                var intervals = bridge.Current.Echoes.Single().Intervals.Where(interval => interval.HoldingPlate).ToArray();
                Assert.That(intervals.Length, Is.EqualTo(1));
                Assert.That(intervals[0].Start, Is.GreaterThan(0));
                Assert.That(intervals[0].End, Is.EqualTo(c.Echoes.Echoes[0].Recording.EndTime));
                Assert.That(ui.HUD.Schedule.GetComponentsInChildren<Transform>().Any(mark => mark.name == "Recorded plate contact"), Is.True);
                Assert.That(cable.Segments.All(segment => !segment.enabled), Is.True);
                yield return WaitSeconds(intervals[0].End + .5f);
                Assert.That(c.Echoes.Echoes[0].IsActive || plate.IsActive, Is.False);
                Assert.That(c.Puzzle.Door.State, Is.EqualTo(DoorState.Closed));
                yield return Press(keyboard, Key.Backspace);
                Assert.That(c.Game.State, Is.EqualTo(GameState.Research));
                Assert.That(c.Echoes.Echoes, Is.Empty);
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        [UnityTest] public IEnumerator ExitCountsOnTheSameStepTheRecordingAndCycleExpire()
        {
            c.Introduction.StartCycle();
            Time.timeScale = 1;
            c.Duration = Time.fixedDeltaTime;
            var exitPosition = c.Exit.transform.position;
            var controller = c.Player.GetComponent<CharacterController>();
            controller.enabled = false;
            controller.transform.position = exitPosition;
            controller.enabled = true;
            c.Echoes.Add(new EchoRecording(new List<EchoFrame>
            {
                new EchoFrame(0, c.Puzzle.Plate.transform.position, 0, 0),
                new EchoFrame(c.Duration, c.Puzzle.Plate.transform.position, 0, 0)
            }));
            yield return Step;
            Assert.That(c.Game.State, Is.EqualTo(GameState.LevelCompleted));
            Assert.That(c.Elapsed, Is.EqualTo(c.Duration));
            Assert.That(c.Echoes.Echoes[0].IsActive, Is.False);
            Object.FindAnyObjectByType<UIManager>().Complete.Replay.onClick.Invoke();
            Assert.That(c.Game.State, Is.EqualTo(GameState.Research));
            Assert.That(c.Echoes.Echoes, Is.Empty);
        }

        static IEnumerator Press(Keyboard keyboard, Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }
    }
}

