#if UNITY_EDITOR
using System;
using System.IO;
using Minecraft.Mission.Save;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Creates the MissionSlice scene in code (so no hand-made scene file is needed) and
/// builds it for Windows 64-bit. GameCI calls BuildWindows through buildMethod and
/// passes -customBuildPath. Locally:
///   Unity -batchmode -quit -projectPath "<project>" -executeMethod MissionSliceBuild.BuildWindows
/// </summary>
public static class MissionSliceBuild
{
    public const string ScenePath = "Assets/Scenes/MissionSlice.unity";
    private const string DefaultOutput = "Builds/Windows/MissionSlice.exe";

    [MenuItem("MissionSlice/Create Scene")]
    public static void CreateScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var go = new GameObject("Mission");
        var mission = go.AddComponent<MissionStateMachine>();
        var controller = go.AddComponent<MissionSaveController>();
        var menu = go.AddComponent<ResumeMenu>();

        Assign(controller, "mission", mission);
        Assign(menu, "mission", mission);
        Assign(mission, "saver", controller);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }

    public static void BuildWindows()
    {
        CreateScene();

        string output = ArgValue("-customBuildPath") ?? DefaultOutput;
        string dir = Path.GetDirectoryName(Path.GetFullPath(output));
        Directory.CreateDirectory(dir);

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        bool ok = report.summary.result == BuildResult.Succeeded;

        if (ok)
        {
            File.WriteAllText(Path.Combine(dir, "version.txt"),
                "commit: " + CommitHash() + Environment.NewLine +
                "built:  " + DateTime.UtcNow.ToString("u") + Environment.NewLine);
        }

        Debug.Log(ok ? "MissionSlice Windows build succeeded."
                     : "MissionSlice Windows build FAILED: " + report.summary.result);
        EditorApplication.Exit(ok ? 0 : 1);
    }

    private static void Assign(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(field);
        if (prop == null) throw new InvalidOperationException($"Field '{field}' not found on {target.GetType().Name}");
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static string ArgValue(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == name) return args[i + 1];
        return null;
    }

    private static string CommitHash()
    {
        string fromEnv = Environment.GetEnvironmentVariable("GITHUB_SHA");
        if (!string.IsNullOrEmpty(fromEnv)) return fromEnv;
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo("git", "rev-parse HEAD")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (var p = System.Diagnostics.Process.Start(psi))
            {
                string hash = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit();
                return string.IsNullOrEmpty(hash) ? "unknown" : hash;
            }
        }
        catch (Exception) { return "unknown"; }
    }
}
#endif
