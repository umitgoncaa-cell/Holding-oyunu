using System;
using System.Collections;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace HoldingSim.Net
{
    /// <summary>
    /// Supabase REST istemcisi (Auth + PostgREST). Web sürümüyle aynı veritabanını, aynı RPC'leri kullanır.
    /// Tüm para işlemleri sunucudaki fonksiyonlarda yapılır; istemci yalnızca istek gönderir.
    /// </summary>
    public class Supa : MonoBehaviour
    {
        public const string Url = "https://lhgaypqptzrqppyfnweu.supabase.co";
        // Yayımlanabilir (publishable) anahtar: herkese açık olması güvenlidir, yetkiyi RLS ve sunucu fonksiyonları belirler.
        public const string AnonKey = "sb_publishable_vXAfeI5sPpYKkE1BL9XFCA_2AypKjD_";
        const string Schema = "v2";

        public static Supa I { get; private set; }
        public string AccessToken { get; private set; }
        public string RefreshToken { get; private set; }
        public string UserId { get; private set; }
        public string Email { get; private set; }
        public bool SignedIn => !string.IsNullOrEmpty(AccessToken);

        void Awake()
        {
            I = this;
            AccessToken = PlayerPrefs.GetString("sb_at", "");
            RefreshToken = PlayerPrefs.GetString("sb_rt", "");
            UserId = PlayerPrefs.GetString("sb_uid", "");
            Email = PlayerPrefs.GetString("sb_email", "");
        }

        void SaveSession(JObject s)
        {
            AccessToken = (string)s["access_token"];
            RefreshToken = (string)s["refresh_token"];
            UserId = (string)s["user"]?["id"] ?? UserId;
            Email = (string)s["user"]?["email"] ?? Email;
            PlayerPrefs.SetString("sb_at", AccessToken);
            PlayerPrefs.SetString("sb_rt", RefreshToken);
            PlayerPrefs.SetString("sb_uid", UserId);
            PlayerPrefs.SetString("sb_email", Email ?? "");
            PlayerPrefs.Save();
        }

        public void SignOut()
        {
            AccessToken = RefreshToken = UserId = "";
            PlayerPrefs.DeleteKey("sb_at"); PlayerPrefs.DeleteKey("sb_rt"); PlayerPrefs.DeleteKey("sb_uid");
            PlayerPrefs.Save();
        }

        /* ---------------- Auth ---------------- */
        public IEnumerator SignIn(string email, string password, Action<string> done)
        {
            var body = new JObject { ["email"] = email, ["password"] = password };
            yield return Send("POST", "/auth/v1/token?grant_type=password", body.ToString(), false, null, (ok, txt) =>
            {
                if (ok) { SaveSession(JObject.Parse(txt)); done(null); }
                else done(AuthError(txt));
            });
        }

        public IEnumerator SignUp(string email, string password, Action<string> done)
        {
            var body = new JObject { ["email"] = email, ["password"] = password };
            yield return Send("POST", "/auth/v1/signup", body.ToString(), false, null, (ok, txt) =>
            {
                if (!ok) { done(AuthError(txt)); return; }
                var j = JObject.Parse(txt);
                if (j["access_token"] != null) { SaveSession(j); done(null); }
                else done("Kayıt alındı. E-postana gelen bağlantıyla hesabını doğrula, sonra giriş yap.");
            });
        }

        public IEnumerator Refresh(Action<bool> done)
        {
            if (string.IsNullOrEmpty(RefreshToken)) { done(false); yield break; }
            var body = new JObject { ["refresh_token"] = RefreshToken };
            bool result = false;
            yield return Send("POST", "/auth/v1/token?grant_type=refresh_token", body.ToString(), false, null, (ok, txt) =>
            {
                if (ok) { SaveSession(JObject.Parse(txt)); result = true; }
            });
            done(result);
        }

        static string AuthError(string txt)
        {
            try
            {
                var j = JObject.Parse(txt);
                var msg = (string)(j["error_description"] ?? j["msg"] ?? j["message"] ?? j["error"]);
                if (msg != null && msg.Contains("Invalid login")) return "E-posta ya da şifre hatalı.";
                if (msg != null && msg.Contains("Email not confirmed")) return "E-postanı henüz doğrulamadın.";
                return msg ?? "Giriş yapılamadı.";
            }
            catch { return "Bağlantı hatası. İnternetini kontrol et."; }
        }

        /* ---------------- Veri ---------------- */
        /// <summary>Sunucu fonksiyonu çağırır. Hata olursa Türkçe mesajı döndürür.</summary>
        public IEnumerator Rpc(string fn, JObject args, Action<JToken, string> done)
        {
            yield return Authed("POST", "/rest/v1/rpc/" + fn, (args ?? new JObject()).ToString(Formatting.None), (ok, txt) =>
            {
                if (!ok) { done(null, DbError(txt)); return; }
                done(string.IsNullOrEmpty(txt) ? JValue.CreateNull() : JToken.Parse(txt), null);
            });
        }

        /// <summary>Tablodan okur. query örn: "projects?select=*&amp;order=started_at.desc"</summary>
        public IEnumerator Select(string query, Action<JArray, string> done)
        {
            yield return Authed("GET", "/rest/v1/" + query, null, (ok, txt) =>
            {
                if (!ok) { done(null, DbError(txt)); return; }
                done(JArray.Parse(txt), null);
            });
        }

        IEnumerator Authed(string method, string path, string body, Action<bool, string> done)
        {
            bool ok = false; string txt = null; long code = 0;
            yield return Send(method, path, body, true, c => code = c, (o, t) => { ok = o; txt = t; });
            if (!ok && code == 401)
            {
                bool refreshed = false;
                yield return Refresh(r => refreshed = r);
                if (refreshed) yield return Send(method, path, body, true, null, (o, t) => { ok = o; txt = t; });
                else { SignOut(); txt = "{\"message\":\"Oturumun sona erdi, yeniden giriş yap.\"}"; }
            }
            done(ok, txt);
        }

        IEnumerator Send(string method, string path, string body, bool auth, Action<long> codeOut, Action<bool, string> done)
        {
            using (var req = new UnityWebRequest(Url + path, method))
            {
                if (body != null) req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.timeout = 20;
                req.SetRequestHeader("apikey", AnonKey);
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("Accept-Profile", Schema);
                req.SetRequestHeader("Content-Profile", Schema);
                if (auth && SignedIn) req.SetRequestHeader("Authorization", "Bearer " + AccessToken);
                yield return req.SendWebRequest();
                codeOut?.Invoke(req.responseCode);
                bool ok = req.result == UnityWebRequest.Result.Success && req.responseCode < 300;
                string txt = req.downloadHandler != null ? req.downloadHandler.text : null;
                if (req.result == UnityWebRequest.Result.ConnectionError) txt = "{\"message\":\"İnternet bağlantısı yok.\"}";
                done(ok, txt);
            }
        }

        static string DbError(string txt)
        {
            try
            {
                var j = JObject.Parse(txt);
                return (string)(j["message"] ?? j["error"]) ?? "Beklenmeyen bir hata oluştu.";
            }
            catch { return "Sunucuya ulaşılamadı."; }
        }
    }
}
