using UnityEngine;
namespace EchoGame
{
    // Descriptions are derived from the live mechanism, so timings cannot drift from gameplay.
    public static class ResearchInspection
    {
        public static bool Describe(Collider hit, TimeCycleManager cycles, out string title, out string action)
        {
            title = action = "";
            if (cycles.PhysicsPuzzle)
            {
                var level=cycles.PhysicsPuzzle;
                var phase=hit.GetComponentInParent<PhaseNode>();
                if(phase){title=phase==level.BridgeNode ? "ФАЗОВЫЙ УЗЕЛ МОСТА" : "ТЕРМИНАЛ ШЛЮЗА";action=phase==level.BridgeNode ? "Поддерживает выдвижной мост непрерывным сигналом сканера." : "Подаёт непрерывный сигнал на выходной шлюз.";return true;}
                var mass=hit.GetComponentInParent<WeightedPressurePlate>();
                if(mass){title="ВЕСОВАЯ ПЛАТФОРМА";action=$"Реагирует на массу физических объектов. Порог: {mass.MinimumMass:0.#} кг.";return true;}
                var body=hit.GetComponentInParent<PhysicsResettable>();
                if(body){title=body==level.Cube ? "ФИЗИЧЕСКИЙ КУБ" : "ФИЗИЧЕСКИЙ ШАР";action=$"Масса {body.GetComponent<Rigidbody>().mass:0.#} кг. Подчиняется гравитации и столкновениям.";return true;}
                if(hit.GetComponentInParent<ReleaseGate>()){title="ЗАТВОР";action="Освобождает удерживаемый шар. Действие воспроизводится Эхо.";return true;}
                if(hit.GetComponentInParent<PhysicsChainRecovery>()){title="ВОССТАНОВЛЕНИЕ МЕХАНИЗМА";action="Возвращает физическую цепочку и подъёмник в исходное состояние.";return true;}
                if(hit.GetComponentInParent<MovingPlatform>()){title="ПОДЪЁМНИК";action="Перемещается по сигналу приёмной весовой платформы.";return true;}
                var geometry=hit.GetComponentInParent<GeometryMechanism>();
                if(geometry){title=geometry==level.Bridge ? "ВЫДВИЖНОЙ МОСТ" : "УДЕРЖИВАЮЩИЙ ЗАТВОР";action="Меняет положение по управляющему сигналу.";return true;}
                var exit=hit.GetComponentInParent<DoorController>();
                if(exit){title="ШЛЮЗ";action=exit==level.FinalDoor ? "Проверяет состояние приёмника, подъёмника и терминала." : "Управляется весовой платформой.";return true;}
            }
            if (cycles.GeometryPuzzle)
            {
                var terminal = hit.GetComponentInParent<GeometryTerminal>();
                if (terminal)
                {
                    title = terminal.Label.ToUpperInvariant();
                    action = terminal.Handle ? terminal.SequenceOrder>0 ? "Рычаг последовательной цепи. Состояние показывает рукоять и свет; отсчёт появляется после включения." :
                        "Рычаг переключает питание механизма. По окончании отсчёта возвращается в исходное положение. Действие записывается Эхо." : $"F — подаёт сигнал на {terminal.Window:0} с. Действие записывается Эхо.";
                    return true;
                }
                var mechanism = hit.GetComponentInParent<GeometryMechanism>();
                if (mechanism)
                {
                    var level=cycles.GeometryPuzzle;
                    title=mechanism==level.Middle[1] ? "ПОДВИЖНАЯ ПЕРЕГОРОДКА" :
                        mechanism==level.Lower[2] || mechanism==level.Middle[2] || mechanism==level.Upper[2] ? "ПОДЪЁМНАЯ СЕКЦИЯ" : "ВЫДВИЖНОЙ МОСТ";
                    action = mechanism == level.Lower[2]
                        ? "Поднимается, когда обе плиты нажаты и мосты выдвинуты."
                        : "Меняет положение по сигналу.";
                    return true;
                }
                var plate = hit.GetComponentInParent<PressurePlate>();
                if (plate) { title = "НАЖИМНАЯ ПЛАТФОРМА " + (plate==cycles.GeometryPuzzle.PlateA ? "A" : "B"); action = "Управляет мостом, пока на ней находится игрок или Эхо."; return true; }
                var phase = hit.GetComponentInParent<PhaseNode>();
                if (phase) { title = phase.DisplayName; action = $"ПКМ — активация {phase.ActivationSeconds:0.#} с. Подаёт сигнал на выходной шлюз."; return true; }
                if (hit.GetComponentInParent<DoorController>()==cycles.GeometryPuzzle.ExitDoor)
                { title="ВЫХОДНОЙ ШЛЮЗ";action="Открывается после активации финального фазового узла.";return true; }
                var checkpoints=cycles.GeometryPuzzle.Checkpoints;
                for(int i=0;i<checkpoints.CheckpointVisuals.Length;i++)
                    if(hit.GetComponent<Renderer>()==checkpoints.CheckpointVisuals[i])
                    { title="КОНТРОЛЬНАЯ ТОЧКА "+(i+1);action="Начинает новую временную петлю.";return true; }
            }
            if (cycles.TimedPuzzle && cycles.TimedPuzzle.BridgePlate)
            {
                var plate = cycles.TimedPuzzle.BridgePlate;
                if (hit.transform.IsChildOf(plate.transform))
                {
                    title = "ПЛИТА МОСТА";
                    action = "Поднимает мост, пока на плите стоит игрок или Эхо. Площадка за мостом фиксирует переход.";
                    return true;
                }
            }
            var button = hit.GetComponentInParent<PulseButton>();
            if (button)
            {
                int index = System.Array.IndexOf(cycles.TimedPuzzle.Buttons, button) + 1;
                title = cycles.TimedPuzzle.BridgePlate ? "КНОПКА ВЫХОДА" : "ИМПУЛЬСНАЯ КНОПКА · " + index;
                action = "F — открывает " + (cycles.TimedPuzzle.BridgePlate ? "выход" : "дверь " + index) +
                    (button.Door.LatchUntilReset ? " до сброса." : $" на {button.Door.Window:0.#} с.");
                if (button.Isolation) action += " Запирает вход в эту камеру до сброса.";
                return true;
            }
            var camera = hit.GetComponentInParent<SecurityCameraController>();
            if (camera)
            {
                title = "КАМЕРА НАБЛЮДЕНИЯ · " + (System.Array.IndexOf(cycles.SecurityPuzzle.Cameras, camera) + 1);
                action = "Захватывает первую видимую цель: игрока или эхо. Игрок остаётся до сброса, эхо — до конца фрагмента.";
                return true;
            }
            var node = hit.GetComponentInParent<PhaseNode>();
            if (node && cycles.PhasePuzzle)
            {
                var puzzle = cycles.PhasePuzzle;
                title = node.DisplayName;
                action = node == puzzle.HiddenNode
                    ? $"В цикле зарядка за {node.ActivationSeconds:0.#} с открывает первую дверь."
                    : $"В цикле игрок и Эхо держат сигналы A и B одновременно {puzzle.RequiredOverlap:0.#} с, чтобы открыть выход.";
                return true;
            }
            if (node && cycles.SecurityPuzzle)
            {
                bool exit = node == cycles.SecurityPuzzle.ExitNode;
                title = exit ? "ФАЗОВЫЙ УЗЕЛ ВЫХОДА" : "ФАЗОВЫЙ УЗЕЛ ПРОХОДА";
                action = $"В цикле: ПКМ — обнаружение {node.DiscoverySeconds:0.#} с, активация {node.ActivationSeconds:0.#} с. " +
                    (exit ? "Открывает выход до сброса." : "Открывает дверь прохода до сброса.");
                return true;
            }
            var door = hit.GetComponentInParent<DoorController>();
            if (!door) return false;
            if (cycles.TimedPuzzle)
            {
                for (int i = 0; i < cycles.TimedPuzzle.Doors.Length; i++)
                {
                    var timed = cycles.TimedPuzzle.Doors[i];
                    if (timed.Door != door) continue;
                    title = cycles.TimedPuzzle.BridgePlate ? "ВЫХОДНОЙ ШЛЮЗ" : "ИМПУЛЬСНАЯ ДВЕРЬ · " + (i + 1);
                    action = $"Открывается кнопкой {i + 1}" + (timed.LatchUntilReset ? " до сброса." : $" на {timed.Window:0.#} с, затем закрывается.");
                    return true;
                }
                foreach (var chamber in cycles.TimedPuzzle.Chambers)
                    if (chamber.Entrance == door)
                    { title = "ВХОД В КАМЕРУ"; action = "Закрывается после нажатия кнопки внутри. Сброс снова открывает вход."; return true; }
            }
            if (cycles.SecurityPuzzle)
            {
                bool exit = door == cycles.SecurityPuzzle.ExitDoor;
                title = exit ? "ДВЕРЬ ВЫХОДА" : "ДВЕРЬ ПРОХОДА";
                action = "В цикле открывается фазовым узлом " + (exit ? "выхода" : "прохода") + " до сброса.";
                return true;
            }
            return false;
        }
    }
}
