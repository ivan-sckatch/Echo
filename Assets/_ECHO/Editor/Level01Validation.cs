using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
[assembly: UnityEditor.TestTools.TestPlayerBuildModifier(typeof(EchoGame.Editor.Level01ArtCleanBuild))]
namespace EchoGame.Editor
{
    // Rebuild serialized URP runtime resources rather than reusing an incremental test-player cache.
    public sealed class Level01ArtCleanBuild : UnityEditor.TestTools.ITestPlayerBuildModifier
    {
        public BuildPlayerOptions ModifyOptions(BuildPlayerOptions options)
        {
            if (SessionState.GetString("EchoTestReport", "") == "Level01ArtWindows") options.options |= BuildOptions.CleanBuildCache;
            return options;
        }
    }
    // Small local test harness: menu commands also work in an already open Editor.
    [InitializeOnLoad]
    public static class Level01Validation
    {
        static TestRunnerApi runner;
        const string Request = "Temp/EchoValidation.request";
        static Level01Validation()
        {
            runner = ScriptableObject.CreateInstance<TestRunnerApi>();
            runner.RegisterCallbacks(new Results());
            EditorApplication.update += Poll;
        }
        static void Poll()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Request)) return;
            string command;
            try { command = File.ReadAllText(Request).Trim(); File.Delete(Request); }
            catch (IOException) { return; } // A request may still be being written by a local tool.
            if (command == "art01") Level01ArtBuilder.Apply();
            else if (command == "approvedmenus") EchoUIBuilder.ApplyMenuDesign();
            else if (command == "menuprefab") EchoUIBuilder.RefreshPrefabOnly();
            else if (command == "testapprovedmenus") Run(TestMode.PlayMode, "Echo.PlayTests", "ApprovedMenus", "^EchoGame.Tests.MenuDesignTests");
            else if (command == "testmenuui") Run(TestMode.PlayMode, "Echo.PlayTests", "MenuUIRegression", "^EchoGame.Tests.UITests");
            else if (command == "capsule01") Level01CapsuleBuilder.Apply();
            else if (command == "lighting01") Level01LightingBuilder.Apply();
            else if (command == "walltrial02") EchoWallModuleBuilder.Apply();
            else if (command == "capturewall02") EchoWallModuleBuilder.Capture();
            else if (command == "wallvariants02") EchoWallModuleBuilder.ApplyVariants();
            else if (command == "capturewallvariants02") EchoWallModuleBuilder.CaptureVariants();
            else if (command == "exportwalls01") EchoWallSetExporter.Export();
            else if (command == "exportfloors01") EchoWallSetExporter.ExportFloors();
            else if (command == "wallwear03") EchoWallWearBuilder.Apply();
            else if (command == "capturewallwear03") EchoWallWearBuilder.Capture();
            else if (command == "testwallwear03") Run(TestMode.PlayMode,"Echo.PlayTests","WallWear03","^EchoGame.Tests.Level03Tests");
            else if (command == "validatewallwear") EchoWallWearBuilder.Validate();
            else if (command == "exportassets") EchoWallSetExporter.ExportAll();
            else if (command == "ceilingtrial02") EchoCeilingModuleBuilder.Apply();
            else if (command == "captureceiling02") EchoCeilingModuleBuilder.Capture();
            else if (command == "repairdoorframes") DoorFrameRepair.Apply();
            else if (command == "framesbefore") DoorFrameRepair.CaptureBefore();
            else if (command == "framesafter") DoorFrameRepair.CaptureAfter();
            else if (command == "testframeresearch") Run(TestMode.PlayMode,"Echo.PlayTests","GlobalDoorFramesResearch","^EchoGame.Tests.Level04Tests.ResearchFreezesClockDisablesDevicesAndPreservesPreparation$");
            else if (command == "testglobalframes") Run(TestMode.PlayMode,"Echo.PlayTests","GlobalDoorFrames");
            else if (command == "editglobalframes") Run(TestMode.EditMode,"Echo.Tests","GlobalDoorFramesEdit","^EchoGame.Tests.DoorFrameGeometryTests");
            else if (command == "modularlevel03") Level03ModularBuilder.Apply();
            else if (command == "capturemodular03") Level03ModularBuilder.Capture();
            else if (command == "testmodular03") Run(TestMode.PlayMode,"Echo.PlayTests","Level03OwnModular","^EchoGame.Tests.Level03Tests");
            else if (command == "modularlevel02") Level02ModularBuilder.Apply();
            else if (command == "capturemodular02") Level02ModularBuilder.Capture();
            else if (command == "testmodular02") Run(TestMode.PlayMode,"Echo.PlayTests","Level02OwnModular","^EchoGame.Tests.Level02Tests");
            else if (command == "phasetrial02") EchoPhaseNodeBuilder.Apply();
            else if (command == "buildphases") { EchoPhaseNodeBuilder.BuildAssets(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Level02Builder.ScenePath); }
            else if (command == "capturephase02") EchoPhaseNodeBuilder.Capture();
            else if (command == "testphasemodules") Run(TestMode.EditMode,"Echo.Tests","PhaseModules","^EchoGame.Tests.PhaseNodePresentationTests");
            else if (command == "testphase02") Run(TestMode.PlayMode,"Echo.PlayTests","PhaseLevel02","^EchoGame.Tests.Level02Tests");
            else if (command == "swapdoors02") EchoDoorPlacement.Swap();
            else if (command == "testswapdoors02") Run(TestMode.PlayMode,"Echo.PlayTests","DoorSwapLevel02","^EchoGame.Tests.Level02Tests");
            else if (command == "doortrial02") EchoDoorModuleBuilder.Apply();
            else if (command == "builddoors") EchoDoorModuleBuilder.BuildAssets();
            else if (command == "capturedoors") EchoDoorModuleBuilder.Capture();
            else if (command == "testdoormodules") Run(TestMode.EditMode,"Echo.Tests","DoorModules","^EchoGame.Tests.DoorModuleTests");
            else if (command == "testdoors02") Run(TestMode.PlayMode,"Echo.PlayTests","DoorLevel02","^EchoGame.Tests.Level02Tests");
            else if (command == "floortrial02") EchoFloorModuleBuilder.Apply();
            else if (command == "capturefloor02") EchoFloorModuleBuilder.Capture();
            else if (command == "capture01") Level01ArtBuilder.Capture();
            else if (command == "testart01") Run(TestMode.PlayMode, "Echo.PlayTests", "Level01ArtPlayMode", "^EchoGame.Tests.Level01");
            else if (command == "playerart01")
            {
                SessionState.SetString("EchoTestReport", "Level01ArtWindows");
                runner.Execute(new ExecutionSettings(new Filter { testMode = TestMode.PlayMode, assemblyNames = new[] { "Echo.PlayTests" },
                    groupNames = new[] { "^EchoGame.Tests.Level01" }, targetPlatform = BuildTarget.StandaloneWindows64 }) { playerHeartbeatTimeout = 180 });
            }
            else if (command == "build") Level01Builder.Build();
            else if (command == "level02") Level02Builder.Build();
            else if (command == "level03") Level03Builder.Build();
            else if (command == "level03batch") Level03Builder.BuildBatch();
            else if (command == "level04batch") Level04Builder.BuildBatch();
            else if (command == "level05batch") Level05Builder.BuildBatch();
            else if (command == "signs05") Level05Builder.RemoveWorldSigns();
            else if (command == "levers05") Level05LeverUpgrade.Apply();
            else if (command == "upper05") Level05LeverUpgrade.ApplyUpper();
            else if (command == "testupper05") Run(TestMode.PlayMode, "Echo.PlayTests", "Level05Upper", "^EchoGame.Tests.Level05Tests");
            else if (command == "checkpointarrival05") Run(TestMode.PlayMode, "Echo.PlayTests", "Level05CheckpointArrival", "^EchoGame.Tests.Level05Tests");
            else if (command == "researchrecord") Run(TestMode.PlayMode, "Echo.PlayTests", "ResearchRecord", "^EchoGame.Tests.ResearchInspectionTests");
            else if (command == "testlevers05") Run(TestMode.PlayMode, "Echo.PlayTests", "Level05Levers", "^EchoGame.Tests.Level05Tests");
            else if (command == "regressionlevers05") Run(TestMode.PlayMode, "Echo.PlayTests", "Level05LeverRegression");
            else if (command == "recordinglevers05") Run(TestMode.EditMode, "Echo.Tests", "Level05LeverRecording", "^EchoGame.Tests.RecordingTests");
            else if (command == "scanner05") Run(TestMode.PlayMode, "Echo.PlayTests", "Level05Scanner", "^EchoGame.Tests.Level05Tests");
            else if (command == "reset05") Run(TestMode.PlayMode, "Echo.PlayTests", "Level05CheckpointReset", "^EchoGame.Tests.Level05Tests");
            else if (command == "play05") Run(TestMode.PlayMode, "Echo.PlayTests", "Level05PlayMode", "^EchoGame.Tests.Level05Tests");
            else if (command == "route05") Run(TestMode.PlayMode, "Echo.PlayTests", "Level05Route", "^EchoGame.Tests.Level05Tests.Complete");
            else if (command == "player05")
            {
                SessionState.SetString("EchoTestReport", "Level05Windows");
                runner.Execute(new ExecutionSettings(new Filter { testMode = TestMode.PlayMode, assemblyNames = new[] { "Echo.PlayTests" },
                    groupNames = new[] { "^EchoGame.Tests.Level05Tests" }, targetPlatform = BuildTarget.StandaloneWindows64 }) { playerHeartbeatTimeout = 180 });
            }
            else if (command == "edit05") Run(TestMode.EditMode, "Echo.Tests", "Level05EditMode");
            else if (command == "regression05") Run(TestMode.PlayMode, "Echo.PlayTests", "Level05Regression");
            else if (command == "preview04") Level04Builder.PreviewStart();
            else if (command == "inspection") ResearchInspectionBuilder.Apply();
            else if (command == "vision") Run(TestMode.PlayMode, "Echo.PlayTests", "Level04FloorVision", "^EchoGame.Tests.CameraVisionFloorTests");
            else if (command == "playerfloor")
            {
                SessionState.SetString("EchoTestReport", "Level04WindowsFloorVision");
                runner.Execute(new ExecutionSettings(new Filter { testMode = TestMode.PlayMode, assemblyNames = new[] { "Echo.PlayTests" },
                    groupNames = new[] { "^EchoGame.Tests.Level04Tests", "^EchoGame.Tests.ResearchInspectionTests", "^EchoGame.Tests.CameraVisionFloorTests" }, targetPlatform = BuildTarget.StandaloneWindows64 }) { playerHeartbeatTimeout = 180 });
            }
            else if (command == "playerinspection")
            {
                SessionState.SetString("EchoTestReport", "Level04WindowsInspection");
                runner.Execute(new ExecutionSettings(new Filter { testMode = TestMode.PlayMode, assemblyNames = new[] { "Echo.PlayTests" },
                    groupNames = new[] { "^EchoGame.Tests.Level04Tests", "^EchoGame.Tests.ResearchInspectionTests" }, targetPlatform = BuildTarget.StandaloneWindows64 }) { playerHeartbeatTimeout = 180 });
            }
            else if (command == "play04") Run(TestMode.PlayMode, "Echo.PlayTests", "Level04PlayMode", "^EchoGame.Tests.Level04Tests");
            else if (command == "regression04") Run(TestMode.PlayMode, "Echo.PlayTests", "Level04AllPlayMode");
            else if (command == "edit04") Run(TestMode.EditMode, "Echo.Tests", "Level04EditMode");
            else if (command == "windows04") Level04Builder.BuildPlayer();
            else if (command == "player04") PlayerTests04();
            else if (command == "hint-preview") Level03Builder.PreviewFragmentHint();
            else if (command == "windows") Level03Builder.BuildPlayer();
            else if (command == "player-tests") PlayerTests();
            else if (command == "ui") EchoUIBuilder.BuildAll();
            else if (command == "compact") EchoUIBuilder.ApplyCompactUI();
            else if (command == "edit") EditTests();
            else if (command == "play") PlayTests();
        }
        [MenuItem("Tools/ECHO/Validate/Edit Mode tests")]
        public static void EditTests() => Run(TestMode.EditMode, "Echo.Tests", "EditMode");
        [MenuItem("Tools/ECHO/Validate/Play Mode tests")]
        public static void PlayTests() => Run(TestMode.PlayMode, "Echo.PlayTests", "PlayMode");
        [MenuItem("Tools/ECHO/Validate/Level 03 Windows Player tests")]
        public static void PlayerTests()
        {
            Directory.CreateDirectory(Level03Builder.Reports); SessionState.SetString("EchoTestReport", "WindowsPlayMode");
            // This package exposes the public legacy platform on Filter and forwards it to ExecutionSettings.
            runner.Execute(new ExecutionSettings(new Filter { testMode = TestMode.PlayMode, assemblyNames = new[] { "Echo.PlayTests" },
                groupNames = new[] { "^EchoGame.Tests.Level03Tests" }, targetPlatform = BuildTarget.StandaloneWindows64 }) { playerHeartbeatTimeout = 180 });
        }
        static void Run(TestMode mode, string assembly, string report, string group = null)
        {
            Directory.CreateDirectory(Level03Builder.Reports);
            SessionState.SetString("EchoTestReport", report);
            runner.Execute(new ExecutionSettings(new Filter { testMode = mode, assemblyNames = new[] { assembly }, groupNames = group == null ? null : new[] { group } }));
        }
        static void PlayerTests04()
        {
            SessionState.SetString("EchoTestReport", "Level04WindowsPlayMode");
            runner.Execute(new ExecutionSettings(new Filter { testMode = TestMode.PlayMode, assemblyNames = new[] { "Echo.PlayTests" }, groupNames = new[] { "^EchoGame.Tests.Level04Tests" }, targetPlatform = BuildTarget.StandaloneWindows64 }) { playerHeartbeatTimeout = 180 });
        }
        class Results : ICallbacks
        {
            public void RunStarted(ITestAdaptor tests) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
            public void RunFinished(ITestResultAdaptor result)
            {
                string name = SessionState.GetString("EchoTestReport", "Tests");
                if (name == "Tests" && Application.isBatchMode &&
                    System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-testResults") >= 0) return;
                if(name=="WallWear03")
                {
                    Directory.CreateDirectory(EchoWallWearBuilder.Reports);
                    TestRunnerApi.SaveResultToFile(result,EchoWallWearBuilder.Reports+"/"+name+".xml");return;
                }
                if(name.StartsWith("GlobalDoorFrames"))
                {
                    Directory.CreateDirectory(DoorFrameRepair.Reports);
                    TestRunnerApi.SaveResultToFile(result,DoorFrameRepair.Reports+"/"+name+".xml");return;
                }
                if(name=="Level03OwnModular")
                {
                    Directory.CreateDirectory(Level03ModularBuilder.Reports);
                    TestRunnerApi.SaveResultToFile(result,Level03ModularBuilder.Reports+"/"+name+".xml");return;
                }
                if(name=="DoorSwapLevel02")
                {
                    Directory.CreateDirectory(EchoDoorPlacement.Reports);
                    TestRunnerApi.SaveResultToFile(result,EchoDoorPlacement.Reports+"/"+name+".xml");return;
                }
                if(name=="PhaseModules"||name=="PhaseLevel02")
                {
                    Directory.CreateDirectory(EchoPhaseNodeBuilder.Reports);
                    TestRunnerApi.SaveResultToFile(result,EchoPhaseNodeBuilder.Reports+"/"+name+".xml");
                    Debug.Log($"ECHO phase tests {name}: {result.PassCount} passed, {result.FailCount} failed.");return;
                }
                if(name=="DoorModules"||name=="DoorLevel02")
                {
                    Directory.CreateDirectory(EchoDoorModuleBuilder.Reports);
                    TestRunnerApi.SaveResultToFile(result,EchoDoorModuleBuilder.Reports+"/"+name+".xml");
                    Debug.Log($"ECHO door tests {name}: {result.PassCount} passed, {result.FailCount} failed.");return;
                }
                if(name=="Level02OwnModular")
                {
                    Directory.CreateDirectory(Level02ModularBuilder.Reports);
                    TestRunnerApi.SaveResultToFile(result,Level02ModularBuilder.Reports+"/Level02OwnModular.xml");
                    Debug.Log($"ECHO modular Level02: {result.PassCount} passed, {result.FailCount} failed.");
                    return;
                }
                string directory = name=="Level05CheckpointReset" ? "C:/Users/user/Desktop/4-ый курс/Диплом/.work-gdd/validation/2026-11-12-Level05-CheckpointReset" : name=="Level05Scanner" ? Level05Builder.ScannerReports : name.StartsWith("Level05") ? Level05Builder.Reports : name.StartsWith("Level01Art") ? Level01ArtBuilder.Reports : name.StartsWith("Level04") ? Level04Builder.Reports : Level03Builder.Reports;
                if(name.StartsWith("Level05Lever"))directory=Level05LeverUpgrade.Reports;
                if(name=="Level05Upper")directory=Level05LeverUpgrade.UpperReports;
                if(name=="Level05CheckpointArrival")directory="C:/Users/user/Desktop/4-ый курс/Диплом/.work-gdd/validation/2026-11-13-Level05-CheckpointArrival";
                if(name=="ResearchRecord")directory="C:/Users/user/Desktop/4-ый курс/Диплом/.work-gdd/validation/2026-11-12-ResearchRecord";
                if(name=="ApprovedMenus"||name=="MenuUIRegression")directory="C:/Users/user/Desktop/4-ый курс/Диплом/.work-gdd/validation/2026-11-27-MenuImplementation";
                Directory.CreateDirectory(directory);
                string path = directory + "/" + name + ".xml";
                TestRunnerApi.SaveResultToFile(result, path);
                Debug.Log($"ECHO tests: {result.PassCount} passed, {result.FailCount} failed. {path}");
            }
        }
    }
}
