using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Arman.PrototypeKit.Editor
{
    /// <summary>What <see cref="WindowsBuild.Build"/> makes, and where.</summary>
    public class WindowsBuildOptions
    {
        /// <summary>Written into the player settings; empty keeps the project's.</summary>
        public string ProductName { get; set; } = "";

        /// <summary>Written into the player settings; empty keeps the project's.</summary>
        public string CompanyName { get; set; } = "";

        /// <summary>The exe's name, without ".exe".</summary>
        public string ExeName { get; set; } = "Game";

        /// <summary>The player folder; null means <c>Builds/&lt;ExeName&gt;</c>.</summary>
        public string? OutputDirectory { get; set; }

        /// <summary>The scenes to build; null means the enabled scenes in the build settings.</summary>
        public string[]? Scenes { get; set; }

        /// <summary>Files copied next to the exe, such as credits or a font licence.</summary>
        public string[] ExtraFiles { get; set; } = System.Array.Empty<string>();

        /// <summary>Where to zip the player folder for testers; null means no zip.</summary>
        public string? ZipPath { get; set; }

        /// <summary>A development build (shows the dev console and the on-screen error log).</summary>
        public bool Development { get; set; }

        /// <summary>Show Unity's splash screen; off, so the game opens on its own title.</summary>
        public bool ShowSplash { get; set; }
    }

    /// <summary>A Windows 64-bit tester build, its extra files, and a zip to send.</summary>
    public static class WindowsBuild
    {
        /// <summary>
        /// Sets the company and product names and the splash screen, builds, copies the extra files and
        /// zips. Returns the report, or null when the build failed; in batchmode a failure exits with 1.
        /// </summary>
        public static BuildReport? Build(WindowsBuildOptions options)
        {
            ApplyPlayerSettings(options);
            var player = ToPlayerOptions(options);
            var report = BuildPipeline.BuildPlayer(player);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("Build failed: " + report.summary.result);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }

                return null;
            }

            Package(
                Path.GetDirectoryName(player.locationPathName)!,
                options.ExtraFiles,
                options.ZipPath
            );
            Debug.Log(
                $"Build ok: {player.locationPathName} ({report.summary.totalSize / 1048576} MB)"
                    + (options.ZipPath != null ? ", zipped to " + options.ZipPath : "")
            );
            return report;
        }

        /// <summary>Writes the options' non-empty company and product names and the splash setting into the player settings.</summary>
        public static void ApplyPlayerSettings(WindowsBuildOptions options)
        {
            // The play log lands in AppData/LocalLow/<company>/<product>/, so these name its folder.
            // An empty name keeps the project's, so a build never moves the testers' log folder.
            if (options.CompanyName.Length > 0)
            {
                PlayerSettings.companyName = options.CompanyName;
            }

            if (options.ProductName.Length > 0)
            {
                PlayerSettings.productName = options.ProductName;
            }

            PlayerSettings.SplashScreen.show = options.ShowSplash;
        }

        public static BuildPlayerOptions ToPlayerOptions(WindowsBuildOptions options)
        {
            var folder = options.OutputDirectory ?? "Builds/" + options.ExeName;
            return new BuildPlayerOptions
            {
                scenes =
                    options.Scenes
                    ?? EditorBuildSettings
                        .scenes.Where(s => s.enabled)
                        .Select(s => s.path)
                        .ToArray(),
                locationPathName = folder + "/" + options.ExeName + ".exe",
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = options.Development ? BuildOptions.Development : BuildOptions.None,
            };
        }

        /// <summary>
        /// Copies <paramref name="extraFiles"/> into <paramref name="outputDirectory"/>, then, when
        /// <paramref name="zipPath"/> is set, zips the folder there, replacing an old zip. Keep the zip
        /// outside the folder.
        /// </summary>
        public static void Package(
            string outputDirectory,
            IEnumerable<string> extraFiles,
            string? zipPath
        )
        {
            foreach (var file in extraFiles)
            {
                File.Copy(file, Path.Combine(outputDirectory, Path.GetFileName(file)), true);
            }

            if (zipPath == null)
            {
                return;
            }

            var zipFolder = Path.GetDirectoryName(Path.GetFullPath(zipPath));
            if (!string.IsNullOrEmpty(zipFolder))
            {
                Directory.CreateDirectory(zipFolder);
            }

            File.Delete(zipPath);
            ZipFile.CreateFromDirectory(outputDirectory, zipPath);
        }

        /// <summary>
        /// Options from the project's player settings: the exe is the product name in letters and digits,
        /// the zip is <c>Builds/&lt;Exe&gt;-v&lt;version&gt;.zip</c>, and a <c>CREDITS.txt</c> at the project
        /// root ships with it when there is one.
        /// </summary>
        public static WindowsBuildOptions FromPlayerSettings()
        {
            var exe = new string(PlayerSettings.productName.Where(char.IsLetterOrDigit).ToArray());
            if (exe.Length == 0)
            {
                exe = "Game";
            }

            return new WindowsBuildOptions
            {
                ProductName = PlayerSettings.productName,
                CompanyName = PlayerSettings.companyName,
                ExeName = exe,
                OutputDirectory = "Builds/" + exe,
                ZipPath = $"Builds/{exe}-v{PlayerSettings.bundleVersion}.zip",
                ExtraFiles = File.Exists("CREDITS.txt")
                    ? new[] { "CREDITS.txt" }
                    : System.Array.Empty<string>(),
            };
        }

        /// <summary>
        /// For <c>-batchmode -quit -executeMethod Arman.PrototypeKit.Editor.WindowsBuild.BuildFromCommandLine</c>:
        /// builds from the player settings; add <c>-development</c> for a development build.
        /// </summary>
        public static void BuildFromCommandLine()
        {
            var options = FromPlayerSettings();
            options.Development = System.Environment.GetCommandLineArgs().Contains("-development");
            Build(options);
        }

        [MenuItem("Tools/Prototype Kit/Build Windows")]
        private static void BuildFromMenu() => Build(FromPlayerSettings());
    }
}
