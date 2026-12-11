using System.Collections.Generic;
using EchoGame.UI;
using UnityEngine;
namespace EchoGame
{
    public sealed class Level03Controller : MonoBehaviour, IUIContextSource, IResearchLevel
    {
        public TimeCycleManager Cycles;
        public PulseButton[] Buttons;
        public TimedDoor[] Doors;
        public ChamberIsolation[] Chambers;
        public PressurePlate BridgePlate;
        public BoxCollider BridgeDeck;
        public BoxCollider BridgeLanding;
        public DoorController BridgeGate;
        public TMPro.TMP_Text[] FragmentSignals;
        public bool BridgeLatched { get; private set; }
        public bool HoldingBridgePlate => BridgePlate && BridgePlate.Contains(Cycles.Player.Feet);
        float bridgeFragmentEnd = -1;
        public bool IsResearch { get; internal set; }
        public Material ScannerMaterial;
        ScanVisualController scanVisual;
        PulseButton lastAnalysis;
        void OnEnable() { if (Cycles && Cycles.Game) Cycles.Game.StateChanged += OnState; }
        void OnDisable() { if (Cycles && Cycles.Game) Cycles.Game.StateChanged -= OnState; if (scanVisual) scanVisual.Hide(); }
        void OnState(GameState state) { if (state != GameState.Playing && state != GameState.Research && scanVisual) scanVisual.Hide(); }
        public EchoLimitModel LimitModel => EchoLimitModel.ConcurrentEchoLimit;
        public int ConcurrentEchoCapacity => 1;
        public int ActiveEchoCount { get { int n = 0; foreach (var e in Cycles.Echoes.Echoes) if (e.IsActive) n++; return n; } }
        public RecordingRejection CurrentRejection { get; private set; }
        readonly Dictionary<string, PulseButton> registry = new Dictionary<string, PulseButton>();
        public void Initialize()
        {
            registry.Clear(); foreach (var b in Buttons)
            {
                if (string.IsNullOrEmpty(b.StableId) || registry.ContainsKey(b.StableId)) throw new System.InvalidOperationException("Duplicate/empty button ID");
                registry.Add(b.StableId, b);
            }
        }
        public void EnterResearch() => Cycles.Restart(false, countCycle: false, enterResearch: true);
        public void StartCycle() => Cycles.Restart(false);
        public void ResetMechanisms()
        {
            if (scanVisual) scanVisual.Hide();
            CurrentRejection = null; foreach (var d in Doors) d.ResetDoor(); foreach (var b in Buttons) b.ResetButton();
            if (Chambers != null) foreach (var chamber in Chambers) chamber.ResetChamber();
            if (BridgePlate)
            {
                BridgeLatched = false;
                bridgeFragmentEnd = -1;
                BridgePlate.SetActive(false);
                BridgeGate.ResetMechanism();
                SetBridgeDeck(IsResearch);
                if (IsResearch)
                {
                    BridgeGate.SetCommand(true);
                    BridgeGate.Tick(BridgeGate.OpenSeconds, Cycles.Player.Feet);
                }
                RefreshFragmentSignals();
            }
        }
        public void Reject(string reason, float start, float end, int id)
        { CurrentRejection = new RecordingRejection { Reason = reason, Start = start, End = end, RecordingId = id }; Cycles.Notify(reason + $" · Эхо {id:00}: {start:0.0}–{end:0.0} с"); }
        public void Replay(EchoPlayback echo, RecordedInteraction action)
        {
            if (action.Kind != InteractionKind.Press || !registry.TryGetValue(action.TargetId, out var button)) return;
            var f = echo.Recording.Sample(action.Time);
            var direction = Quaternion.Euler(f.Pitch, f.Yaw, 0) * Vector3.forward;
            var access = Cycles.Game.Interaction;
            var origin = f.Position + Quaternion.Euler(0, f.Yaw, 0) * Cycles.Player.View.localPosition;
            if (!ReferenceEquals(InteractionAccess.Trace(origin, direction, access.Range, access.Mask), button)) return;
            int before = button.PressCount; button.Press(action.Time); if (button.PressCount > before) Cycles.MarkEchoUsed(echo.Id);
        }
        public void Tick(float dt)
        {
            if (BridgePlate) TickBridge(dt);
            Analyze();
            foreach (var d in Doors) d.Tick(Cycles.Elapsed, dt, Cycles.Player.Feet);
            if (Chambers != null) foreach (var chamber in Chambers) chamber.Tick(dt);
            foreach (var b in Buttons) b.Refresh(Cycles.Elapsed);
        }

        void TickBridge(float dt)
        {
            // Movement precedes this tick. Count arrival while the previous deck pose still applies.
            if (BridgeGate.Command && BridgeLanding.bounds.Contains(Cycles.Player.Feet)) BridgeLatched = true;
            BridgePlate.Evaluate(Cycles.Player, Cycles.Echoes);
            foreach (var echo in Cycles.Echoes.Echoes)
            {
                if (!echo.IsActive || !BridgePlate.Contains(echo.Feet)) continue;
                Cycles.MarkEchoUsed(echo.Id);
                foreach (var fragment in echo.Recording.Fragments)
                    if (fragment.IsActiveAt(Cycles.Elapsed)) bridgeFragmentEnd = fragment.EndTime;
            }
            bool deployed = BridgeLatched || BridgePlate.IsActive;
            SetBridgeDeck(deployed);
            BridgeGate.SetCommand(deployed);
            BridgeGate.Tick(dt, Cycles.Player.Feet);
            RefreshFragmentSignals();
        }

        void SetBridgeDeck(bool deployed)
        {
            var position = BridgeDeck.transform.localPosition;
            position.y = deployed ? -.16f : -1.65f;
            BridgeDeck.transform.localPosition = position;
            BridgeDeck.enabled = deployed;
        }

        void RefreshFragmentSignals()
        {
            string text = IsResearch ? "МОСТ · ОТКРЫТ\nДля осмотра" :
                bridgeFragmentEnd < 0 ? "МОСТ · ЖДЁТ ФРАГМЕНТ" :
                Cycles.Elapsed < bridgeFragmentEnd ? "ЭХО ВОСПРОИЗВОДИТСЯ\nДождись конца фрагмента" :
                "ФРАГМЕНТ ЗАВЕРШЁН\nМожно начать следующую запись";
            foreach (var signal in FragmentSignals)
                if (signal && signal.text != text) signal.text = text;
        }
        public void ResearchTick(float dt)
        {
            Cycles.Player.Simulate(dt);
            Analyze();
        }
        void Analyze()
        {
            if (!scanVisual) scanVisual = ScanVisualController.Create(transform, "Analysis scanner", ScannerMaterial, .02f);
            var scanner = Cycles.Player.Scanner;
            var scan = scanner.ReadInput();
            scanner.Inspect(Cycles);
            Vector3 end = scan.Origin + scan.Direction * scanner.Range;
            PulseButton target = null;
            if (ScanDetector.Raycast(scan, scanner.Range, ~0, QueryTriggerInteraction.Ignore, scanner.transform, out var hit))
            {
                end = hit.point; target = hit.collider.GetComponentInParent<PulseButton>();
                if (!IsResearch && target && target != lastAnalysis) Cycles.Notify($"АНАЛИЗ · {target.Door.DoorLabel}: " + (target.Door.LatchUntilReset ? "открытие до сброса" : $"окно {target.Door.Window:0} с") + ". Камера изолируется.");
            }
            lastAnalysis = target; scanVisual.Render(scan, end, target);
        }
        public void DeleteLast()
        { if (Cycles.Echoes.Echoes.Count > 0) { Cycles.Echoes.RemoveLastFragment(); Cycles.Notify("Последний фрагмент удалён."); } }
    }
}
