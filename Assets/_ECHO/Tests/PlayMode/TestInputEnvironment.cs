using NUnit.Framework;
using UnityEngine.InputSystem;
namespace EchoGame.Tests
{
    // Virtual devices need the same routing in an unattended batch editor as a focused Game view.
    [SetUpFixture]
    public sealed class TestInputEnvironment
    {
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editorInput;
        [OneTimeSetUp] public void EnableVirtualDevices()
        {
            background=InputSystem.settings.backgroundBehavior;
            editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }
        [OneTimeTearDown] public void RestoreInputSettings()
        {
            InputSystem.settings.backgroundBehavior=background;
            InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;
        }
    }
}
