using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Arman.PrototypeKit.Editor;
using NUnit.Framework;
using UnityEditor;

namespace Arman.PrototypeKit.Tests.Editor
{
    public class WindowsBuildTests
    {
        private string _temp = null!;

        [SetUp]
        public void SetUp()
        {
            _temp = Path.Combine(
                Path.GetTempPath(),
                "prototype-kit-build-" + Guid.NewGuid().ToString("N")
            );
            Directory.CreateDirectory(_temp);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_temp))
            {
                Directory.Delete(_temp, true);
            }
        }

        [Test]
        public void ApplyPlayerSettings_WithNoNames_KeepsTheProjectsNames()
        {
            var company = PlayerSettings.companyName;
            var product = PlayerSettings.productName;
            var splash = PlayerSettings.SplashScreen.show;
            try
            {
                PlayerSettings.companyName = "Kept Company";
                PlayerSettings.productName = "Kept Product";

                WindowsBuild.ApplyPlayerSettings(new WindowsBuildOptions { Development = true });

                Assert.That(PlayerSettings.companyName, Is.EqualTo("Kept Company"));
                Assert.That(PlayerSettings.productName, Is.EqualTo("Kept Product"));

                WindowsBuild.ApplyPlayerSettings(
                    new WindowsBuildOptions { CompanyName = "New Co", ProductName = "New Game" }
                );

                Assert.That(PlayerSettings.companyName, Is.EqualTo("New Co"));
                Assert.That(PlayerSettings.productName, Is.EqualTo("New Game"));
            }
            finally
            {
                PlayerSettings.companyName = company;
                PlayerSettings.productName = product;
                PlayerSettings.SplashScreen.show = splash;
            }
        }

        [Test]
        public void ToPlayerOptions_TargetsWindows64_IntoBuildsExeName_WithTheEnabledScenes()
        {
            var scenes = EditorBuildSettings.scenes;
            try
            {
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene("Assets/A.unity", true),
                    new EditorBuildSettingsScene("Assets/Off.unity", false),
                    new EditorBuildSettingsScene("Assets/B.unity", true),
                };

                var player = WindowsBuild.ToPlayerOptions(
                    new WindowsBuildOptions { ExeName = "TestGame" }
                );

                Assert.That(player.target, Is.EqualTo(BuildTarget.StandaloneWindows64));
                Assert.That(player.locationPathName, Is.EqualTo("Builds/TestGame/TestGame.exe"));
                Assert.That(
                    player.scenes,
                    Is.EqualTo(new[] { "Assets/A.unity", "Assets/B.unity" })
                );
                Assert.That(player.options.HasFlag(BuildOptions.Development), Is.False);
            }
            finally
            {
                EditorBuildSettings.scenes = scenes;
            }
        }

        [Test]
        public void ToPlayerOptions_UsesGivenScenesAndFolder()
        {
            var player = WindowsBuild.ToPlayerOptions(
                new WindowsBuildOptions
                {
                    ExeName = "Game",
                    OutputDirectory = "Out/Here",
                    Scenes = new[] { "Assets/Only.unity" },
                }
            );

            Assert.That(player.locationPathName, Is.EqualTo("Out/Here/Game.exe"));
            Assert.That(player.scenes, Is.EqualTo(new[] { "Assets/Only.unity" }));
        }

        [Test]
        public void Development_SetsTheDevelopmentFlag()
        {
            var player = WindowsBuild.ToPlayerOptions(
                new WindowsBuildOptions { ExeName = "Game", Development = true }
            );

            Assert.That(player.options.HasFlag(BuildOptions.Development), Is.True);
        }

        [Test]
        public void Package_CopiesExtraFiles_AndZipsTheFolder_ReplacingAnOldZip()
        {
            var output = Path.Combine(_temp, "Game");
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output, "Game.exe"), "exe");
            var credits = Path.Combine(_temp, "CREDITS.txt");
            File.WriteAllText(credits, "thanks");
            var zip = Path.Combine(_temp, "zips", "Game-v0.1.zip");
            Directory.CreateDirectory(Path.GetDirectoryName(zip)!);
            using (var old = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                old.CreateEntry("stale.txt");
            }

            WindowsBuild.Package(output, new[] { credits }, zip);

            Assert.That(
                File.ReadAllText(Path.Combine(output, "CREDITS.txt")),
                Is.EqualTo("thanks")
            );
            using var archive = ZipFile.OpenRead(zip);
            var names = archive.Entries.Select(e => e.FullName.Replace('\\', '/')).ToList();
            Assert.That(names, Is.EquivalentTo(new[] { "Game.exe", "CREDITS.txt" }));
        }

        [Test]
        public void Package_WithNoZipPath_OnlyCopies()
        {
            var output = Path.Combine(_temp, "Game");
            Directory.CreateDirectory(output);
            var credits = Path.Combine(_temp, "CREDITS.txt");
            File.WriteAllText(credits, "thanks");

            WindowsBuild.Package(output, new[] { credits }, null);

            Assert.That(File.Exists(Path.Combine(output, "CREDITS.txt")), Is.True);
            Assert.That(Directory.GetFiles(_temp, "*.zip", SearchOption.AllDirectories), Is.Empty);
        }

        [Test]
        public void FromPlayerSettings_NamesTheZipAfterProductAndVersion()
        {
            var product = PlayerSettings.productName;
            var company = PlayerSettings.companyName;
            var version = PlayerSettings.bundleVersion;
            try
            {
                PlayerSettings.productName = "My Test-Game 2";
                PlayerSettings.companyName = "Arman";
                PlayerSettings.bundleVersion = "0.3";

                var options = WindowsBuild.FromPlayerSettings();

                Assert.That(options.ProductName, Is.EqualTo("My Test-Game 2"));
                Assert.That(options.CompanyName, Is.EqualTo("Arman"));
                Assert.That(options.ExeName, Is.EqualTo("MyTestGame2"));
                Assert.That(options.OutputDirectory, Is.EqualTo("Builds/MyTestGame2"));
                Assert.That(options.ZipPath, Is.EqualTo("Builds/MyTestGame2-v0.3.zip"));
                Assert.That(options.Development, Is.False);
                Assert.That(options.ShowSplash, Is.False);
            }
            finally
            {
                PlayerSettings.productName = product;
                PlayerSettings.companyName = company;
                PlayerSettings.bundleVersion = version;
            }
        }
    }
}
