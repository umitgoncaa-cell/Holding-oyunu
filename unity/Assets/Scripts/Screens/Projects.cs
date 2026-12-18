using System;
using System.Collections.Generic;
using HoldingSim.UI;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace HoldingSim.Screens
{
    /* ---------------- Projeler ---------------- */
    public class ProjectsScreen : ScreenBase
    {
        public override string NavId => "projects";
        readonly List<(JObject p, Image bar, Text left)> live = new List<(JObject p, Image bar, Text left)>();
        float tick;
        static string filter = "all";

        static readonly Dictionary<string, string> StateText = new Dictionary<string, string>
        { ["build"] = "İNŞAATTA", ["due"] = "TESLİME HAZIR", ["rent"] = "KİRADA", ["dmg"] = "HASARLI", ["done"] = "BİTTİ" };

        public static string State(JToken p)
        {
            switch (S(p, "status"))
            {
                case "teslim": return "done";
                case "kirada": return "rent";
                case "hasarli": return "dmg";
                default: return Time(p["finish_at"]) <= DateTime.UtcNow ? "due" : "build";
            }
        }

        public override void Build(RectTransform host)
        {
            base.Build(host);
            live.Clear();
            var content = Page("Projeler");
            var topBtns = UIKit.HStack(content, 14);
            UIKit.Button(topBtns, "+ Yeni proje", () => ProjectWizard.Open(null));
            UIKit.Button(topBtns, "Şantiye haritası", () => A.Show(new CityScreen()), false);
            HomeScreen.InsuranceBar(content);
            var ids = new[] { "all", "build", "rent", "dmg", "done" };
            UIKit.Segment(content, new[] { "Tümü", "İnşaatta", "Kirada", "Hasarlı", "Bitti" }, Array.IndexOf(ids, filter), i => { filter = ids[i]; A.Redraw(); }, 24);
            int shown = 0;
            foreach (JObject p in A.Projects)
            {
                var st = State(p);
                if (filter != "all" && !(filter == st || (filter == "build" && st == "due"))) continue;
                shown++;
                Card(content, p, st);
            }
            if (shown == 0) UIKit.Label(content, A.Projects.Count == 0 ? "Henüz projen yok. Arsalar sekmesinden arsa alıp proje başlat." : "Bu filtrede proje yok.", 30, UIKit.Dim);
        }

        void Card(Transform content, JObject p, string st)
        {
            var card = UIKit.CardBox(content);
            var head = UIKit.Row(card, 20);
            bool building = st == "build" || st == "due";
            UIKit.Img(head, UIKit.SitePhase(building ? Pct(p) : 1f, !building), 168, 147);
            var hcol = UIKit.Flex(UIKit.VStack(head, 6));
            UIKit.Label(hcol, StateText[st], 26, st == "dmg" ? UIKit.Red : st == "rent" ? UIKit.Green : st == "due" ? UIKit.Acc : st == "build" ? UIKit.Blue : UIKit.Dim, FontStyle.Bold);
            string floors = p["floors"] != null && p["floors"].Type != JTokenType.Null ? " · " + p["floors"] + " kat" : "";
            string q = S(p, "quality_tier");
            UIKit.Label(hcol, A.TypeName(S(p, "type")) + floors + (q != null && App.Quality.ContainsKey(q) ? " · " + App.Quality[q] : ""), 36, UIKit.Text, FontStyle.Bold);
            var plot = FindPlot(S(p, "plot_id"));
            if (plot != null) UIKit.Label(card, A.Place(plot), 26, UIKit.Dim);
            string mode = S(p, "mode");
            if (mode == "kira")
                UIKit.Label(card, $"Maliyet {UIKit.Money(N(p, "total_cost"))} · kira {UIKit.Money(N(p, "monthly_rent") / 30)}/gün", 28, UIKit.Dim);
            else
                UIKit.Label(card, $"Maliyet {UIKit.Money(N(p, "total_cost"))} · {(mode == "hakedis" ? "hakediş" : "satış")} {UIKit.Money(N(p, "expected_revenue"))}", 28, UIKit.Dim);

            string insp = S(p, "inspection");
            if (st == "build" && insp == "muhur")
                UIKit.Label(card, "Belediye mühürledi · eksikler gideriliyor, teslim ertelendi", 24, UIKit.Hex("#ff9f43"), FontStyle.Bold);
            else if (insp != null && st != "build")
                UIKit.Label(card, insp == "ceza" ? "Denetim: cezalı geçti · " + UIKit.Money(N(p, "inspection_fee")) : "Denetim: geçti", 22, insp == "ceza" ? UIKit.Acc : UIKit.Green);
            else if (st == "build" && p["quality_score"] != null && p["quality_score"].Type != JTokenType.Null)
            {
                double qs = N(p, "quality_score");
                string hint = qs >= A.Cfg("quality.bonus_threshold", 80) ? "denetimden otomatik geçer"
                    : qs >= A.Cfg("quality.risk_threshold", 55) ? "denetimde %" + Mathf.RoundToInt((float)A.Cfg("inspection.fine_chance", 0.1) * 100) + " ceza riski"
                    : "denetimde %" + Mathf.RoundToInt((float)A.Cfg("inspection.seal_chance", 0.35) * 100) + " mühür riski";
                UIKit.Label(card, "Kalite " + qs + " · " + hint, 22, qs < A.Cfg("quality.risk_threshold", 55) ? UIKit.Red : UIKit.Dim);
            }
            if (st == "build")
            {
                var rmw = HoldingSim.Game.RegionManager.Instance;
                var wx = rmw != null ? A.WeatherOfCity(rmw.CityOfProject(p)) : null;
                if (wx != null && (double)wx["mult"] < 1)
                {
                    var wrow = UIKit.Row(card, 10);
                    string w = (string)wx["weather"];
                    UIKit.Icon(wrow, App.WxIcon[w], 36, UIKit.Blue);
                    UIKit.Label(wrow, App.WxName[w] + " · inşaat ×" + UIKit.Fmt((double)wx["mult"], "0.00"), 24, UIKit.Blue);
                }
            }
            if (st == "build" || st == "due")
            {
                var bar = UIKit.ProgressBar(card, Pct(p));
                var left = UIKit.Label(card, "", 26, UIKit.Dim);
                live.Add((p, bar, left));
                UpdateLive(p, bar, left);
                if (st == "build") UIKit.Button(card, "Hızlandır", () => SpeedSheet(p), false, 28);
            }
            if (st == "dmg")
                UIKit.Button(card, "Onar · " + UIKit.Money(N(p, "repair_cost")), () =>
                    A.Call("repair_project", new JObject { ["p_project"] = p["id"] }, r => { A.Toast("Bina onarıldı, kira geliri yeniden başladı"); A.Refresh(); }), true, 28);
        }

        static JToken FindPlot(string id)
        {
            if (id == null) return null;
            foreach (var pl in A.Plots) if (S(pl, "id") == id) return pl;
            return null;
        }

        public static float Pct(JObject p)
        {
            var a = Time(p["started_at"]); var b = Time(p["finish_at"]);
            double total = (b - a).TotalSeconds;
            return total <= 0 ? 1f : Mathf.Clamp01((float)((DateTime.UtcNow - a).TotalSeconds / total));
        }

        static void UpdateLive(JObject p, Image bar, Text left)
        {
            UIKit.SetProgress(bar, Pct(p));
            var rem = Time(p["finish_at"]) - DateTime.UtcNow;
            left.text = rem.TotalSeconds > 0 ? $"%{Mathf.FloorToInt(Pct(p) * 100)} · kalan {UIKit.Duration(rem)}" : "Teslime hazır: ana ekranda geliri topla";
        }

        public override void Tick(float dt)
        {
            tick += dt;
            if (tick < 1f) return;
            tick = 0;
            foreach (var (p, bar, left) in live) if (bar != null) UpdateLive(p, bar, left);
        }

        static void SpeedSheet(JObject p)
        {
            double mins = Math.Ceiling((Time(p["finish_at"]) - DateTime.UtcNow).TotalMinutes);
            if (mins <= 0) { A.Toast("İnşaat zaten bitti, ana ekrandan teslim et."); return; }
            int dia = (int)Math.Max(1, Math.Ceiling(mins / A.Cfg("economy.speedup_min_per_diamond", 10)));
            double cash = Math.Round(mins * A.Cfg("economy.speedup_cost_per_min", 10000) * A.Cfg("market.construction_index", 1));
            var c = UIKit.Sheet("İnşaatı hızlandır", out var close);
            UIKit.Label(c, $"{A.TypeName(S(p, "type"))} · kalan {UIKit.Duration(Time(p["finish_at"]) - DateTime.UtcNow)}", 30, UIKit.Dim);
            var bd = UIKit.Button(c, $"{dia} elmasla hemen bitir", () => Pay(p, "diamond", close), false);
            bd.interactable = N(A.Profile, "diamonds") >= dia;
            var bc = UIKit.Button(c, $"{UIKit.Full(cash)} ile hemen bitir", () => Pay(p, "cash", close));
            bc.interactable = A.Cash >= cash;
            UIKit.Label(c, $"Elmasın: {N(A.Profile, "diamonds")}. Kasan: {UIKit.Full(A.Cash)}", 26, UIKit.Dim);
        }

        static void Pay(JObject p, string kind, Action close)
        {
            A.Call("speedup_project", new JObject { ["p_project"] = p["id"], ["p_pay"] = kind }, r => { close(); A.Toast("İnşaat bitti! Ana ekrandan teslim et."); A.Refresh(); });
        }
    }

    /* ---------------- Proje sihirbazı ---------------- */
    public class ProjectWizard
    {
        static App A => App.I;
        RectTransform content;
        Action close;
        string co, plot, type, quality = "standart", mode = "satis";
        int floors = 1;
        JObject quote;
        int quoteSeq;

        public static List<JToken> FreePlots()
        {
            var list = new List<JToken>();
            foreach (var pl in A.Plots)
            {
                string id = ScreenBase.S(pl, "id");
                if (A.ProjectOnPlot(id) != null || A.PlotInAuction(id) || A.PlotListing(id) != null) continue;
                if (ScreenBase.S(pl, "renewal_state") == "bekliyor") continue;
                list.Add(pl);
            }
            return list;
        }

        public static void Open(string plotId)
        {
            if (A.Companies.Count == 0) { A.Toast("Önce bir şirket kurmalısın", true); TeamScreen.CreateCompanySheet(); return; }
            var free = FreePlots();
            if (free.Count == 0) { A.Toast("Boş arsan yok. Arsalar sekmesinden arsa al.", true); A.Show(new LandScreen()); return; }
            var w = new ProjectWizard { co = ScreenBase.S(A.Companies[0], "id"), plot = plotId ?? ScreenBase.S(free[0], "id") };
            w.content = UIKit.Sheet("Yeni proje", out w.close);
            w.PickDefaults();
            w.Render();
        }

        JToken Plot() { foreach (var pl in A.Plots) if (ScreenBase.S(pl, "id") == plot) return pl; return null; }

        List<JObject> TypesFor(JToken pl)
        {
            var res = new List<JObject>();
            string z = ScreenBase.S(pl, "zoning");
            foreach (JObject t in A.Types)
            {
                var zs = t["zonings"] as JArray;
                bool ok = false;
                if (zs != null) foreach (var x in zs) if ((string)x == z) ok = true;
                if (ok) res.Add(t);
            }
            return res;
        }

        void PickDefaults()
        {
            var pl = Plot();
            var ts = TypesFor(pl);
            type = null;
            foreach (var t in ts) if (A.Level >= (int)t["min_level"]) { type = (string)t["id"]; break; }
            floors = Math.Max(1, Math.Min(MaxFloors(), 3));
        }

        int MaxFloors()
        {
            var t = A.TypeOf(type);
            var pl = Plot();
            if (t == null || pl == null) return 1;
            return Math.Max(1, Math.Min((int)t["max_floors"], (int)pl["max_floors"]));
        }

        void Render()
        {
            UIKit.Clear(content);
            var pl = Plot();
            if (A.Companies.Count > 1)
            {
                UIKit.Label(content, "Şirket", 26, UIKit.Dim, FontStyle.Bold);
                var names = new List<string>(); int sel = 0;
                for (int i = 0; i < A.Companies.Count; i++) { names.Add(ScreenBase.S(A.Companies[i], "name")); if (ScreenBase.S(A.Companies[i], "id") == co) sel = i; }
                UIKit.Segment(content, names.ToArray(), sel, i => { co = ScreenBase.S(A.Companies[i], "id"); Requote(); }, 24);
            }

            UIKit.Label(content, "Arsa", 26, UIKit.Dim, FontStyle.Bold);
            foreach (var x in FreePlots())
            {
                string id = ScreenBase.S(x, "id");
                bool on = id == plot;
                var b = UIKit.Button(content, $"{A.Place(x)} · {App.Zoning.GetValueOrDefault(ScreenBase.S(x, "zoning"), "")} · {UIKit.N0(ScreenBase.N(x, "area_m2"))} m² · en fazla {x["max_floors"]} kat", () =>
                {
                    plot = id; PickDefaults(); Render();
                }, on, 26);
            }

            UIKit.Label(content, "Proje tipi", 26, UIKit.Dim, FontStyle.Bold);
            var types = TypesFor(pl);
            if (types.Count == 0) UIKit.Label(content, "Bu arsanın imarına uygun proje tipi yok.", 28, UIKit.Red);
            foreach (var t in types)
            {
                string id = (string)t["id"];
                int minLvl = (int)t["min_level"];
                bool locked = A.Level < minLvl;
                var b = UIKit.Button(content, (string)t["name"] + (locked ? $" · seviye {minLvl} gerekli" : $" · en fazla {t["max_floors"]} kat"), () =>
                {
                    type = id; floors = Math.Max(1, Math.Min(MaxFloors(), floors)); Render();
                }, id == type, 26);
                b.interactable = !locked;
            }
            if (type == null) return;

            int max = MaxFloors();
            UIKit.Stepper(content, $"Kat sayısı (en fazla {max})", floors, 1, max, v => { floors = v; Requote(); });
            UIKit.Label(content, "Kalite", 26, UIKit.Dim, FontStyle.Bold);
            var qs = new[] { "ekonomik", "standart", "luks" };
            UIKit.Segment(content, new[] { "Ekonomik", "Standart", "Lüks" }, Array.IndexOf(qs, quality), i => { quality = qs[i]; Requote(); });
            UIKit.Label(content, "Ekonomik: ucuz ama kirada şikâyet, ceza ve deprem hasarı riski yüksek. Lüks: pahalı ve yavaş ama dayanıklı.", 24, UIKit.Dim);
            UIKit.Label(content, "Satış mı kira mı?", 26, UIKit.Dim, FontStyle.Bold);
            var ms = new[] { "satis", "kira" };
            UIKit.Segment(content, new[] { "Bitince sat", "Kiraya ver" }, Array.IndexOf(ms, mode), i => { mode = ms[i]; DrawQuote(); });

            quoteBox = UIKit.CardBox(content, UIKit.Card2);
            Requote();
        }

        RectTransform quoteBox;

        void Requote()
        {
            if (quoteBox == null || type == null) return;
            UIKit.Clear(quoteBox);
            UIKit.Label(quoteBox, "Hesaplanıyor…", 28, UIKit.Dim);
            int seq = ++quoteSeq;
            A.StartCoroutine(A.Db.Rpc("quote_project", new JObject { ["p_company"] = co, ["p_plot"] = plot, ["p_type"] = type, ["p_floors"] = floors, ["p_quality"] = quality }, (r, err) =>
            {
                if (seq != quoteSeq || quoteBox == null) return;
                if (err != null) { UIKit.Clear(quoteBox); UIKit.Label(quoteBox, err, 28, UIKit.Red); quote = null; return; }
                quote = r as JObject;
                DrawQuote();
            }));
        }

        void DrawQuote()
        {
            if (quoteBox == null || quote == null) return;
            UIKit.Clear(quoteBox);
            var q = quote;
            double cost = ScreenBase.N(q, "cost");
            UIKit.KV(quoteBox, "İnşaat maliyeti", UIKit.Full(cost));
            UIKit.KV(quoteBox, "Süre", UIKit.Duration(TimeSpan.FromMinutes(ScreenBase.N(q, "minutes"))));
            UIKit.KV(quoteBox, "Kalite puanı", ScreenBase.N(q, "quality_score").ToString());
            if (mode == "satis")
            {
                UIKit.KV(quoteBox, "Bina satışı", UIKit.Full(ScreenBase.N(q, "building_sale")));
                UIKit.KV(quoteBox, "Arsa değeri (satışta eklenir)", UIKit.Full(ScreenBase.N(q, "land_value")));
                double profit = ScreenBase.N(q, "sale_profit");
                UIKit.KV(quoteBox, "İnşaat kârı", (profit >= 0 ? "+" : "") + UIKit.Full(profit), profit >= 0 ? UIKit.Green : UIKit.Red);
            }
            else
            {
                UIKit.KV(quoteBox, "Günlük kira", "+" + UIKit.Full(ScreenBase.N(q, "rent_daily")), UIKit.Green);
                UIKit.KV(quoteBox, "Geri dönüş", ScreenBase.N(q, "payback_days") + " gün");
            }
            double reg = ScreenBase.N(q, "region_index", 1);
            if (Math.Abs(reg - 1) > 0.001) UIKit.KV(quoteBox, "Bölge değeri", "×" + reg.ToString("0.00"), reg > 1 ? UIKit.Green : UIKit.Red);
            if (ScreenBase.N(q, "renewal_share") > 0) UIKit.KV(quoteBox, "Kat maliklerinin payı", UIKit.Pct(ScreenBase.N(q, "renewal_share")));
            UIKit.KV(quoteBox, "Deprem hasar riski", ScreenBase.S(q, "quake_risk") ?? "-");
            UIKit.KV(quoteBox, "İşlem sonrası kasa", UIKit.Full(A.Cash - cost), A.Cash - cost < 0 ? UIKit.Red : UIKit.Text);
            var risk = ScreenBase.S(q, "risk");
            if (risk != null) UIKit.Label(quoteBox, risk, 26, UIKit.Red);
            var b = UIKit.Button(quoteBox, "İnşaatı başlat · " + UIKit.Money(cost), Start);
            b.interactable = A.Cash >= cost;
        }

        void Start()
        {
            A.Call("start_project", new JObject { ["p_company"] = co, ["p_plot"] = plot, ["p_type"] = type, ["p_floors"] = floors, ["p_quality"] = quality, ["p_mode"] = mode }, r =>
            {
                close();
                A.Toast("İnşaat başladı! Hafriyat aşaması sürüyor.");
                A.Refresh(() => A.Show(new ProjectsScreen()));
            });
        }
    }
}
