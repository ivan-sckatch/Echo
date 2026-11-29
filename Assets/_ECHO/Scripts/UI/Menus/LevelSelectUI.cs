using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace EchoGame.UI
{
    public sealed class LevelSelectUI : MonoBehaviour
    {
        public UIPanelMotion Motion;
        public Button FirstLevel, SecondLevel, ThirdLevel, FourthLevel, FifthLevel, SixthLevel, Back;
        public void Bind(UIManager ui)
        {
            BindLevel(FirstLevel, "Level_01"); BindLevel(SecondLevel, "Level_02");
            BindLevel(ThirdLevel, "Level_03"); BindLevel(FourthLevel, "Level_04");
            BindLevel(FifthLevel, "Level_05_Soglasie");
            BindLevel(SixthLevel, "Level_06");
            Back.onClick.AddListener(ui.Back);
        }
        static void BindLevel(Button button, string scene)
        {
            if (!button) return;
            button.gameObject.SetActive(Application.CanStreamedLevelBeLoaded(scene));
            button.onClick.AddListener(() => SceneManager.LoadScene(scene));
        }
    }
}
