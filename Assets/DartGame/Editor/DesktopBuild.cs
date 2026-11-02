using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace DartGame.Editor
{
    /// <summary>
    /// Turns the project into a real desktop game with one click: builds DARTFORGE as a standalone player
    /// (only the dart scene, Mono backend, no extra modules needed), gives it an icon and puts a shortcut on the
    /// desktop. Afterwards the game starts with a double click on the desktop, without opening Unity.
    /// </summary>
    [InitializeOnLoad]
    public static class DesktopBuild
    {
        public const string ProductName = "DARTFORGE";
        public const string CompanyName = "Tarik";
        const string AskedKey = "DartForge.DesktopBuildOffered.v1";
        const string DeclinedUpdateKey = "DartForge.DeclinedUpdateHash";
        const string IconPath = "Assets/DartGame/Editor/Generated/DartForgeIcon.png";
        const string BuildInfoFile = "build-info.txt";
        public const string RepositoryUrl = "https://github.com/tarikokanovic014/DARTFORGE";

        static double s_OfferAt;

        static DesktopBuild()
        {
            if (Application.isBatchMode) return;
            s_OfferAt = EditorApplication.timeSinceStartup + 4.0;
            EditorApplication.update += OfferOnce;
        }

        public static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

        /// <summary>
        /// The game is built into a fixed folder outside the project (Windows: %LOCALAPPDATA%\DARTFORGE\Spiel).
        /// So the desktop shortcut keeps working even if the project folder is replaced by a new download.
        /// </summary>
        public static string BuildFolder
        {
            get
            {
                string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrEmpty(root)) return Path.Combine(ProjectRoot, "Builds", ProductName);
                return Path.Combine(root, ProductName, "Spiel");
            }
        }

        static BuildTarget Target
        {
            get
            {
                switch (Application.platform)
                {
                    case RuntimePlatform.OSXEditor: return BuildTarget.StandaloneOSX;
                    case RuntimePlatform.LinuxEditor: return BuildTarget.StandaloneLinux64;
                    default: return BuildTarget.StandaloneWindows64;
                }
            }
        }

        /// <summary>Path of the built game (exe on Windows, app bundle on macOS).</summary>
        public static string PlayerPath
        {
            get
            {
                switch (Target)
                {
                    case BuildTarget.StandaloneOSX: return Path.Combine(BuildFolder, ProductName + ".app");
                    case BuildTarget.StandaloneLinux64: return Path.Combine(BuildFolder, ProductName + ".x86_64");
                    default: return Path.Combine(BuildFolder, ProductName + ".exe");
                }
            }
        }

        static bool PlayerExists => Target == BuildTarget.StandaloneOSX ? Directory.Exists(PlayerPath) : File.Exists(PlayerPath);

        /// <summary>
        /// A few seconds after the project opened: offers the first build once, and offers an update of the desktop
        /// game whenever the game files differ from the last build (e.g. after downloading a new version).
        /// </summary>
        static void OfferOnce()
        {
            if (EditorApplication.timeSinceStartup < s_OfferAt) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorApplication.update -= OfferOnce;

            if (PlayerExists)
            {
                string current = ContentHash();
                string built = ReadBuildInfo("hash");
                if (string.IsNullOrEmpty(current) || current == built || EditorPrefs.GetString(DeclinedUpdateKey, "") == current) return;
                string builtVersion = ReadBuildInfo("version");
                bool update = EditorUtility.DisplayDialog(
                    ProductName,
                    "Das Spiel hat sich geändert" + (string.IsNullOrEmpty(builtVersion) ? "" : $" (Desktop-Spiel: Version {builtVersion}, Projekt: Version {GameVersion.Current})") + ".\n\n" +
                    "Soll das Desktop-Spiel jetzt auf den neuen Stand gebracht werden? Das Symbol auf dem Desktop bleibt gleich, " +
                    "danach startet einfach die neue Version.",
                    "Jetzt aktualisieren", "Später");
                if (update) EditorApplication.delayCall += BuildDesktopGame;
                else EditorPrefs.SetString(DeclinedUpdateKey, current);
                return;
            }

            // Offered once per game version (a new download of the project asks again).
            string askedKey = AskedKey + "." + GameVersion.Current;
            if (EditorPrefs.GetBool(askedKey, false)) return;
            EditorPrefs.SetBool(askedKey, true);
            bool build = EditorUtility.DisplayDialog(
                ProductName,
                "Soll DARTFORGE jetzt als richtiges Desktop-Spiel gebaut werden?\n\n" +
                "Danach liegt ein DARTFORGE-Symbol auf deinem Desktop und das Spiel startet mit einem Doppelklick, " +
                "ganz ohne Unity.\n\nDer erste Build dauert ein paar Minuten (Unity kompiliert dabei die Shader). " +
                "Du kannst das auch später über das Menü DARTFORGE → Desktop-Spiel bauen machen.",
                "Jetzt bauen", "Später");
            if (build) EditorApplication.delayCall += BuildDesktopGame;
        }

        [MenuItem("DARTFORGE/Desktop-Spiel bauen (Symbol auf dem Desktop)", priority = 0)]
        public static void BuildDesktopGame()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(ProductName, "Beende zuerst den Play-Modus (oben auf ▶ klicken) und starte den Build dann noch einmal.", "OK");
                return;
            }
            if (!File.Exists(DartGameMenu.ScenePath))
            {
                EditorUtility.DisplayDialog(ProductName, "Die Szene " + DartGameMenu.ScenePath + " fehlt. Ist das der richtige Projektordner?", "OK");
                return;
            }
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, Target))
            {
                EditorUtility.DisplayDialog(ProductName,
                    "Diese Unity-Installation kann keine Desktop-Spiele für " + Target + " bauen.\n\n" +
                    "Öffne den Unity Hub → Installs → Zahnrad bei 6000.6.2f1 → Add modules und installiere den " +
                    "Standalone-Build-Support für dein System. Danach den Build noch einmal starten.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            // Windows locks the files of a running game: the old DARTFORGE.exe cannot be overwritten while it is open.
            if (!EnsureGameClosed()) return;

            ApplyPlayerSettings();
            Directory.CreateDirectory(BuildFolder);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { DartGameMenu.ScenePath },
                locationPathName = PlayerPath,
                target = Target,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);

            if (report == null || report.summary.result != BuildResult.Succeeded)
            {
                ReportFailure(report);
                return;
            }

            WriteBuildInfo();
            EditorPrefs.DeleteKey(DeclinedUpdateKey);
            string shortcut = CreateDesktopShortcut();
            var summary = report.summary;
            Debug.Log($"DARTFORGE: Build fertig in {summary.totalTime.TotalMinutes:0.0} min ({summary.totalSize / (1024f * 1024f):0} MB) → {PlayerPath}" +
                      (shortcut != null ? $"\nDesktop-Verknüpfung: {shortcut}" : ""));

            string where = shortcut != null
                ? "Auf deinem Desktop liegt jetzt das DARTFORGE-Symbol. Doppelklick darauf und das Spiel startet, ohne Unity."
                : "Die Desktop-Verknüpfung konnte nicht angelegt werden. Das Spiel liegt hier:\n" + PlayerPath +
                  "\n\nTipp: Rechtsklick auf DARTFORGE.exe → Senden an → Desktop (Verknüpfung erstellen).";
            bool play = EditorUtility.DisplayDialog(ProductName,
                "Fertig!\n\n" + where + "\n\nWenn du am Spiel etwas änderst, einfach DARTFORGE → Desktop-Spiel bauen erneut klicken. " +
                "Die Verknüpfung bleibt gleich.",
                "Jetzt spielen", "OK");
            if (shortcut == null) EditorUtility.RevealInFinder(PlayerPath);
            if (play) LaunchGame();
        }

        [MenuItem("DARTFORGE/Desktop-Spiel starten", priority = 1)]
        public static void LaunchGame()
        {
            if (!PlayerExists)
            {
                if (EditorUtility.DisplayDialog(ProductName, "Das Desktop-Spiel wurde noch nicht gebaut. Jetzt bauen?", "Jetzt bauen", "Abbrechen"))
                    BuildDesktopGame();
                return;
            }
            try
            {
                if (Target == BuildTarget.StandaloneOSX)
                    Process.Start("open", Quote(PlayerPath));
                else
                    Process.Start(new ProcessStartInfo(PlayerPath) { WorkingDirectory = BuildFolder, UseShellExecute = true });
            }
            catch (Exception e)
            {
                Debug.LogWarning("DARTFORGE: Spiel konnte nicht gestartet werden: " + e.Message);
                EditorUtility.RevealInFinder(PlayerPath);
            }
        }

        [MenuItem("DARTFORGE/Neue Version holen (Anleitung)", priority = 3)]
        public static void HowToUpdate()
        {
            int choice = EditorUtility.DisplayDialogComplex(
                ProductName + " aktualisieren",
                "Am einfachsten mit GitHub Desktop (kostenlos):\n\n" +
                "Einmalig:\n1. GitHub Desktop installieren und mit deinem GitHub-Konto anmelden.\n" +
                "2. File → Clone repository → DARTFORGE auswählen, Local path C:\\DARTFORGE → Clone.\n" +
                "3. Im Unity Hub: Add → Add project from disk → den geklonten Ordner wählen.\n\n" +
                "Jedes Update:\n1. GitHub Desktop öffnen → „Fetch origin“ → „Pull origin“.\n" +
                "2. Projekt in Unity öffnen → Unity fragt „Desktop-Spiel aktualisieren?“ → Ja.\n\n" +
                "Das Desktop-Symbol bleibt immer dasselbe.\n\n" +
                "Ohne GitHub Desktop: auf GitHub „Code → Download ZIP“, entpacken und den alten Ordner ersetzen.",
                "GitHub Desktop öffnen", "Schließen", "Repository auf GitHub");
            if (choice == 0) Application.OpenURL("https://desktop.github.com/");
            else if (choice == 2) Application.OpenURL(RepositoryUrl);
        }

        [MenuItem("DARTFORGE/Build-Ordner öffnen", priority = 2)]
        public static void RevealBuild()
        {
            if (PlayerExists) EditorUtility.RevealInFinder(PlayerPath);
            else if (Directory.Exists(BuildFolder)) EditorUtility.RevealInFinder(BuildFolder);
            else EditorUtility.DisplayDialog(ProductName, "Es gibt noch keinen Build. Klicke zuerst auf DARTFORGE → Desktop-Spiel bauen.", "OK");
        }

        // ----- Version check --------------------------------------------------------------------------------

        /// <summary>
        /// Fingerprint of the game: all scripts, the theme and the fonts of Assets/DartGame. Unity rewrites .meta
        /// and .asset files on import, so those are left out to avoid false "update" prompts.
        /// </summary>
        public static string ContentHash()
        {
            try
            {
                string root = Path.Combine(Application.dataPath, "DartGame");
                if (!Directory.Exists(root)) return null;
                var files = new List<string>();
                foreach (var f in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
                {
                    string ext = Path.GetExtension(f).ToLowerInvariant();
                    if (ext != ".cs" && ext != ".tss" && ext != ".ttf" && ext != ".asmdef") continue;
                    if (f.Replace('\\', '/').Contains("/Editor/Generated/")) continue;
                    files.Add(f);
                }
                files.Sort(StringComparer.Ordinal);
                using (var md5 = MD5.Create())
                {
                    foreach (var f in files)
                    {
                        byte[] name = Encoding.UTF8.GetBytes(f.Substring(root.Length).Replace('\\', '/'));
                        md5.TransformBlock(name, 0, name.Length, null, 0);
                        // Line endings differ between a ZIP download and a git checkout: hash text without CR.
                        byte[] data = File.ReadAllBytes(f);
                        if (Path.GetExtension(f) != ".ttf") data = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(data).Replace("\r", ""));
                        md5.TransformBlock(data, 0, data.Length, null, 0);
                    }
                    md5.TransformFinalBlock(new byte[0], 0, 0);
                    return BitConverter.ToString(md5.Hash).Replace("-", "").ToLowerInvariant();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("DARTFORGE: Versionsprüfung fehlgeschlagen: " + e.Message);
                return null;
            }
        }

        static void WriteBuildInfo()
        {
            try
            {
                File.WriteAllText(Path.Combine(BuildFolder, BuildInfoFile),
                    "version=" + GameVersion.Current + "\n" +
                    "hash=" + ContentHash() + "\n" +
                    "built=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\n" +
                    "project=" + ProjectRoot + "\n");
            }
            catch (Exception e)
            {
                Debug.LogWarning("DARTFORGE: Build-Info konnte nicht geschrieben werden: " + e.Message);
            }
        }

        static string ReadBuildInfo(string key)
        {
            try
            {
                string path = Path.Combine(BuildFolder, BuildInfoFile);
                if (!File.Exists(path)) return null;
                foreach (var line in File.ReadAllLines(path))
                    if (line.StartsWith(key + "=")) return line.Substring(key.Length + 1).Trim();
            }
            catch (Exception)
            {
                // A missing or broken info file just means "unknown version".
            }
            return null;
        }

        // ----- Player settings ----------------------------------------------------------------------------

        static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.visibleInBackground = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.027f, 0.027f, 0.031f);

            try
            {
                // Mono needs no extra installation (IL2CPP would need the IL2CPP module and a C++ compiler).
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            }
            catch (Exception e)
            {
                Debug.LogWarning("DARTFORGE: Scripting-Backend konnte nicht gesetzt werden: " + e.Message);
            }

            try
            {
                var icon = CreateIcon();
                if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            }
            catch (Exception e)
            {
                Debug.LogWarning("DARTFORGE: Icon konnte nicht gesetzt werden (das Spiel funktioniert trotzdem): " + e.Message);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Draws the DARTFORGE logo (the dartboard "O" of the website) into a PNG and imports it.</summary>
        static Texture2D CreateIcon()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];
            Color ring = new Color(1f, 0.231f, 0.231f);      // #ff3b3b
            Color black = new Color(0.043f, 0.043f, 0.043f); // #0b0b0b
            Color green = new Color(0.086f, 0.502f, 0.29f);  // #16804a
            Color cream = new Color(0.937f, 0.89f, 0.769f);  // #efe3c4
            Color red = new Color(0.843f, 0.149f, 0.18f);    // #d7262e
            float c = (size - 1) * 0.5f;
            float unit = size / 100f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / unit;
                    // Layers from outside to inside (radii from the website logo, viewBox -50..50).
                    Color col = ring;
                    col = Color.Lerp(col, black, Mathf.Clamp01(46f - r + 0.5f));
                    col = Color.Lerp(col, green, Mathf.Clamp01(36f - r + 0.5f));
                    col = Color.Lerp(col, cream, Mathf.Clamp01(28f - r + 0.5f));
                    col = Color.Lerp(col, red, Mathf.Clamp01(18f - r + 0.5f));
                    col = Color.Lerp(col, black, Mathf.Clamp01(8f - r + 0.5f));
                    col.a = Mathf.Clamp01(50f - r + 0.5f);
                    px[y * size + x] = col;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);

            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(ProjectRoot, IconPath)));
            File.WriteAllBytes(Path.Combine(ProjectRoot, IconPath), png);
            AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(IconPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        }

        /// <summary>Running DARTFORGE processes (the desktop game). Errors (no access) count as "not running".</summary>
        static List<Process> RunningGames()
        {
            var list = new List<Process>();
            try
            {
                foreach (var p in Process.GetProcessesByName(ProductName))
                {
                    try
                    {
                        if (!p.HasExited) list.Add(p);
                    }
                    catch (Exception)
                    {
                        // Process belongs to someone else or is gone already.
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("DARTFORGE: Laufende Spiele konnten nicht geprüft werden: " + e.Message);
            }
            return list;
        }

        /// <summary>
        /// Makes sure the desktop game is closed and its files can be overwritten. Asks before closing the game.
        /// Returns false if the build should not start.
        /// </summary>
        static bool EnsureGameClosed()
        {
            var running = RunningGames();
            if (running.Count > 0)
            {
                bool close = EditorUtility.DisplayDialog(ProductName,
                    "DARTFORGE läuft gerade noch (das Desktop-Spiel ist offen).\n\n" +
                    "Solange das Spiel offen ist, sperrt Windows seine Dateien und die neue Version kann nicht gebaut werden. " +
                    "Soll Unity das Spiel jetzt schließen?",
                    "Spiel schließen und bauen", "Abbrechen");
                if (!close) return false;
                foreach (var p in running)
                {
                    try
                    {
                        if (p.HasExited) continue;
                        p.CloseMainWindow();
                        if (!p.WaitForExit(3000))
                        {
                            p.Kill();
                            p.WaitForExit(3000);
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("DARTFORGE: Spiel konnte nicht geschlossen werden: " + e.Message);
                    }
                }
            }

            // Even after the game has quit, Windows needs a moment to release the files.
            while (true)
            {
                string locked = WaitForUnlockedFiles(5f);
                if (locked == null) return true;
                bool retry = EditorUtility.DisplayDialog(ProductName,
                    "Diese Datei ist noch gesperrt:\n" + locked + "\n\n" +
                    "Meistens ist DARTFORGE noch offen (auch unten in der Taskleiste oder im Task-Manager nachsehen). " +
                    "Spiel schließen und dann auf „Nochmal versuchen“ klicken.",
                    "Nochmal versuchen", "Abbrechen");
                if (!retry) return false;
                foreach (var p in RunningGames())
                {
                    try
                    {
                        p.Kill();
                        p.WaitForExit(3000);
                    }
                    catch (Exception)
                    {
                        // Ignore, the lock check below tells whether it worked.
                    }
                }
            }
        }

        /// <summary>Waits until the player files can be opened exclusively. Returns the still locked file or null.</summary>
        static string WaitForUnlockedFiles(float seconds)
        {
            if (!Directory.Exists(BuildFolder)) return null;
            var files = new List<string> { PlayerPath };
            foreach (string name in new[] { "UnityPlayer.dll", "dstorage.dll", "dstoragecore.dll", "UnityCrashHandler64.exe" })
                files.Add(Path.Combine(BuildFolder, name));
            var watch = Stopwatch.StartNew();
            while (true)
            {
                string locked = null;
                foreach (string f in files)
                {
                    if (!File.Exists(f)) continue;
                    try
                    {
                        using (new FileStream(f, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
                    }
                    catch (IOException)
                    {
                        locked = f;
                        break;
                    }
                    catch (UnauthorizedAccessException)
                    {
                        locked = f;
                        break;
                    }
                }
                if (locked == null || watch.Elapsed.TotalSeconds > seconds) return locked;
                System.Threading.Thread.Sleep(250);
            }
        }

        static void ReportFailure(BuildReport report)
        {
            var errors = new StringBuilder();
            int count = 0;
            if (report != null)
            {
                foreach (var step in report.steps)
                {
                    foreach (var m in step.messages)
                    {
                        if (m.type != LogType.Error && m.type != LogType.Exception) continue;
                        if (count++ < 6) errors.AppendLine("• " + Shorten(m.content, 220));
                    }
                }
            }
            string text = "Der Build hat nicht geklappt.";
            if (report != null && report.summary.result == BuildResult.Cancelled) text = "Der Build wurde abgebrochen.";
            if (errors.ToString().Contains("being used by another process"))
            {
                text = "Der Build hat nicht geklappt, weil Dateien im Spiel-Ordner noch benutzt werden – meistens ist " +
                       "DARTFORGE noch offen.\n\nSpiel schließen (auch im Task-Manager nachsehen) und " +
                       "DARTFORGE → Desktop-Spiel bauen noch einmal klicken.";
                Debug.LogError("DARTFORGE: " + text + "\n" + errors);
                EditorUtility.DisplayDialog(ProductName, text, "OK");
                return;
            }
            if (count > 0) text += "\n\nFehler:\n" + errors;
            text += "\n\nDie vollständige Meldung steht in der Console (Window → General → Console). " +
                    "Schick sie mir gerne, dann behebe ich das.";
            Debug.LogError("DARTFORGE: " + text);
            EditorUtility.DisplayDialog(ProductName, text, "OK");
        }

        static string Shorten(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\r", " ").Replace("\n", " ");
            return s.Length <= max ? s : s.Substring(0, max) + " …";
        }

        // ----- Desktop shortcut ---------------------------------------------------------------------------

        static string CreateDesktopShortcut()
        {
            try
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                if (string.IsNullOrEmpty(desktop) || !Directory.Exists(desktop))
                    desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Desktop");
                if (!Directory.Exists(desktop)) return null;

                switch (Target)
                {
                    case BuildTarget.StandaloneWindows64: return CreateWindowsShortcut(desktop);
                    case BuildTarget.StandaloneOSX: return CreateUnixLink(desktop, ProductName + ".app");
                    default: return CreateUnixLink(desktop, ProductName);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("DARTFORGE: Desktop-Verknüpfung fehlgeschlagen: " + e.Message);
                return null;
            }
        }

        static string CreateWindowsShortcut(string desktop)
        {
            string lnk = Path.Combine(desktop, ProductName + ".lnk");
            string Ps(string s) => "'" + s.Replace("'", "''") + "'";
            string script =
                "$s = (New-Object -ComObject WScript.Shell).CreateShortcut(" + Ps(lnk) + ");" +
                "$s.TargetPath = " + Ps(PlayerPath) + ";" +
                "$s.WorkingDirectory = " + Ps(BuildFolder) + ";" +
                "$s.IconLocation = " + Ps(PlayerPath + ",0") + ";" +
                "$s.Description = 'DARTFORGE - Das Dartspiel';" +
                "$s.Save()";
            // -EncodedCommand avoids every quoting problem (spaces, umlauts, apostrophes in the user name ...).
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded)
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true
            };
            using (var p = Process.Start(psi))
            {
                if (p == null) return null;
                string err = p.StandardError.ReadToEnd();
                p.StandardOutput.ReadToEnd();
                p.WaitForExit(30000);
                if (!string.IsNullOrWhiteSpace(err)) Debug.LogWarning("DARTFORGE: PowerShell meldet: " + err.Trim());
            }
            return File.Exists(lnk) ? lnk : null;
        }

        static string CreateUnixLink(string desktop, string name)
        {
            string link = Path.Combine(desktop, name);
            using (var p = Process.Start(new ProcessStartInfo("ln", "-sfn " + Quote(PlayerPath) + " " + Quote(link)) { UseShellExecute = false, CreateNoWindow = true }))
                p?.WaitForExit(10000);
            return File.Exists(link) || Directory.Exists(link) ? link : null;
        }

        static string Quote(string s) => "\"" + s.Replace("\"", "\\\"") + "\"";
    }
}
