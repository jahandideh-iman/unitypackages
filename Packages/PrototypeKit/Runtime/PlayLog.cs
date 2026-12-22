using System;
using System.IO;
using UnityEngine;

namespace Arman.PrototypeKit
{
    /// <summary>
    /// A plain-text log of what a tester did, for unwatched playtests: the tester sends the file, or
    /// copies it from the <see cref="QuitMenu"/>. Each process opens with a session line naming the date,
    /// product and version, and each event is one line stamped with seconds since launch. It writes
    /// nothing in the Editor unless <see cref="WriteInEditor"/> is set, so editor runs and tests never
    /// touch a tester's file. A file error logs a warning and never reaches the caller.
    /// </summary>
    public static class PlayLog
    {
        private static bool _sessionStarted;

        /// <summary>The file's name under <see cref="Application.persistentDataPath"/>.</summary>
        public static string FileName { get; set; } = "play-log.txt";

        /// <summary>A full path to use instead, for tests.</summary>
        public static string? PathOverride { get; set; }

        /// <summary>Writes in the Editor too. Off by default.</summary>
        public static bool WriteInEditor { get; set; }

        public static string FilePath =>
            PathOverride ?? Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>Appends <paramref name="evt"/> as one line, opening the session first if needed.</summary>
        public static void Write(string evt)
        {
            if (Application.isEditor && !WriteInEditor)
            {
                return;
            }

            try
            {
                var path = FilePath;
                if (!_sessionStarted)
                {
                    var folder = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(folder))
                    {
                        Directory.CreateDirectory(folder);
                    }

                    File.AppendAllText(
                        path,
                        $"--- session {DateTime.Now:yyyy-MM-dd HH:mm:ss} {Application.productName} {Application.version}\n"
                    );
                    _sessionStarted = true;
                }

                File.AppendAllText(path, $"{Time.realtimeSinceStartup:F1} {evt}\n");
            }
            catch (Exception e)
            {
                Debug.LogWarning("PlayLog: " + e.Message);
            }
        }

        /// <summary>Every session logged so far, or an empty string when there is none.</summary>
        public static string ReadAll()
        {
            try
            {
                return File.Exists(FilePath) ? File.ReadAllText(FilePath) : "";
            }
            catch (Exception e)
            {
                Debug.LogWarning("PlayLog: " + e.Message);
                return "";
            }
        }

        /// <summary>Makes the next <see cref="Write"/> open a new session line.</summary>
        public static void ResetSession() => _sessionStarted = false;
    }
}
