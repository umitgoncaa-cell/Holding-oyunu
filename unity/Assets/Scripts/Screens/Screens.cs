using System;
using System.Collections.Generic;
using HoldingSim.UI;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace HoldingSim.Screens
{
    public interface IScreen
    {
        /// <summary>Alt menüde seçili görünecek sekme; null ise alt menü gizlenir</summary>
        string NavId { get; }
        void Build(RectTransform host);
        void Tick(float dt);
        void Leave();
    }

    public abstract class ScreenBase : IScreen
    {
        public abstract string NavId { get; }
        protected RectTransform Host;
        protected App A => App.I;
        public virtual void Build(RectTransform host) { Host = host; }
        public virtual void Tick(float dt) { }
        public virtual void Leave() { }

        protected static double Num(JToken t, double d = 0) => t == null || t.Type == JTokenType.Null ? d : (double)t;
        protected static DateTime Time(JToken t) => t == null || t.Type == JTokenType.Null ? DateTime.UtcNow : ((DateTime)t).ToUniversalTime();
    }

    /* ---------------- Yükleniyor ---------------- */
    public class LoadingScreen : ScreenBase
    {
        readonly string msg;
        public LoadingScreen(string m) { msg = m; }
        public override string NavId => null;
        public override void Build(RectTransform host)
        {
            base.Build(host);
            var t = UIKit.Label(host, msg, 36, UIKit.Dim, FontStyle.Normal, TextAnchor.MiddleCenter);
            UIKit.Stretch(t.rectTransform);
        }
    }

    /* ---------------- Giriş ---------------- */
    public class LoginScreen : ScreenBase
    {
        public override string NavId => null;
        bool register;
        InputField email, pass;
        Button submit, toggle;
        Text title;

        public override void Build(RectTransform host)
        {
            base.Build(host);
            var content = UIKit.Scroll(host, out _, 64, 28);
            UIKit.Stretch((RectTransform)content.parent.parent);
            var spacer = UIKit.Rect("Spacer", content); UIKit.Height(spacer.gameObject, 120);
            var logo = UIKit.Panel(content, UIKit.Acc, "Logo");
            UIKit.Height(logo.gameObject, 160);
            var lt = UIKit.Label(logo.transform, "HOLDİNG", 64, UIKit.Hex("#1a1205"), FontStyle.Bold, TextAnchor.MiddleCenter);
            UIKit.Stretch(lt.rectTransform);
            title = UIKit.Label(content, "Holding Simülasyonu", 54, UIKit.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            UIKit.Label(content, "10 milyon TL ile başla, Türkiye'nin en büyük holdingini kur.", 32, UIKit.Dim, FontStyle.Normal, TextAnchor.MiddleCenter);
            email = UIKit.Input(content, "E-posta", false, InputField.ContentType.EmailAddress);
            email.text = A.Db.Email ?? "";
            pass = UIKit.Input(content, "Şifre", true);
            submit = UIKit.Button(content, "Giriş yap", OnSubmit);
            toggle = UIKit.Button(content, "Hesabın yok mu? Kayıt ol", () => { register = !register; Refresh(); }, false);
            UIKit.Label(content, "Web sürümüyle aynı hesap ve aynı kayıt kullanılır.", 26, UIKit.Dim, FontStyle.Normal, TextAnchor.MiddleCenter);
            Refresh();
        }

        void Refresh()
        {
            UIKit.SetButtonText(submit, register ? "Kayıt ol" : "Giriş yap");
            UIKit.SetButtonText(toggle, register ? "Zaten hesabın var mı? Giriş yap" : "Hesabın yok mu? Kayıt ol");
        }

        void OnSubmit()
        {
            var e = email.text.Trim(); var p = pass.text;
            if (e.Length < 5 || !e.Contains("@")) { A.Toast("Geçerli bir e-posta yaz", true); return; }
            if (p.Length < 6) { A.Toast("Şifre en az 6 karakter olmalı", true); return; }
            submit.interactable = false;
            A.StartCoroutine(register
                ? A.Db.SignUp(e, p, Done)
                : A.Db.SignIn(e, p, Done));
        }

        void Done(string err)
        {
            if (submit) submit.interactable = true;
            if (err != null) { A.Toast(err, true); return; }
            A.StartCoroutine(A.EnterGame());
        }
    }

    /* ---------------- Ana ekran ---------------- */
    public class HomeScreen : ScreenBase
    {
        public override string NavId => "home";
        RectTransform content;
        Button collectBtn;

        public override void Build(RectTransform host)
        {
            base.Build(host);
            var c = UIKit.Scroll(host, out _, 32, 24);
            UIKit.Stretch((RectTransform)c.parent.parent);
            content = c;
            Render();
        }

        void Render()
        {
            UIKit.Clear(content);
            var p = A.Profile;
            if (p == null) return;
            string co = A.Companies.Count > 0 ? (string)A.Companies[0]["name"] : (string)p["company_name"] ?? (string)p["username"];

            // Üst bilgi kartı
            var hud = UIKit.CardBox(content);
            UIKit.Label(hud, (co ?? "").ToUpperInvariant() + " · " + A.Projects.Count + " PROJE", 26, UIKit.Acc, FontStyle.Bold);
            UIKit.Label(hud, "KASA", 24, UIKit.Dim, FontStyle.Bold);
            UIKit.Label(hud, UIKit.Full(Num(p["cash"])), 60, UIKit.Text, FontStyle.Bold);
            int prestige = (int)Num(p["prestige"]);
            UIKit.Label(hud, $"Seviye {Num(p["level"])} · {Num(p["reputation"])} itibar · {Num(p["diamonds"])} elmas" + (prestige > 0 ? $" · Prestij {prestige}" : ""), 28, UIKit.Dim);

            int building = 0, rent = 0, due = 0, dmg = 0;
            foreach (var pr in A.Projects)
            {
                var st = (string)pr["status"];
                if (st == "insaat") { if (Time(pr["finish_at"]) <= DateTime.UtcNow) due++; else building++; }
                else if (st == "kirada") rent++;
                else if (st == "hasarli") dmg++;
            }
            var stats = UIKit.HStack(hud, 12);
            Stat(stats, building.ToString(), "inşaat");
            Stat(stats, rent.ToString(), "kirada");
            Stat(stats, due.ToString(), "teslime hazır");
            Stat(stats, dmg.ToString(), "hasarlı");

            collectBtn = UIKit.Button(content, due > 0 ? "Teslim et ve geliri topla" : "Geliri topla", Collect);

            if (dmg > 0)
            {
                var warn = UIKit.CardBox(content, UIKit.Hex("#3a1820"));
                UIKit.Label(warn, "Depremde ya da kalitesizlikten hasar alan binan var. Kira geliri durdu; Projeler sekmesinden onarabilirsin.", 28, UIKit.Red);
            }

            // Olay kartı
            if (A.CurrentEvent != null) EventCard(A.CurrentEvent);

            var more = UIKit.CardBox(content);
            UIKit.Label(more, "Unity sürümü erken erişimde", 32, UIKit.Text, FontStyle.Bold);
            UIKit.Label(more, "Arsa pazarı, ihaleler, ekip, ortaklık ve borsa şimdilik web sürümünde. Aynı hesapla oynadığın için ilerlemen ortak.", 28, UIKit.Dim);
            UIKit.Button(more, "Web sürümünü aç", () => Application.OpenURL(App.WebUrl), false);
        }

        static void Stat(Transform parent, string value, string label)
        {
            var b = UIKit.CardBox(parent, UIKit.Card2, 16, 4);
            UIKit.Label(b, value, 40, UIKit.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            UIKit.Label(b, label, 22, UIKit.Dim, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        void EventCard(JObject ev)
        {
            var card = UIKit.CardBox(content, UIKit.Hex("#2a2410"));
            var npc = (string)ev["npc"];
            if (!string.IsNullOrEmpty(npc) && Npc.Names.TryGetValue(npc, out var who))
                UIKit.Label(card, who, 26, UIKit.Acc, FontStyle.Bold);
            UIKit.Label(card, (string)ev["title"], 36, UIKit.Text, FontStyle.Bold);
            UIKit.Label(card, (string)ev["body"], 30, UIKit.Text, FontStyle.Italic);
            var choices = ev["choices"] as JArray;
            if (choices == null) return;
            for (int i = 0; i < choices.Count; i++)
            {
                int idx = i;
                string label = (string)choices[i]["label"];
                string hint = (string)choices[i]["hint"];
                var b = UIKit.Button(card, string.IsNullOrEmpty(hint) ? label : label + "  ·  " + hint, () => Choose(ev, idx), i == 0, 28);
            }
            UIKit.Label(card, "Süre dolarsa varsayılan seçenek uygulanır.", 24, UIKit.Dim);
        }

        void Choose(JObject ev, int choice)
        {
            A.StartCoroutine(A.Db.Rpc("resolve_event", new JObject { ["p_event"] = ev["id"], ["p_choice"] = choice }, (r, err) =>
            {
                if (err != null) { A.Toast(err, true); return; }
                var parts = new List<string>();
                if (Num(r["cash"]) != 0) parts.Add((Num(r["cash"]) > 0 ? "+" : "") + UIKit.Money(Num(r["cash"])));
                if (Num(r["rep"]) != 0) parts.Add((Num(r["rep"]) > 0 ? "+" : "") + Num(r["rep"]) + " itibar");
                if (Num(r["build_delay_min"]) != 0) parts.Add("inşaat " + Num(r["build_delay_min"]) + " dk");
                A.Toast((string)r["text"] + (parts.Count > 0 ? "\n" + string.Join(" · ", parts) : ""));
                A.CurrentEvent = null;
                A.StartCoroutine(Reload());
            }));
        }

        void Collect()
        {
            collectBtn.interactable = false;
            A.StartCoroutine(A.Db.Rpc("collect_income", null, (r, err) =>
            {
                if (err != null) { A.Toast(err, true); if (collectBtn) collectBtn.interactable = true; return; }
                double rent = Num(r["rent"]), sal = Num(r["salaries"]), sold = Num(r["sold"]);
                int done = (int)Num(r["completed"]);
                var msg = $"Kira +{UIKit.Money(rent)} · maaş −{UIKit.Money(sal)}";
                if (done > 0) msg = $"{done} proje teslim edildi" + (sold > 0 ? $" · +{UIKit.Money(sold)}" : "") + "\n" + msg;
                A.Toast(msg);
                A.StartCoroutine(Reload());
            }));
        }

        System.Collections.IEnumerator Reload()
        {
            yield return A.LoadAll(_ => { });
            if (content != null) Render();
        }
    }

    public static class Npc
    {
        public static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            ["mufettis"] = "Necdet Bey · Yapı denetim müfettişi",
            ["usta"] = "Hüsnü Usta · Taşeron usta başı",
            ["arsa_sahibi"] = "Hacı Rıza Bey · Arsa sahibi",
            ["belediye"] = "Serkan Bey · Belediye imar müdürü",
            ["banka"] = "Elif Hanım · Banka şube müdürü"
        };
    }

    /* ---------------- Projeler ---------------- */
    public class ProjectsScreen : ScreenBase
    {
        public override string NavId => "projects";
        RectTransform content;
        readonly List<(JObject p, Image bar, Text left)> live = new List<(JObject, Image, Text)>();
        float tick;
        string filter = "all";

        static readonly Dictionary<string, string> StateText = new Dictionary<string, string>
        { ["build"] = "İNŞAATTA", ["due"] = "TESLİME HAZIR", ["rent"] = "KİRADA", ["dmg"] = "HASARLI", ["done"] = "BİTTİ" };

        public override void Build(RectTransform host)
        {
            base.Build(host);
            var c = UIKit.Scroll(host, out _, 32, 22);
            UIKit.Stretch((RectTransform)c.parent.parent);
            content = c;
            Render();
        }

        static string State(JObject p)
        {
            switch ((string)p["status"])
            {
                case "teslim": return "done";
                case "kirada": return "rent";
                case "hasarli": return "dmg";
                default: return Time(p["finish_at"]) <= DateTime.UtcNow ? "due" : "build";
            }
        }

        void Render()
        {
            UIKit.Clear(content);
            live.Clear();
            UIKit.Label(content, "Projeler", 52, UIKit.Text, FontStyle.Bold);
            var chips = UIKit.HStack(content, 10);
            foreach (var (id, label) in new[] { ("all", "Tümü"), ("build", "İnşaatta"), ("rent", "Kirada"), ("dmg", "Hasarlı"), ("done", "Bitti") })
            {
                var b = UIKit.Button(chips, label, () => { filter = id; Render(); }, filter == id, 26);
                UIKit.Height(b.gameObject, 76);
            }
            int shown = 0;
            foreach (JObject p in A.Projects)
            {
                var st = State(p);
                if (filter != "all" && !(filter == st || (filter == "build" && st == "due"))) continue;
                shown++;
                Card(p, st);
            }
            if (shown == 0) UIKit.Label(content, A.Projects.Count == 0 ? "Henüz projen yok. Arsa alıp proje başlatmak için web sürümünü kullan." : "Bu filtrede proje yok.", 30, UIKit.Dim);
        }

        void Card(JObject p, string st)
        {
            var card = UIKit.CardBox(content);
            var head = UIKit.HStack(card, 10);
            var badge = UIKit.Label(head, StateText[st], 26, st == "dmg" ? UIKit.Red : st == "rent" ? UIKit.Green : st == "due" ? UIKit.Acc : st == "build" ? UIKit.Blue : UIKit.Dim, FontStyle.Bold);
            string floors = p["floors"] != null && p["floors"].Type != JTokenType.Null ? " · " + p["floors"] + " kat" : "";
            UIKit.Label(card, A.TypeName((string)p["type"]) + floors, 38, UIKit.Text, FontStyle.Bold);
            string mode = (string)p["mode"];
            if (mode == "kira")
                UIKit.Label(card, $"Maliyet {UIKit.Money(Num(p["total_cost"]))} · kira {UIKit.Money(Num(p["monthly_rent"]) / 30)}/gün", 28, UIKit.Dim);
            else
                UIKit.Label(card, $"Maliyet {UIKit.Money(Num(p["total_cost"]))} · {(mode == "hakedis" ? "hakediş" : "satış")} {UIKit.Money(Num(p["expected_revenue"]))}", 28, UIKit.Dim);

            if (st == "build" || st == "due")
            {
                var bar = UIKit.ProgressBar(card, Pct(p));
                var left = UIKit.Label(card, "", 26, UIKit.Dim);
                live.Add((p, bar, left));
                UpdateLive(p, bar, left);
            }
            if (st == "dmg")
            {
                double cost = Num(p["repair_cost"]);
                UIKit.Button(card, "Onar · " + UIKit.Money(cost), () => Repair(p), true, 28);
            }
        }

        static float Pct(JObject p)
        {
            var a = Time(p["started_at"]); var b = Time(p["finish_at"]);
            double total = (b - a).TotalSeconds;
            return total <= 0 ? 1f : Mathf.Clamp01((float)((DateTime.UtcNow - a).TotalSeconds / total));
        }

        static void UpdateLive(JObject p, Image bar, Text left)
        {
            UIKit.SetProgress(bar, Pct(p));
            var rem = Time(p["finish_at"]) - DateTime.UtcNow;
            left.text = rem.TotalSeconds > 0 ? $"%{Mathf.FloorToInt(Pct(p) * 100)} · kalan {UIKit.Duration(rem)}" : "Teslime hazır: Ana ekranda geliri topla";
        }

        public override void Tick(float dt)
        {
            tick += dt;
            if (tick < 1f) return;
            tick = 0;
            foreach (var (p, bar, left) in live) if (bar != null) UpdateLive(p, bar, left);
        }

        void Repair(JObject p)
        {
            A.StartCoroutine(A.Db.Rpc("repair_project", new JObject { ["p_project"] = p["id"] }, (r, err) =>
            {
                if (err != null) { A.Toast(err, true); return; }
                A.Toast("Bina onarıldı, kira geliri yeniden başladı");
                A.StartCoroutine(Reload());
            }));
        }

        System.Collections.IEnumerator Reload()
        {
            yield return A.LoadAll(_ => { });
            if (content != null) Render();
        }
    }

    /* ---------------- Diğer ---------------- */
    public class MoreScreen : ScreenBase
    {
        public override string NavId => "more";
        public override void Build(RectTransform host)
        {
            base.Build(host);
            var c = UIKit.Scroll(host, out _, 32, 22);
            UIKit.Stretch((RectTransform)c.parent.parent);
            UIKit.Label(c, "Diğer", 52, UIKit.Text, FontStyle.Bold);
            var info = UIKit.CardBox(c);
            UIKit.Label(info, "Sıradaki ekranlar", 34, UIKit.Text, FontStyle.Bold);
            UIKit.Label(info, "Arsa pazarı ve Türkiye haritası · Proje sihirbazı · Kamu ihaleleri ve konsorsiyum · Ekip · Ortaklık ve sohbet · Borsa ve banka · Sıralama ve sezon · Profil ve prestij", 28, UIKit.Dim);
            UIKit.Button(info, "Bunları web sürümünde aç", () => Application.OpenURL(App.WebUrl), false);
            var acc = UIKit.CardBox(c);
            UIKit.Label(acc, "Hesap", 34, UIKit.Text, FontStyle.Bold);
            UIKit.Label(acc, A.Db.Email ?? "", 28, UIKit.Dim);
            UIKit.Label(acc, "Sürüm " + App.Version, 26, UIKit.Dim);
            UIKit.Button(acc, "Çıkış yap", () => A.SignOut(), false);
        }
    }
}
