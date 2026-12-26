using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

internal static class ChapterReleaseBuild
{
    public static void Windows() => Build(BuildTarget.StandaloneWindows64,
        "Builds/1.2.0/Windows x64/Pupsis Adventure.exe");

    public static void Web() => Build(BuildTarget.WebGL, "Builds/1.2.0/Pupsis Adventure WebGL");

    private static void Build(BuildTarget target, string output)
    {
        string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        var gameMenu = Type.GetType("PupsGame.GameMenu, Assembly-CSharp", throwOnError: true);
        var chapters = ((string Title, string Scene)[])gameMenu.GetField("Chapters",
            BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        if (chapters.Length != 10 || scenes.Length != 12 ||
            !chapters.Select(chapter => chapter.Scene).SequenceEqual(
                scenes.Skip(1).Take(10).Select(System.IO.Path.GetFileNameWithoutExtension)) ||
            !scenes.Last().EndsWith("/Location11.unity", StringComparison.Ordinal))
            throw new InvalidOperationException("Chapter menu does not match the enabled story scenes.");
        Debug.Log("Chapter menu order verified: " + string.Join(", ", chapters.Select(chapter => chapter.Title)));

        var compression = PlayerSettings.WebGL.compressionFormat;
        bool fallback = PlayerSettings.WebGL.decompressionFallback;
        try
        {
            if (target == BuildTarget.WebGL)
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
            }

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = target,
                options = BuildOptions.StrictMode
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"{target} build failed: {report.summary.result}, {report.summary.totalErrors} errors.");
            Debug.Log($"{target} release build succeeded: {report.summary.totalSize} bytes.");
        }
        finally
        {
            if (target == BuildTarget.WebGL)
            {
                PlayerSettings.WebGL.compressionFormat = compression;
                PlayerSettings.WebGL.decompressionFallback = fallback;
            }
        }
    }
}
