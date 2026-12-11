using System.Collections.Generic;
using UnityEngine;
namespace EchoGame
{
    public sealed class Level06Controller : MonoBehaviour, ICycleResettable, IResearchLevel
    {
        public TimeCycleManager Cycles;
        public GeometryCheckpointManager Checkpoints;
        public int ActiveCheckpoint => Checkpoints ? Checkpoints.ActiveCheckpoint : 0;
        public PhysicsResettable Cube, Ball;
        public PhysicsCarry Carry;
        public WeightedPressurePlate TutorialPlate, Receiver;
        public DoorController TutorialDoor, FinalDoor;
        public PhaseNode BridgeNode, Terminal;
        public GeometryMechanism Bridge;
        public ReleaseGate Release;
        public MechanicalPusher Pusher;
        public MovingPlatform Platform;
        public GameObject ResearchRamp;
        public bool IsResearch { get; private set; }
        public void EnterResearch()
        {
            bool auto = Cycles.AutoStartRecording;
            Cycles.AutoStartRecording = false;
            Cycles.Restart(false, false);
            Cycles.AutoStartRecording = auto;
            IsResearch = true; Cycles.Echoes.Evaluate(-1);
            Cube.Body.isKinematic = true; Ball.Body.isKinematic = true;
            TutorialDoor.SetCommand(true); TutorialDoor.Tick(10, Cycles.Player.Feet);
            FinalDoor.SetCommand(true); FinalDoor.Tick(10, Cycles.Player.Feet);
            Bridge.SetCommand(true); Bridge.Tick(10);
            if (ResearchRamp) ResearchRamp.SetActive(true);
            Cycles.Game.SetState(GameState.Research);
            Physics.SyncTransforms();
        }
        public void StartCycle() { IsResearch = false; Cycles.Restart(false); }
        public void ResearchTick(float dt) { Cycles.Player.Simulate(dt); Cycles.Scanning.Analyze(); }
        public float BridgeEntry = 24, BridgeEnd = 29, UpperEntry = 48;
        readonly HashSet<int> invalid = new HashSet<int>(), crossedBridge = new HashSet<int>(), rodePlatform = new HashSet<int>();
        readonly Dictionary<int, float> blocked = new Dictionary<int, float>();
        Vector3 savedCubePosition;
        Quaternion savedCubeRotation;
        public void PrepareReset(bool full) { if (Checkpoints) Checkpoints.ResetState(full); }
        public bool IsRouteValid(EchoPlayback echo) => !invalid.Contains(echo.Id);
        public void PrepareStep(float dt)
        {
            Platform.Tick(Receiver.IsActive, dt);
            foreach (var echo in Cycles.Echoes.Echoes)
            {
                if (!echo.IsActive) continue;
                var p = echo.Feet;
                bool unavailable = ActiveCheckpoint == 0 && p.z > 4.5f && !crossedBridge.Contains(echo.Id) && TutorialDoor.State != DoorState.Open;
                if (ActiveCheckpoint < 2 && p.z > BridgeEntry + .3f && p.z < BridgeEnd - .3f)
                {
                    unavailable |= !Bridge.AtTarget;
                    if (!unavailable) crossedBridge.Add(echo.Id);
                }
                if (p.z > 41.3f && p.z < UpperEntry && p.y > .25f)
                {
                    unavailable |= !Receiver.IsActive || Vector3.Distance(p, Platform.transform.position + Vector3.up * .25f) > 2.6f;
                    if (!unavailable) rodePlatform.Add(echo.Id);
                }
                float duration = blocked.TryGetValue(echo.Id, out var previous) ? previous : 0;
                blocked[echo.Id] = unavailable ? duration + dt : 0;
                if (blocked[echo.Id] > .6f) invalid.Add(echo.Id);
            }
        }
        public bool CanEchoSignal(EchoPlayback echo, PhaseNode node)
            => !invalid.Contains(echo.Id) && (node != Terminal || (ActiveCheckpoint >= 2 || crossedBridge.Contains(echo.Id)) && rodePlatform.Contains(echo.Id) && Receiver.IsActive && Platform.AtTarget);
        public void Tick(float dt)
        {
            foreach (var echo in Cycles.Echoes.Echoes) echo.ReplayEvents(Cycles.Elapsed, Replay);
            Carry.Tick();
            TutorialPlate.Evaluate(); Receiver.Evaluate();
            TutorialDoor.SetCommand(ActiveCheckpoint > 0 || TutorialPlate.IsActive); TutorialDoor.Tick(dt, Cycles.Player.Feet);
            Bridge.SetCommand(BridgeNode.IsSignaling); Bridge.Tick(dt);
            Release.Gate.Tick(dt); Pusher.Tick(Release.Released);
            FinalDoor.SetCommand(Receiver.IsActive && Platform.AtTarget && Terminal.IsSignaling);
            FinalDoor.Tick(dt, Cycles.Player.Feet);
            if (Ball.Body.position.y < Ball.RecoveryHeight) RecoverChain();
            if (Cube.Body.position.y < Cube.RecoveryHeight) { Carry.Drop(); Cube.ResetCycle(); }
            if (Checkpoints)
            {
                Checkpoints.Tick(dt);
                var feet = Cycles.Player.Feet;
                if (ActiveCheckpoint == 0 && Checkpoints.ContainsNext(feet))
                {
                    savedCubePosition = Cube.Body.position;
                    savedCubeRotation = Cube.Body.rotation;
                }
                Checkpoints.TryActivateNext(feet);
            }
        }
        public void Replay(EchoPlayback echo, RecordedInteraction action)
        {
            if (!echo.IsActive || invalid.Contains(echo.Id)) return;
            var frame = echo.Recording.Sample(action.Time);
            var direction = action.Direction.sqrMagnitude > .5f ? action.Direction : Quaternion.Euler(0, frame.Yaw, 0) * Quaternion.Euler(frame.Pitch, 0, 0) * Vector3.forward;
            if (action.TargetId == Carry.StableId && action.Kind == InteractionKind.Drop) { Carry.Release(echo); return; }
            var target = InteractionAccess.Trace(frame.Position + Vector3.up * 1.65f, direction, Cycles.Game.Interaction.Range, Cycles.Game.Interaction.Mask);
            if (target is PhysicsCarry carry && carry == Carry && carry.StableId == action.TargetId && action.Kind == InteractionKind.Grab)
            { if (carry.Grab(echo)) Cycles.MarkEchoUsed(echo.Id); }
            if (action.Kind != InteractionKind.Press || (ActiveCheckpoint < 2 && !crossedBridge.Contains(echo.Id))) return;
            if (target is ReleaseGate gate && gate == Release && gate.RecordingId == action.TargetId)
            { gate.Release(); Cycles.MarkEchoUsed(echo.Id); }
            else if (target is PhysicsChainRecovery recovery && recovery.Level == this && recovery.RecordingId == action.TargetId)
            { recovery.Interact(); Cycles.MarkEchoUsed(echo.Id); }
        }
        public void RecoverChain()
        {
            Ball.ResetCycle(); Release.ResetCycle(); Pusher.ResetCycle(); Receiver.ResetCycle();
            Platform.ResetCycle(); FinalDoor.SetCommand(false);
            Terminal.ResetNode(); Physics.SyncTransforms();
        }
        public void ResetCycle()
        {
            IsResearch = false; if (ResearchRamp) ResearchRamp.SetActive(false);
            Carry.Drop(); Cube.ResetCycle(); Ball.ResetCycle(); TutorialPlate.ResetCycle(); Receiver.ResetCycle();
            TutorialDoor.ResetMechanism(); FinalDoor.ResetMechanism();
            if (ActiveCheckpoint == 0) Bridge.ResetMechanism();
            else
            {
                Cube.Body.position = savedCubePosition; Cube.Body.rotation = savedCubeRotation;
                Cube.transform.SetPositionAndRotation(savedCubePosition, savedCubeRotation);
                Cube.Body.Sleep(); TutorialDoor.SetCommand(true); TutorialDoor.Tick(10, Cycles.Player.Feet);
            }
            Release.ResetCycle(); Pusher.ResetCycle(); Platform.ResetCycle();
            invalid.Clear(); crossedBridge.Clear(); rodePlatform.Clear(); blocked.Clear();
        }
    }
}
