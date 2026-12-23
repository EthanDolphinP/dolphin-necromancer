using System.IO;
using UnityEditor;
using UnityEngine;

namespace Necro.EditorTools
{
    /// <summary>
    /// Builds a Windows .exe. From the editor: Dolphin Necromancer > Build Windows .exe.
    /// From the command line:
    ///   Unity.exe -batchmode -quit -projectPath &lt;project&gt; -executeMethod Necro.EditorTools.NecroBuild.BuildWindows
    /// Output: Builds/Windows/DolphinNecromancer.exe
    /// </summary>
    public static class NecroBuild
    {
        public const string GameName = "Dolphin Necromancer";

        [MenuItem("Dolphin Necromancer/Build Windows .exe")]
        public static void BuildWindows()
        {
            NecroSceneSetup.EnsureSceneExists();
            NecroAssetsSetup.Run(false); // fills Resources/NecroAssets from whatever Asset Store packs are present
            PlayerSettings.productName = GameName;
            PlayerSettings.companyName = "Ethan";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;

            string outDir = Path.Combine("Builds", "Windows");
            // -necroOut <folder> builds elsewhere (used when the game in Builds/Windows is still open)
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-necroOut") outDir = args[i + 1];
            Directory.CreateDirectory(outDir);
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { NecroSceneSetup.ScenePath },
                locationPathName = Path.Combine(outDir, "DolphinNecromancer.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("Dolphin Necromancer build result: " + report.summary.result + " -> " + Path.GetFullPath(opts.locationPathName));
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}
