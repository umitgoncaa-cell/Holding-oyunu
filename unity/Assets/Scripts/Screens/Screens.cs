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
        protected static App A => App.I;
        public virtual void Build(RectTransform host) { Host = host; }
        public virtual void Tick(float dt) { }
        public virtual void Leave() { }

        /// <summary>Kaydırılabilir sayfa gövdesi</summary>
        protected RectTransform Page(string title = null)
        {
            var c = UIKit.Scroll(Host, out _, 32, 22);
            UIKit.Stretch((RectTransform)c.parent.parent);
            if (title != null) UIKit.Label(c, title, 50, UIKit.Text, FontStyle.Bold);
            return c;
        }

        public static double N(JToken t, string key, double d = 0)
        {
            var v = t?[key];
            if (v == null || v.Type == JTokenType.Null) return d;
            try { return (double)v; } catch { return d; }
        }
        public static string S(JToken t, string key) { var v = t?[key]; return v == null || v.Type == JTokenType.Null ? null : (string)v; }
        public static bool B(JToken t, string key) { var v = t?[key]; return v != null && v.Type == JTokenType.Boolean && (bool)v; }
        public static DateTime Time(JToken t) => t == null || t.Type == JTokenType.Null ? DateTime.UtcNow : ((DateTime)t).ToUniversalTime();
        protected static string Left(JToken until) => UIKit.Duration(Time(until) - DateTime.UtcNow);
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
            UIKit.Label(content, "Holding Simülasyonu", 54, UIKit.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            UIKit.Label(content, "10 milyon TL ile başla, Türkiye'nin en büyük holdingini kur.", 32, UIKit.Dim, FontStyle.Normal, TextAnchor.MiddleCenter);
            email = UIKit.Input(content, "E-posta", false, InputField.ContentType.EmailAddress);
            email.text = A.Db.Email ?? "";
            pass = UIKit.Input(content, "Şifre", true);
            submit = UIKit.Button(content, "Giriş yap", OnSubmit);
            toggle = UIKit.Button(content, "Hesabın yok mu? Kayıt ol", () => { register = !register; RefreshTexts(); }, false);
            UIKit.Label(content, "Web sürümüyle aynı hesap ve aynı kayıt kullanılır.", 26, UIKit.Dim, FontStyle.Normal, TextAnchor.MiddleCenter);
            RefreshTexts();
        }

        void RefreshTexts()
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
            A.StartCoroutine(register ? A.Db.SignUp(e, p, Done) : A.Db.SignIn(e, p, Done));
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

        public override void Build(RectTransform host)
        {
            base.Build(host);
            var content = Page();
            var p = A.Profile;
            if (p == null) return;
            string co = A.Companies.Count > 0 ? S(A.Companies[0], "name") : S(p, "company_name") ?? S(p, "username");

            var hud = UIKit.CardBox(content);
            UIKit.Label(hud, (co ?? "").ToUpperInvariant() + " · " + A.Projects.Count + " PROJE", 26, UIKit.Acc, FontStyle.Bold);
            UIKit.Label(hud, "KASA", 24, UIKit.Dim, FontStyle.Bold);
            UIKit.Label(hud, UIKit.Full(N(p, "cash")), 60, UIKit.Text, FontStyle.Bold);
            int prestige = (int)N(p, "prestige");
            UIKit.Label(hud, $"Seviye {N(p, "level")} · {App.Tiers[Mathf.Clamp((int)N(p, "tier", 1) - 1, 0, 5)]} · {UIKit.N0(N(p, "reputation"))} itibar · {N(p, "diamonds")} elmas" + (prestige > 0 ? $" · Prestij {prestige}" : ""), 28, UIKit.Dim);

            int building = 0, rent = 0, due = 0, dmg = 0;
            foreach (var pr in A.Projects)
            {
                var st = S(pr, "status");
                if (st == "insaat") { if (Time(pr["finish_at"]) <= DateTime.UtcNow) due++; else building++; }
                else if (st == "kirada") rent++;
                else if (st == "hasarli") dmg++;
            }
            var stats = UIKit.HStack(hud, 12);
            Stat(stats, building.ToString(), "inşaat");
            Stat(stats, rent.ToString(), "kirada");
            Stat(stats, due.ToString(), "teslime hazır");
            Stat(stats, dmg.ToString(), "hasarlı");

            Button collect = null;
            collect = UIKit.Button(content, due > 0 ? "Teslim et ve geliri topla" : "Geliri topla", () =>
            {
                collect.interactable = false;
                A.Call("collect_income", null, r =>
                {
                    double rentV = N(r, "rent"), sal = N(r, "salaries"), sold = N(r, "sold");
                    int done = (int)N(r, "completed");
                    var msg = $"Kira +{UIKit.Money(rentV)} · maaş −{UIKit.Money(sal)}";
                    if (done > 0) msg = $"{done} proje teslim edildi" + (sold > 0 ? $" · +{UIKit.Money(sold)}" : "") + "\n" + msg;
                    A.Toast(msg);
                    A.Refresh();
                }, () => { if (collect) collect.interactable = true; });
            });

            if (A.Companies.Count == 0)
            {
                var first = UIKit.CardBox(content, UIKit.AccDark);
                UIKit.Label(first, "İlk adım: şirketini kur", 34, UIKit.Acc, FontStyle.Bold);
                UIKit.Label(first, "Şirket kurduktan sonra Arsalar sekmesinden arsa alıp ilk projeni başlatabilirsin.", 28, UIKit.Text);
                UIKit.Button(first, "Şirket kur", () => TeamScreen.CreateCompanySheet());
            }

            InsuranceBar(content);
            if (dmg > 0)
            {
                var warn = UIKit.CardBox(content, UIKit.Hex("#3a1820"));
                UIKit.Label(warn, "Hasarlı binan var, kira geliri durdu. Projeler sekmesinden onarabilirsin.", 28, UIKit.Red);
            }
            int inv = 0; foreach (var x in A.Invites) if (!B(x, "accepted")) inv++;
            if (inv > 0)
            {
                var c = UIKit.CardBox(content, UIKit.AccDark);
                UIKit.Label(c, $"{inv} konsorsiyum davetin var", 32, UIKit.Acc, FontStyle.Bold);
                UIKit.Button(c, "İhalelere git", () => A.Show(new TendersScreen()), false);
            }

            if (A.CurrentEvent != null) EventCard(content, A.CurrentEvent);
            DailyCard(content);
            QuestsCard(content);
        }

        public static void InsuranceBar(Transform content)
        {
            var ins = A.Insurance;
            if (ins == null || N(ins, "value") <= 0) return;
            bool active = B(ins, "active");
            var c = UIKit.CardBox(content, active ? UIKit.Hex("#1f3a2b") : UIKit.Hex("#3a2a14"));
            UIKit.Label(c, active ? "Deprem sigortan aktif · bitiş " + Time(ins["until"]).ToLocalTime().ToString("dd.MM.yyyy HH:mm") : "Binaların deprem sigortasız", 28, active ? UIKit.Green : UIKit.Acc, FontStyle.Bold);
            UIKit.Button(c, active ? "Sigortayı uzat" : "Sigorta yaptır", ProfileScreen.InsuranceSheet, !active, 28);
        }

        static void Stat(Transform parent, string value, string label)
        {
            var b = UIKit.CardBox(parent, UIKit.Card2, 16, 4);
            UIKit.Label(b, value, 40, UIKit.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            UIKit.Label(b, label, 22, UIKit.Dim, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        static void EventCard(Transform content, JObject ev)
        {
            var card = UIKit.CardBox(content, UIKit.Hex("#2a2410"));
            var npc = S(ev, "npc");
            if (!string.IsNullOrEmpty(npc) && Npc.Names.TryGetValue(npc, out var who)) UIKit.Label(card, who, 26, UIKit.Acc, FontStyle.Bold);
            UIKit.Label(card, S(ev, "title"), 36, UIKit.Text, FontStyle.Bold);
            UIKit.Label(card, S(ev, "body"), 30, UIKit.Text, FontStyle.Italic);
            var choices = ev["choices"] as JArray;
            if (choices != null)
                for (int i = 0; i < choices.Count; i++)
                {
                    int idx = i;
                    string label = S(choices[i], "label"), hint = S(choices[i], "hint");
                    UIKit.Button(card, string.IsNullOrEmpty(hint) ? label : label + "  ·  " + hint, () =>
                    {
                        A.Call("resolve_event", new JObject { ["p_event"] = ev["id"], ["p_choice"] = idx }, r =>
                        {
                            var parts = new List<string>();
                            if (N(r, "cash") != 0) parts.Add((N(r, "cash") > 0 ? "+" : "") + UIKit.Money(N(r, "cash")));
                            if (N(r, "rep") != 0) parts.Add((N(r, "rep") > 0 ? "+" : "") + N(r, "rep") + " itibar");
                            if (N(r, "build_delay_min") != 0) parts.Add("inşaat " + N(r, "build_delay_min") + " dk");
                            if (N(r, "region") != 0) parts.Add("bölge değeri +" + UIKit.Pct(N(r, "region")));
                            A.Toast(S(r, "text") + (parts.Count > 0 ? "\n" + string.Join(" · ", parts) : ""));
                            A.CurrentEvent = null;
                            A.Refresh();
                        });
                    }, i == 0, 28);
                }
            UIKit.Label(card, "Süre dolarsa varsayılan seçenek uygulanır.", 24, UIKit.Dim);
        }

        static void DailyCard(Transform content)
        {
            var d = A.Quests?["daily"];
            if (d == null || d.Type == JTokenType.Null) return;
            var c = UIKit.CardBox(content);
            UIKit.Label(c, "Günlük ödül", 34, UIKit.Text, FontStyle.Bold);
            int streak = (int)N(d, "streak", 1);
            if (B(d, "claimed_today"))
                UIKit.Label(c, $"Bugünkü ödülünü aldın. Yarın {streak % 7 + 1}. gün ödülü seni bekliyor.", 28, UIKit.Dim);
            else
            {
                UIKit.Label(c, $"{streak}. gün · her gün gel, ödülün büyüsün. Bir gün kaçırırsan seri başa döner.", 28, UIKit.Dim);
                UIKit.Button(c, $"Ödülü al: {UIKit.Money(N(d, "amount"))} + {10 * streak} XP", () =>
                    A.Call("claim_daily_bonus", null, r => { A.Toast($"{N(r, "streak")}. gün ödülü: +{UIKit.Money(N(r, "amount"))}"); A.Refresh(); }));
            }
        }

        static void QuestsCard(Transform content)
        {
            var list = A.Quests?["quests"] as JArray;
            if (list == null || list.Count == 0) return;
            var c = UIKit.CardBox(content);
            UIKit.Label(c, "Görevler", 34, UIKit.Text, FontStyle.Bold);
            foreach (var (k, t) in new[] { ("daily", "GÜNLÜK"), ("weekly", "HAFTALIK"), ("special", "ÖZEL") })
            {
                bool header = false;
                foreach (var q in list)
                {
                    if (S(q, "period") != k) continue;
                    if (!header) { UIKit.Label(c, t, 24, UIKit.Acc, FontStyle.Bold); header = true; }
                    double tgt = N(q, "target", 1), pr = Math.Min(N(q, "progress"), tgt);
                    bool claimed = B(q, "claimed"), ready = pr >= tgt && !claimed;
                    UIKit.Label(c, S(q, "title_tr"), 30, claimed ? UIKit.Dim : UIKit.Text, FontStyle.Bold);
                    string prog = tgt >= 10000 ? UIKit.Money(pr) + " / " + UIKit.Money(tgt) : UIKit.N0(pr) + " / " + UIKit.N0(tgt);
                    string reward = (N(q, "reward_cash") > 0 ? "+" + UIKit.Money(N(q, "reward_cash")) + " · " : "") + "+" + N(q, "reward_xp") + " XP";
                    UIKit.Label(c, (claimed ? "Ödül alındı" : prog) + " · " + reward, 26, claimed ? UIKit.Dim : UIKit.Green);
                    if (!claimed) UIKit.ProgressBar(c, (float)(pr / tgt), UIKit.Green, 12);
                    if (ready)
                    {
                        string id = S(q, "id");
                        UIKit.Button(c, "Ödülü al", () => A.Call("claim_quest", new JObject { ["p_quest"] = id }, r => { A.Toast("Görev tamamlandı: +" + N(r, "xp") + " XP"); A.Refresh(); }), true, 28);
                    }
                }
            }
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

    /* ---------------- Diğer (menü) ---------------- */
    public class MoreScreen : ScreenBase
    {
        public override string NavId => "more";
        public override void Build(RectTransform host)
        {
            base.Build(host);
            var c = Page("Diğer");
            Item(c, "Ekip ve şirketler", "Şirket kur, personel ve iş makinesi", () => A.Show(new TeamScreen()));
            Item(c, "Ortaklık", A.GuildMember != null ? "Ortaklığın, sohbet ve üyeler" : "Ortaklık kur ya da katıl", () => A.Show(new GuildScreen()));
            Item(c, "Banka ve borsa", A.Loans.Count > 0 ? A.Loans.Count + " aktif kredi" : "Kredi çek, yatırım yap", () => A.Show(new BankScreen()));
            Item(c, "Sıralama", "Haftalık, sezon, ortaklıklar, tüm zamanlar", () => A.Show(new RankScreen()));
            Item(c, "Profil", "Sigorta, prestij, başarımlar, hesap", () => A.Show(new ProfileScreen()));
            UIKit.Label(c, "Sürüm " + App.Version + " · web sürümüyle aynı hesap ve kayıt", 24, UIKit.Dim, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        static void Item(Transform c, string title, string sub, Action onClick)
        {
            var card = UIKit.CardBox(c);
            var b = card.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => onClick());
            UIKit.Label(card, title, 36, UIKit.Text, FontStyle.Bold);
            UIKit.Label(card, sub, 26, UIKit.Dim);
        }
    }

    /// <summary>Diğer menüsünden açılan sayfalar: üstte geri düğmesi</summary>
    public abstract class SubScreen : ScreenBase
    {
        public override string NavId => "more";
        protected RectTransform SubPage(string title)
        {
            var c = Page();
            var row = UIKit.HStack(c, 16);
            var back = UIKit.Button(row, "‹ Geri", () => A.Show(new MoreScreen()), false, 28);
            UIKit.Width(back.gameObject, 200);
            var t = UIKit.Label(row, title, 46, UIKit.Text, FontStyle.Bold);
            UIKit.Width(t.gameObject, 600, true);
            return c;
        }
    }
}
