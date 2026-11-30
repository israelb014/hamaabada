using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;

namespace Hamaabada
{
    /// Checks GitHub Releases for a newer version and installs it: Android downloads the APK and opens the system
    /// installer; Windows and Linux download the archive, then a small script swaps the files and relaunches.
    public class Updater : MonoBehaviour
    {
        public const string Repo = "israelb014/hamaabada";
        public static string Latest, ApkUrl, WinUrl, LinuxUrl;

        public static bool Newer(string remote, string local)
        {
            Version Parse(string v) { v = v.Trim().TrimStart('v', 'V'); return Version.TryParse(v, out var r) ? r : new Version(0, 0); }
            return Parse(remote) > Parse(local);
        }

        public IEnumerator Check(Action<string> found)
        {
            using var req = UnityWebRequest.Get($"https://api.github.com/repos/{Repo}/releases/latest");
            req.SetRequestHeader("User-Agent", "hamaabada-game");
            req.timeout = 10;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success) { Debug.Log("UPDATE check failed: " + req.error); yield break; }
            var text = req.downloadHandler.text;
            Latest = Field(text, "\"tag_name\"");
            foreach (var url in Urls(text))
            {
                if (url.EndsWith(".apk")) ApkUrl = url;
                else if (url.EndsWith("windows.zip")) WinUrl = url;
                else if (url.EndsWith("linux.tar.gz")) LinuxUrl = url;
            }
            Debug.Log($"UPDATE latest={Latest} local={Application.version}");
            if (!string.IsNullOrEmpty(Latest) && Newer(Latest, Application.version) && App.I.Settings.skipVersion != Latest) found(Latest);
        }

        static string Field(string json, string key)
        {
            int i = json.IndexOf(key, StringComparison.Ordinal); if (i < 0) return null;
            i = json.IndexOf('"', json.IndexOf(':', i) + 1); int e = json.IndexOf('"', i + 1);
            return json.Substring(i + 1, e - i - 1);
        }

        static System.Collections.Generic.IEnumerable<string> Urls(string json)
        {
            int i = 0;
            while ((i = json.IndexOf("\"browser_download_url\"", i, StringComparison.Ordinal)) >= 0)
            {
                int s = json.IndexOf('"', json.IndexOf(':', i) + 1), e = json.IndexOf('"', s + 1);
                yield return json.Substring(s + 1, e - s - 1); i = e;
            }
        }

        public IEnumerator Install(Action<float> progress, Action<string> fail)
        {
            string url = Application.platform == RuntimePlatform.Android ? ApkUrl : Application.platform == RuntimePlatform.WindowsPlayer ? WinUrl : LinuxUrl;
            if (string.IsNullOrEmpty(url)) { fail("לא נמצא קובץ עדכון לפלטפורמה הזו"); yield break; }
            string dir = Path.Combine(Application.temporaryCachePath, "update");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, Path.GetFileName(url));
            using (var req = UnityWebRequest.Get(url))
            {
                req.downloadHandler = new DownloadHandlerFile(file) { removeFileOnAbort = true };
                req.SetRequestHeader("User-Agent", "hamaabada-game");
                var op = req.SendWebRequest();
                while (!op.isDone) { progress(req.downloadProgress); yield return null; }
                if (req.result != UnityWebRequest.Result.Success) { fail("ההורדה נכשלה: " + req.error); yield break; }
            }
            progress(1);
            try
            {
                if (Application.platform == RuntimePlatform.Android) Downloaded = file;   // the game asks before handing it to the system installer
                else if (Application.platform == RuntimePlatform.WindowsPlayer) SwapWindows(file);
                else SwapLinux(file);
            }
            catch (Exception e) { fail("ההתקנה נכשלה: " + e.Message); }
        }

        /// The downloaded APK, waiting for the player to press "install" (Android only).
        public static string Downloaded;

        /// Hands the downloaded APK to the system installer. Returns false when Android first needs the
        /// "install unknown apps" permission: its settings screen is opened and the player comes back to press install again.
        public static bool InstallDownloaded()
        {
            if (string.IsNullOrEmpty(Downloaded) || !File.Exists(Downloaded)) return false;
#if UNITY_ANDROID && !UNITY_EDITOR
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var inst = new AndroidJavaClass("com.ibfix.hamaabada.UpdateInstaller");
            if (!inst.CallStatic<bool>("canInstall", activity)) { inst.CallStatic("openSettings", activity); return false; }
            inst.CallStatic("install", activity, Downloaded);
#endif
            return true;
        }

        static void InstallApk(string file)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var inst = new AndroidJavaClass("com.ibfix.hamaabada.UpdateInstaller");
            if (!inst.CallStatic<bool>("canInstall", activity)) { inst.CallStatic("openSettings", activity); App.I.Toast("אשר התקנה ממקור זה, ואז לחץ שוב על עדכון", 6); return; }
            inst.CallStatic("install", activity, file);
#endif
        }

        static string GameDir => Path.GetDirectoryName(Application.dataPath);

        static void SwapWindows(string zip)
        {
            string tmp = Path.Combine(Path.GetDirectoryName(zip), "x");
            string exe = Path.Combine(GameDir, "Hamaabada.exe");
            string bat = Path.Combine(Path.GetDirectoryName(zip), "update.bat");
            int pid = Process.GetCurrentProcess().Id;
            File.WriteAllText(bat, $"@echo off\r\n:wait\r\ntasklist /FI \"PID eq {pid}\" | find \"{pid}\" >nul && (timeout /t 1 >nul & goto wait)\r\n" +
                $"rmdir /S /Q \"{tmp}\" 2>nul\r\npowershell -NoProfile -ExecutionPolicy Bypass -Command \"Expand-Archive -Force '{zip}' '{tmp}'\"\r\n" +
                $"xcopy /E /Y /I /Q \"{tmp}\\hamaabada\\*\" \"{GameDir}\\\"\r\nstart \"\" \"{exe}\"\r\n");
            Process.Start(new ProcessStartInfo("cmd.exe", $"/c \"{bat}\"") { CreateNoWindow = true, UseShellExecute = false });
            Application.Quit();
        }

        static void SwapLinux(string archive)
        {
            string tmp = Path.Combine(Path.GetDirectoryName(archive), "x");
            string sh = Path.Combine(Path.GetDirectoryName(archive), "update.sh");
            int pid = Process.GetCurrentProcess().Id;
            File.WriteAllText(sh, $"#!/bin/sh\nwhile kill -0 {pid} 2>/dev/null; do sleep 1; done\nrm -rf '{tmp}'; mkdir -p '{tmp}'\n" +
                $"tar -xzf '{archive}' -C '{tmp}' && cp -rf '{tmp}/hamaabada/.' '{GameDir}/' && chmod +x '{GameDir}/Hamaabada.x86_64'\n" +
                $"nohup '{GameDir}/Hamaabada.x86_64' >/dev/null 2>&1 &\n");
            Process.Start(new ProcessStartInfo("/bin/sh", $"'{sh}'") { UseShellExecute = false });
            Application.Quit();
        }
    }
}
