#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RealDrive.Editor
{
    [InitializeOnLoad]
    public sealed class BuildBootstrap : IPreprocessBuildWithReport
    {
        const string ScenePath = "Assets/Scenes/Bootstrap.unity";

        static BuildBootstrap()
        {
            EditorApplication.delayCall += EnsureSceneReady;
        }

        static void EnsureSceneReady()
        {
            // Unity may still be importing assets when InitializeOnLoad fires.
            // Re-queue instead of silently abandoning automatic scene creation.
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += EnsureSceneReady;
                return;
            }

            try
            {
                if (!File.Exists(ScenePath)) DemoSceneBuilder.CreateDemoScene();
                if (File.Exists(ScenePath)) RegisterScene();
                else Debug.LogError("REAL DRIVE: the bootstrap scene could not be generated: " + ScenePath);
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        static void RegisterScene()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        public int callbackOrder => -1000;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (!File.Exists(ScenePath)) DemoSceneBuilder.CreateDemoScene();
            RegisterScene();
            if (report.summary.platform == BuildTarget.Android) ApplyAndroidPlayerSettings();
            Debug.Log("REAL DRIVE: race scene verified and added to Build Settings.");
        }

        [MenuItem("Tools/REAL DRIVE/Prepare Android Build")]
        public static void PrepareAndroidBuild()
        {
            if (!File.Exists(ScenePath)) DemoSceneBuilder.CreateDemoScene();
            RegisterScene();
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            ApplyAndroidPlayerSettings();
            Debug.Log("REAL DRIVE Android build is prepared (landscape, ARM64).");
        }

        static void ApplyAndroidPlayerSettings()
        {
            PlayerSettings.productName = "REAL DRIVE";
            PlayerSettings.applicationIdentifier = "com.realdrive.mobile";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.bundleVersion = "10.4";
            PlayerSettings.Android.bundleVersionCode = 104;
        }
    }
}
#endif
