using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace EchoGame.Tests
{
    public class Level01ModularTests
    {
        [UnityTest]
        public IEnumerator AcceptedFinishKeepsPuzzleAndArchiveOutOfCampaign()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("Level_01"); yield return null;
            var root = GameObject.Find("ECHO Modular Level01").transform;
            Assert.That(root, Is.Not.Null);
            Assert.That(root.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(root.Find("Floor").childCount, Is.EqualTo(80));
            Assert.That(root.Find("Ceiling").childCount, Is.EqualTo(80));
            foreach (Transform t in root.Find("Floor"))
            {
                Assert.That(t.name, Does.StartWith("ECHO_Floor_"));
                Assert.That(t.lossyScale, Is.EqualTo(Vector3.one));
            }
            foreach (Transform t in root.Find("Ceiling"))
            {
                Assert.That(t.name, Does.StartWith("ECHO_Ceiling_"));
                Assert.That(t.lossyScale, Is.EqualTo(Vector3.one));
            }
            var cycles = Object.FindAnyObjectByType<TimeCycleManager>();
            Assert.That(cycles.Puzzle.Plate.transform.position, Is.EqualTo(new Vector3(6, 0, 9)));
            Assert.That(cycles.Puzzle.Door.transform.position, Is.EqualTo(new Vector3(0, 0, 14)));
            Assert.That(cycles.Puzzle.Door.Panel.name, Is.EqualTo("Moving carrier"));
            Assert.That(cycles.Echoes.MaximumEchoes, Is.EqualTo(1));
            Assert.That(Application.CanStreamedLevelBeLoaded("Level_01_PreModular"), Is.False);
#if UNITY_EDITOR
            const string archive = "Assets/_ECHO/Scenes/Archive/Level_01_PreModular.unity";
            var entry = EditorBuildSettings.scenes.Single(s => s.path == archive);
            Assert.That(entry.enabled, Is.False);
            Assert.That(AssetDatabase.AssetPathToGUID(archive), Is.Not.EqualTo(AssetDatabase.AssetPathToGUID("Assets/_ECHO/Scenes/Levels/Level_01.unity")));
#endif
            cycles.Game.SetState(GameState.Playing);
        }
    }
}
