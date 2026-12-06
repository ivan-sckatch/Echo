using System;
using UnityEngine;
using UnityEngine.InputSystem;
namespace EchoGame
{
    public enum GameState { Initializing, Playing, Paused, ResettingCycle, LevelCompleted, Timeline, Research }
    public sealed class GameManager : MonoBehaviour
    {
        public TimeCycleManager Cycles;
        public PlayerInteraction Interaction;
        public DiscoveryPulse DiscoveryPulse { get; private set; }
        public GameState State { get; private set; } = GameState.Initializing;
        public event Action<GameState> StateChanged;
        public event Action EscapeRequested;
        float resumeTimeScale = 1;
        GameState resumeState = GameState.Playing;
        void InitializeDiscoveryPulse()
        {
            if (!Cycles || !Cycles.Player) return;
            var rooms = EchoGame.DiscoveryPulse.SceneMarkers<ScanRoom>(gameObject.scene);
            if (rooms.Count == 0) return;
            var scanner = Cycles.Player.GetComponent<DiscoveryPulse>();
            if (!scanner) scanner = Cycles.Player.gameObject.AddComponent<DiscoveryPulse>();
            if (scanner.isActiveAndEnabled && scanner.Initialize(rooms)) DiscoveryPulse = scanner;
        }
        void Start()
        {
            InitializeDiscoveryPulse();
            if (Cycles.TimedPuzzle) Cycles.TimedPuzzle.Initialize();
            if (Cycles.ResearchLevel != null) Cycles.ResearchLevel.EnterResearch();
            else Cycles.Restart(true);
        }
        void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            bool fullReset = k.rKey.wasPressedThisFrame && (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed);
            if (Cycles.Introduction && (State == GameState.Playing || State == GameState.Research) &&
                (fullReset || k.backspaceKey.wasPressedThisFrame))
            {
                Cycles.Introduction.EnterResearch();
                return;
            }
            if (Cycles.ResearchLevel != null)
            {
                if (State == GameState.Research && k.rKey.wasPressedThisFrame)
                {
                    Cycles.ResearchLevel.StartCycle();
                    if (!Cycles.IsRecording) Cycles.ToggleRecording();
                    return;
                }
                if ((State == GameState.Playing || State == GameState.LevelCompleted) && k.backspaceKey.wasPressedThisFrame) { Cycles.ResearchLevel.EnterResearch(); return; }
                if (Cycles.TimedPuzzle && State == GameState.Timeline && k.deleteKey.wasPressedThisFrame) { Cycles.TimedPuzzle.DeleteLast(); return; }
                if (State == GameState.Research) Cycles.Player.Look();
            }
            if (Cycles.SecurityPuzzle && State == GameState.Timeline && k.deleteKey.wasPressedThisFrame) { Cycles.SecurityPuzzle.DeleteLast(); return; }
            if (Cycles.GeometryPuzzle && State == GameState.Timeline && k.deleteKey.wasPressedThisFrame) { Cycles.Echoes.RemoveLastFragment(); Cycles.Notify("Последняя запись удалена"); return; }
            if (k.escapeKey.wasPressedThisFrame)
            {
                if (EscapeRequested != null) EscapeRequested.Invoke();
                else TogglePause();
                return;
            }
            if (k.tabKey.wasPressedThisFrame && (State == GameState.Playing || State == GameState.Research || State == GameState.Timeline))
            { if (State == GameState.Timeline) Resume(); else SetState(GameState.Timeline); return; }
            bool pulsePressed = DiscoveryPulse && k.qKey.wasPressedThisFrame;
            if (pulsePressed && (State == GameState.Playing || State == GameState.Research) && !Cycles.Player.Immobilized)
                DiscoveryPulse.Emit(Cycles.Player);
            if (State != GameState.Playing) return;
            if (fullReset) Cycles.Restart(true, resetCheckpoint: false);
            else if (k.tKey.wasPressedThisFrame) Cycles.Restart(false);
            else if (k.rKey.wasPressedThisFrame || (!Cycles.Introduction && !DiscoveryPulse && k.qKey.wasPressedThisFrame)) Cycles.ToggleRecording();
            if (k.fKey.wasPressedThisFrame && Interaction) Interaction.TryInteract();
            if (State == GameState.Playing) Cycles.Player.Look();
        }
        static bool Frozen(GameState state) => state == GameState.Paused || state == GameState.Timeline || state == GameState.LevelCompleted;
        public void SetState(GameState state)
        {
            if (State == state) return;
            if (!Frozen(State) && Frozen(state)) resumeTimeScale = Time.timeScale > 0 ? Time.timeScale : 1;
            bool wasFrozen = Frozen(State);
            State = state;
            if (DiscoveryPulse && (state == GameState.ResettingCycle || state == GameState.LevelCompleted || state == GameState.Research))
                DiscoveryPulse.Clear();
            Time.timeScale = Frozen(state) ? 0 : wasFrozen ? resumeTimeScale : Time.timeScale > 0 ? Time.timeScale : 1;
            Cursor.lockState = state == GameState.Playing || state == GameState.Research ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = state != GameState.Playing && state != GameState.Research;
            StateChanged?.Invoke(state);
        }
        public void TogglePause()
        {
            if (State == GameState.Playing || State == GameState.Timeline || State == GameState.Research) { resumeState = Cycles.IsResearch ? GameState.Research : GameState.Playing; SetState(GameState.Paused); }
            else if (State == GameState.Paused) Resume();
        }
        public void Resume() { if (State == GameState.Timeline) SetState(Cycles.IsResearch ? GameState.Research : GameState.Playing); else if (State == GameState.Paused) SetState(resumeState); }
        public void Replay()
        {
            if (Cycles.Introduction) Cycles.Introduction.EnterResearch();
            else Cycles.Restart(true);
        }
        public void EndSession() { Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        void OnDestroy() => EndSession();
    }
}
