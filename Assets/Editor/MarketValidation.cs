using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class MarketValidation
{
    static MarketValidation()
    {
        EditorApplication.update += Poll;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("MarketValidation", false))
                new GameObject("Market validation (temporary)").AddComponent<MarketPlayValidation>();
            if (state == PlayModeStateChange.EnteredEditMode) SessionState.SetBool("MarketValidation", false);
        };
    }

    private static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists("Tools/market-validate.request") || File.Exists("Tools/market-polish.request")) return;
        File.Delete("Tools/market-validate.request");
        bool buildOnly = File.Exists("Tools/market-build-only.request");
        File.Delete("Tools/market-build-only.request");
        Directory.CreateDirectory("Validation");
        try
        {
            var scene = MarketSceneSafety.OpenPreservingChanges();
            EditorSceneManager.SaveScene(scene);
            if (UnityEngine.Object.FindFirstObjectByType<MarketLevelSettings>() == null) throw new Exception("Market upgrade missing");
            if (!File.Exists("Tools/market-play-only.request"))
            {
                Directory.CreateDirectory("Builds/Market");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes = System.Array.ConvertAll(System.Array.FindAll(EditorBuildSettings.scenes, s => s.enabled), s => s.path),
                    locationPathName = "Builds/Market/LAST RAIL.exe", target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.Development });
                File.WriteAllText("Validation/Build.txt", $"{report.summary.result}\nErrors: {report.summary.totalErrors}\nWarnings: {report.summary.totalWarnings}\nTime: {report.summary.totalTime}\nUnity: {Application.unityVersion}");
                if (report.summary.result != BuildResult.Succeeded) return;
                if (buildOnly) return;
            }
            else File.Delete("Tools/market-play-only.request");
            SessionState.SetBool("MarketValidation", true);
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            SetGameResolution();
            EditorApplication.isPlaying = true;
        }
        catch (Exception e) { Debug.LogException(e); File.WriteAllText("Validation/Failure.txt", e.ToString()); }
    }

    private static void SetGameResolution()
    {
        var assembly = typeof(Editor).Assembly;
        var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
        var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var sizes = singleton.GetProperty("instance").GetValue(null);
        var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeGroupType"), "Standalone") });
        var sizeType = assembly.GetType("UnityEditor.GameViewSize");
        var modeType = assembly.GetType("UnityEditor.GameViewSizeType");
        var size = Activator.CreateInstance(sizeType, new object[] { Enum.ToObject(modeType, 1), 1280, 720, "LAST RAIL Validation" });
        group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
        int count = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
        var viewType = assembly.GetType("UnityEditor.GameView");
        var view = EditorWindow.GetWindow(viewType);
        viewType.GetProperty("selectedSizeIndex", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).SetValue(view, count - 1);
        view.Focus();
    }
}
