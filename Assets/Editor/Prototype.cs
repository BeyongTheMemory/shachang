using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Shachang;

public static class Prototype
{
    const string ScenePath = "Assets/Scenes/Jieting.unity";

    public static void Setup()
    {
        if (!File.Exists(ScenePath)) {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(19, 29, 33, 255);
            camera.orthographic = true;
            camera.gameObject.AddComponent<Jieting>();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.productName = "沙场 · 街亭";
        PlayerSettings.companyName = "Shachang";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.defaultScreenWidth = 405;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.defaultWebScreenWidth = 405;
        PlayerSettings.defaultWebScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        AssetDatabase.SaveAssets();
    }

    [MenuItem("沙场/构建 Mac 试玩版")]
    public static void Build()
    {
        Setup();
        UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64ARM64;
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, "Builds/Jieting.app",
            BuildTarget.StandaloneOSX, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Mac build failed");
    }
}
