using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Arman.PrototypeKit.Tests.Editor
{
    public class PlayLogTests
    {
        private string _folder = null!;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(
                Path.GetTempPath(),
                "PrototypeKitPlayLog-" + System.Guid.NewGuid().ToString("N")
            );
            Directory.CreateDirectory(_folder);
            PlayLog.PathOverride = Path.Combine(_folder, "log.txt");
            PlayLog.WriteInEditor = false;
            PlayLog.ResetSession();
        }

        [TearDown]
        public void TearDown()
        {
            PlayLog.PathOverride = null;
            PlayLog.WriteInEditor = false;
            PlayLog.ResetSession();
            Directory.Delete(_folder, true);
        }

        [Test]
        public void Write_InTheEditor_WritesNothing_UnlessAllowed()
        {
            PlayLog.Write("ignored");

            Assert.That(File.Exists(PlayLog.FilePath), Is.False);

            PlayLog.WriteInEditor = true;
            PlayLog.Write("kept");

            Assert.That(PlayLog.ReadAll(), Does.Contain("kept"));
        }

        [Test]
        public void Write_OpensASessionLine_WithProductAndVersion_ThenTimestampedEvents()
        {
            PlayLog.WriteInEditor = true;

            PlayLog.Write("first");
            PlayLog.Write("second");

            var text = PlayLog.ReadAll();
            Assert.That(
                text,
                Does.Match(
                    @"^--- session \d{4}-\d\d-\d\d \d\d:\d\d:\d\d .+\n\d+\.\d first\n\d+\.\d second\n$"
                )
            );
            Assert.That(text, Does.Contain($" {Application.productName} {Application.version}\n"));
        }

        [Test]
        public void ResetSession_StartsANewSessionLine_AndKeepsTheOldLines()
        {
            PlayLog.WriteInEditor = true;
            PlayLog.Write("one");

            PlayLog.ResetSession();
            PlayLog.Write("two");

            var text = PlayLog.ReadAll();
            Assert.That(Regex.Matches(text, "--- session").Count, Is.EqualTo(2));
            Assert.That(text.IndexOf(" one\n"), Is.LessThan(text.IndexOf(" two\n")));
        }

        [Test]
        public void ReadAll_WithNoFile_IsEmpty()
        {
            Assert.That(PlayLog.ReadAll(), Is.EqualTo(""));
        }

        [Test]
        public void Write_IntoAMissingFolder_CreatesIt()
        {
            PlayLog.WriteInEditor = true;
            PlayLog.PathOverride = Path.Combine(_folder, "a", "b", "log.txt");

            PlayLog.Write("deep");

            Assert.That(PlayLog.ReadAll(), Does.Contain("deep"));
        }

        [Test]
        public void Write_WhereNoFolderCanBe_WarnsAndDoesNotThrow()
        {
            PlayLog.WriteInEditor = true;
            var blocker = Path.Combine(_folder, "file");
            File.WriteAllText(blocker, "a file, not a folder");
            PlayLog.PathOverride = Path.Combine(blocker, "log.txt");
            LogAssert.Expect(LogType.Warning, new Regex("^PlayLog: "));

            Assert.DoesNotThrow(() => PlayLog.Write("lost"));
            Assert.That(PlayLog.ReadAll(), Is.EqualTo(""));
        }

        [Test]
        public void FilePath_DefaultsToPersistentData_AndTheFileName()
        {
            PlayLog.PathOverride = null;

            Assert.That(
                PlayLog.FilePath,
                Is.EqualTo(Path.Combine(Application.persistentDataPath, PlayLog.FileName))
            );
            Assert.That(PlayLog.FileName, Is.EqualTo("play-log.txt"));
        }
    }
}
