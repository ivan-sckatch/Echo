using UnityEngine;

namespace EchoGame
{
    public sealed class Level01Introduction : MonoBehaviour, IResearchLevel
    {
        public TimeCycleManager Cycles;
        public bool IsResearch { get; internal set; }

        public void EnterResearch() => Cycles.Restart(true, countCycle: false, enterResearch: true);
        public void StartCycle() => Cycles.Restart(false);
        public void ResearchTick(float dt) => Cycles.Player.Simulate(dt);
    }
}
