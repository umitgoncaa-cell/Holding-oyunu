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
            if (title != null)
            {
                UIKit.Label(c, title, 50, UIKit.Text, FontStyle.Bold);
                var bar = UIKit.Row(c, 0);
                var accent = UIKit.Round(UIKit.Panel(bar, UIKit.Acc, "TitleBar"), 4, true);
                UIKit.Width(accent.gameObject, 88); UIKit.Height(accent.gameObject, 8);
            }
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
            var logoRow = UIKit.Row(content, 0);
            logoRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            UIKit.Img(logoRow, "Art/logo-ikon", 260, 260);
            UIKit.Label(content, "HOLDİNG SİMÜLASYONU", 50, UIKit.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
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
        Text dateLabel;
        float dateTick;

        void UpdateDate()
        {
            var cm = HoldingSim.Game.ContractorManager.Instance;
            if (dateLabel == null || cm == null) return;
            var left = cm.UntilNextDay;
            dateLabel.text = $"Gün {cm.CurrentDay} · {cm.GameDate} · yeni güne {(int)left.TotalMinutes:00}:{left.Seconds:00}"
                + (cm.DailyExpense > 0 ? $" · gider {UIKit.Money(cm.DailyExpense)}/gün" : "");
        }

        public override void Tick(float dt)
        {
            dateTick += dt;
            if (dateTick < 1f) return;
            dateTick = 0;
            UpdateDate();
        }

        public override void Build(RectTransform host)
        {
            base.Build(host);
            var content = Page();
            var p = A.Profile;
            if (p == null) return;
            string co = A.Companies.Count > 0 ? S(A.Companies[0], "name") : S(p, "company_name") ?? S(p, "username");

            var hud = UIKit.CardBox(content);
            var top = UIKit.Row(hud, 18);
            UIKit.Img(top, "Art/logo-ikon", 96, 96);
            var tcol = UIKit.Flex(UIKit.VStack(top, 2));
            UIKit.Label(tcol, (co ?? "").ToUpperInvariant() + " · " + A.Projects.Count + " PROJE", 26, UIKit.Acc, FontStyle.Bold);
            var cashRow = UIKit.Row(tcol, 10);
            UIKit.Icon(cashRow, "bakiye", 40, UIKit.Dim);
            UIKit.Label(cashRow, "KASA", 24, UIKit.Dim, FontStyle.Bold);
            var cm = HoldingSim.Game.ContractorManager.Instance;
            UIKit.Label(hud, UIKit.Full(cm != null ? cm.CurrentMoney : N(p, "cash")), 60, UIKit.Text, FontStyle.Bold);
            var dateRow = UIKit.Row(hud, 10);
            UIKit.Icon(dateRow, "takvim", 36, UIKit.Acc);
            dateLabel = UIKit.Flex(UIKit.Label(dateRow, "", 26, UIKit.Text, FontStyle.Bold));
            UpdateDate();
            var regRow = UIKit.Row(hud, 14);
            UIKit.Icon(regRow, "harita", 36, UIKit.Acc);
            UIKit.Flex(RegionMapUI.HeaderLabel(regRow, 26));
            var regBtn = UIKit.Button(regRow, "Bölgeler", RegionMapUI.OpenMapPanel, false, 24);
            UIKit.Width(regBtn.gameObject, 220);
            var mw = A.MainWeather();
            if (mw != null)
            {
                string w = (string)mw["weather"];
                double mult = (double)mw["mult"];
                var wxCard = UIKit.CardBox(hud, UIKit.Card2, 18, 0);
                wxCard.gameObject.AddComponent<Button>().onClick.AddListener(WeatherSheet);
                var wxRow = UIKit.Row(wxCard, 14);
                UIKit.Icon(wxRow, App.WxIcon.TryGetValue(w, out var ic) ? ic : "gunes", 48, w == "gunesli" ? UIKit.Acc : UIKit.Blue);
                UIKit.Flex(UIKit.Label(wxRow, $"{(string)mw["city"]}: {App.WxName[w]}" + (mult < 1 ? $" · inşaat ×{UIKit.Fmt(mult, "0.00")}" : " · inşaat normal hızda"), 26, UIKit.Text));
            }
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

            SiteCard(content);

            FlowCard(content, due);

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

        /// <summary>En ileri giden şantiyenin izometrik çizimi ve aşaması</summary>
        /// <summary>Günlük gelir ve gider dökümü. Para sunucuda her saat kendiliğinden kasaya işlenir.</summary>
        static void FlowCard(Transform content, int due)
        {
            double rentDay = 0, sal = 0, loan = 0;
            foreach (var pr in A.Projects) if (S(pr, "status") == "kirada") rentDay += N(pr, "monthly_rent") / 30.0;
            foreach (var s in A.Staff) if (S(s, "status") == "calisiyor") sal += N(s, "salary_monthly") / 30.0;
            foreach (var l in A.Loans) { var st = S(l, "status"); if (st == "aktif" || st == "gecikmede") loan += N(l, "installment"); }
            if (rentDay == 0 && sal == 0 && loan == 0 && due == 0) return;
            double net = rentDay - sal - loan;
            var card = UIKit.CardBox(content, UIKit.Hex("#123a2a"));
            var head = UIKit.Row(card, 12);
            UIKit.Icon(head, "bakiye", 40, UIKit.Acc);
            UIKit.Flex(UIKit.Label(head, "Gelir ve gider", 32, UIKit.Text, FontStyle.Bold));
            UIKit.Label(head, "günlük", 24, UIKit.Dim);
            UIKit.Label(card, (net < 0 ? "−" : "+") + UIKit.Money(Math.Abs(net)), 50, net < 0 ? UIKit.Red : UIKit.Green, FontStyle.Bold);
            FlowRow(card, "Kira geliri", "+" + UIKit.Money(rentDay), UIKit.Green);
            if (sal > 0) FlowRow(card, "Maaşlar", "−" + UIKit.Money(sal), UIKit.Red);
            if (loan > 0) FlowRow(card, "Kredi taksitleri", "−" + UIKit.Money(loan), UIKit.Red);
            if (due > 0) UIKit.Label(card, $"{due} proje teslim ediliyor…", 26, UIKit.Green);
            UIKit.Label(card, "Kira, maaş ve kredi taksitleri her saat kendiliğinden kasana işlenir.", 24, UIKit.Dim);
        }
        static void FlowRow(Transform card, string k, string v, Color c)
        {
            var r = UIKit.Row(card, 10);
            UIKit.Flex(UIKit.Label(r, k, 27, UIKit.Dim));
            UIKit.Label(r, v, 28, c, FontStyle.Bold);
        }

        static void SiteCard(Transform content)
        {
            JObject best = null; float bestPct = -1; bool anyDone = false;
            foreach (JObject pr in A.Projects)
            {
                var st = S(pr, "status");
                if (st == "insaat") { float v = ProjectsScreen.Pct(pr); if (v > bestPct) { bestPct = v; best = pr; } }
                else if (st == "kirada" || st == "teslim") anyDone = true;
            }
            var card = UIKit.CardBox(content, UIKit.Hex("#142026"), 0, 0);
            string img = best != null ? UIKit.SitePhase(bestPct, false) : anyDone ? "Art/santiye-4" : "Art/santiye-1";
            UIKit.Cover(card, img, 560);
            var info = UIKit.VStack(card, 8, 26);
            if (best != null)
            {
                string phase = bestPct < 0.2f ? "Temel" : bestPct < 0.6f ? "Kaba inşaat" : bestPct < 1f ? "İnce işçilik" : "Teslime hazır";
                UIKit.Label(info, A.TypeName(S(best, "type")) + " · " + phase, 32, UIKit.Text, FontStyle.Bold);
                UIKit.ProgressBar(info, bestPct, UIKit.Acc);
                UIKit.Label(info, "%" + Mathf.RoundToInt(bestPct * 100) + " · kalan " + Left(best["finish_at"]), 24, UIKit.Dim);
                var btns = UIKit.HStack(info, 14);
                UIKit.Button(btns, "Şantiye haritası", () => A.Show(new CityScreen()), true, 28);
                UIKit.Button(btns, "Projeler", () => A.Show(new ProjectsScreen()), false, 28);
            }
            else if (anyDone) UIKit.Label(info, "Süren inşaat yok. Yeni bir proje başlatıp şantiyeyi yeniden kur.", 28, UIKit.Dim);
            else UIKit.Label(info, "İlk projeni başlattığında şantiyen burada yükselecek.", 28, UIKit.Dim);
            if (best == null && (A.Projects.Count > 0 || A.Plots.Count > 0))
                UIKit.Button(info, "Şantiye haritası", () => A.Show(new CityScreen()), false, 28);
        }

        public static void WeatherSheet()
        {
            var a = App.I;
            var c = UIKit.Sheet("Hava durumu", out var close);
            UIKit.Label(c, "Her ilin havası her oyun gününde (1 gerçek saat) değişir. Kötü hava o ildeki inşaatları yavaşlatır: bitiş süresi her saat başı kaybedilen süre kadar uzar.", 24, UIKit.Dim);
            if (!(a.Weather?["cities"] is JArray list) || list.Count == 0) { UIKit.Label(c, "Arsan olan illerin havası burada görünür.", 28, UIKit.Dim); return; }
            foreach (var x in list)
            {
                string w = (string)x["weather"], nx = (string)x["next"];
                double mult = (double)x["mult"];
                var card = UIKit.CardBox(c, UIKit.Card2, 18, 4);
                var row = UIKit.Row(card, 16);
                UIKit.Icon(row, App.WxIcon[w], 56, w == "gunesli" ? UIKit.Acc : UIKit.Blue);
                var col = UIKit.Flex(UIKit.VStack(row, 2));
                UIKit.Label(col, (string)x["city"], 30, UIKit.Text, FontStyle.Bold);
                UIKit.Label(col, App.WxName[w] + (mult < 1 ? " · inşaat hızı ×" + UIKit.Fmt(mult, "0.00") : " · inşaat normal hızda"), 24, UIKit.Dim);
                UIKit.Label(col, "Sonraki gün: " + (App.WxName.TryGetValue(nx ?? "", out var nn) ? nn : "—"), 22, UIKit.Dim);
            }
            var nxt = a.Weather["next_change_at"];
            if (nxt != null && nxt.Type != JTokenType.Null) UIKit.Label(c, "Hava yeni oyun gününde değişir · kalan " + Left(nxt), 22, UIKit.Dim);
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
            if (!string.IsNullOrEmpty(npc) && Npc.Names.TryGetValue(npc, out var who))
            {
                var row = UIKit.Row(card, 20);
                UIKit.Img(row, "Art/npc-" + npc, 150, 150);
                var col = UIKit.Flex(UIKit.VStack(row, 4));
                UIKit.Label(col, who, 30, UIKit.Acc, FontStyle.Bold);
                UIKit.Label(col, Npc.Roles.TryGetValue(npc, out var role) ? role : "", 24, UIKit.Dim);
            }
            else UIKit.Icon(card, "uyari", 56, UIKit.Acc);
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
            ["mufettis"] = "Necdet Bey", ["usta"] = "Hüsnü Usta", ["arsa_sahibi"] = "Hacı Rıza Bey",
            ["belediye"] = "Serkan Bey", ["banka"] = "Elif Hanım", ["muteahhit"] = "Kemal Bey"
        };
        public static readonly Dictionary<string, string> Roles = new Dictionary<string, string>
        {
            ["mufettis"] = "Yapı denetim müfettişi", ["usta"] = "Taşeron usta başı", ["arsa_sahibi"] = "Arsa sahibi",
            ["belediye"] = "Belediye imar müdürü", ["banka"] = "Banka şube müdürü", ["muteahhit"] = "Rakip müteahhit"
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
            Item(c, "isci", "Ekip ve şirketler", "Şirket kur, personel ve iş makinesi", () => A.Show(new TeamScreen()));
            Item(c, "harita", "Bölgeler", "İlleri aç, bölgeler arasında geç", () => A.Show(new RegionsScreen()));
            Item(c, "ortaklik", "Ortaklık", A.GuildMember != null ? "Ortaklığın, sohbet ve üyeler" : "Ortaklık kur ya da katıl", () => A.Show(new GuildScreen()));
            Item(c, "kredi", "Banka ve borsa", A.Loans.Count > 0 ? A.Loans.Count + " aktif kredi" : "Kredi çek, yatırım yap", () => A.Show(new BankScreen()));
            Item(c, "siralama", "Sıralama", "Haftalık, sezon, ortaklıklar, tüm zamanlar", () => A.Show(new RankScreen()));
            Item(c, "profil", "Profil", "Sigorta, prestij, başarımlar, hesap", () => A.Show(new ProfileScreen()));
            UIKit.Label(c, "Sürüm " + App.Version + " · web sürümüyle aynı hesap ve kayıt", 24, UIKit.Dim, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        static void Item(Transform c, string icon, string title, string sub, Action onClick)
        {
            var card = UIKit.CardBox(c);
            var b = card.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => onClick());
            var row = UIKit.Row(card, 24);
            UIKit.Icon(row, icon, 64, UIKit.Acc);
            var col = UIKit.Flex(UIKit.VStack(row, 4));
            UIKit.Label(col, title, 36, UIKit.Text, FontStyle.Bold);
            UIKit.Label(col, sub, 26, UIKit.Dim);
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
