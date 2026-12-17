using System;
using System.Collections;
using System.IO;
using HoldingSim.UI;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace HoldingSim.Net
{
    /// <summary>
    /// Uygulama içi güncelleme: GitHub'daki son sürümü denetler, APK'yı uygulamanın içinde indirir
    /// ve Android'in kurulum ekranını açar. Bir şey ters giderse tarayıcıdan indirmeye düşer.
    /// </summary>
    public static class Updater
    {
        const string Api = "https://api.github.com/repos/umitgoncaa-cell/Holding-oyunu/releases/latest";
        public const string ApkUrl = "https://github.com/umitgoncaa-cell/Holding-oyunu/releases/latest/download/HoldingSim.apk";
        const string Authority = "io.github.umitgoncaacell.holdingsim.apk";
        static bool askedThisSession;
        static bool busy;

        /// <summary>Bu kurulumun derleme numarası (sürüm 0.2.N'deki N)</summary>
        public static int CurrentBuild
        {
            get
            {
                var parts = Application.version.Split('.');
                return parts.Length > 0 && int.TryParse(parts[parts.Length - 1], out var n) ? n : 0;
            }
        }

        static string ApkPath => Path.Combine(Application.persistentDataPath, "update.apk");

        /// <summary>Son sürümü denetler. silent=true iken güncel ise hiçbir şey göstermez.</summary>
        public static IEnumerator Check(bool silent)
        {
            if (silent && askedThisSession) yield break;
            using (var req = UnityWebRequest.Get(Api))
            {
                req.SetRequestHeader("Accept", "application/vnd.github+json");
                req.SetRequestHeader("User-Agent", "HoldingSim-Android");
                req.timeout = 15;
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    if (!silent) App.I.Toast("Güncelleme denetlenemedi: " + req.error, true);
                    yield break;
                }
                JObject rel;
                try { rel = JObject.Parse(req.downloadHandler.text); } catch { yield break; }
                string tag = (string)rel["tag_name"] ?? "";
                int latest = int.TryParse(tag.Replace("android-", ""), out var n) ? n : 0;
                string url = ApkUrl; long size = 0;
                if (rel["assets"] is JArray assets)
                    foreach (var a in assets)
                        if ((string)a["name"] == "HoldingSim.apk") { url = (string)a["browser_download_url"] ?? url; size = (long?)a["size"] ?? 0; }

                if (latest <= CurrentBuild)
                {
                    if (!silent) App.I.Toast("Uygulaman güncel (0.2." + CurrentBuild + ")");
                    yield break;
                }
                askedThisSession = true;
                ShowSheet(latest, url, size);
            }
        }

        static void ShowSheet(int latest, string url, long size)
        {
            var c = UIKit.Sheet("Yeni sürüm hazır", out var close);
            UIKit.KV(c, "Kurulu sürüm", "0.2." + CurrentBuild);
            UIKit.KV(c, "Yeni sürüm", "0.2." + latest, UIKit.Green);
            if (size > 0) UIKit.KV(c, "Boyut", (size / 1048576.0).ToString("0.0") + " MB");
            UIKit.Label(c, "Güncelleme uygulamanın içinde indirilir, sonra Android kurulum ekranı açılır. Hesabın ve ilerlemen sunucuda olduğu için hiçbir şey kaybolmaz.", 24, UIKit.Dim);
            var status = UIKit.Label(c, "", 26, UIKit.Acc, FontStyle.Bold);
            var bar = UIKit.ProgressBar(c, 0, UIKit.Acc);
            Button go = null;
            go = UIKit.Button(c, "Şimdi güncelle", () =>
            {
                if (busy) return;
                if (File.Exists(ApkPath) && PlayerPrefs.GetInt("update_build", 0) == latest) { Install(status); return; }
                App.I.StartCoroutine(Download(url, latest, status, bar, go));
            });
            UIKit.Button(c, "Tarayıcıda indir", () => Application.OpenURL(ApkUrl), false, 26);
            UIKit.Button(c, "Sonra", () => close(), false, 26);
        }

        static IEnumerator Download(string url, int latest, Text status, Image bar, Button go)
        {
            busy = true;
            if (go) go.interactable = false;
            string tmp = ApkPath + ".part";
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            using (var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbGET))
            {
                req.downloadHandler = new DownloadHandlerFile(tmp) { removeFileOnAbort = true };
                req.SetRequestHeader("User-Agent", "HoldingSim-Android");
                var op = req.SendWebRequest();
                while (!op.isDone)
                {
                    if (status) status.text = "İndiriliyor… %" + Mathf.RoundToInt(req.downloadProgress * 100);
                    if (bar) UIKit.SetProgress(bar, req.downloadProgress);
                    yield return null;
                }
                busy = false;
                if (go) go.interactable = true;
                if (req.result != UnityWebRequest.Result.Success)
                {
                    if (status) status.text = "İndirme başarısız: " + req.error;
                    yield break;
                }
            }
            try
            {
                if (File.Exists(ApkPath)) File.Delete(ApkPath);
                File.Move(tmp, ApkPath);
            }
            catch (Exception e) { if (status) status.text = "Dosya kaydedilemedi: " + e.Message; yield break; }
            PlayerPrefs.SetInt("update_build", latest);
            PlayerPrefs.Save();
            if (bar) UIKit.SetProgress(bar, 1);
            if (status) status.text = "İndirildi. Kurulum açılıyor…";
            Install(status);
        }

        static void Install(Text status)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var ver = new AndroidJavaClass("android.os.Build$VERSION"))
                using (var uriClass = new AndroidJavaClass("android.net.Uri"))
                {
                    int sdk = ver.GetStatic<int>("SDK_INT");
                    if (sdk >= 26)
                    {
                        using (var pm = activity.Call<AndroidJavaObject>("getPackageManager"))
                        {
                            if (!pm.Call<bool>("canRequestPackageInstalls"))
                            {
                                using (var pkg = uriClass.CallStatic<AndroidJavaObject>("parse", "package:" + Application.identifier))
                                using (var settings = new AndroidJavaObject("android.content.Intent", "android.settings.MANAGE_UNKNOWN_APP_SOURCES", pkg))
                                    activity.Call("startActivity", settings);
                                if (status) status.text = "Açılan ekranda \"Bu kaynaktan izin ver\"i aç, sonra geri gelip tekrar \"Şimdi güncelle\"ye bas.";
                                return;
                            }
                        }
                    }
                    using (var uri = uriClass.CallStatic<AndroidJavaObject>("parse", "content://" + Authority + "/update.apk"))
                    using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW"))
                    {
                        intent.Call<AndroidJavaObject>("setDataAndType", uri, "application/vnd.android.package-archive").Dispose();
                        intent.Call<AndroidJavaObject>("addFlags", 0x00000001 | 0x10000000).Dispose(); // okuma izni + yeni görev
                        activity.Call("startActivity", intent);
                    }
                    if (status) status.text = "Kurulum ekranında \"Güncelle\"ye bas.";
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("Uygulama içi kurulum açılamadı: " + e);
                if (status) status.text = "Kurulum açılamadı, tarayıcıdan indiriliyor…";
                Application.OpenURL(ApkUrl);
            }
#else
            Application.OpenURL(ApkUrl);
#endif
        }
    }
}
