using System;
using System.Collections.Generic;
using System.Linq;
using HoldingSim.UI;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace HoldingSim.Screens
{
    public class LandScreen : ScreenBase
    {
        public override string NavId => "land";
        static int tab;            // 0 pazar, 1 arsalarım, 2 ilanlar, 3 açık artırma
        static int city = -1;      // pazarda seçili il
        static JArray market;      // pazardaki arsalar (önbellek)
        static float marketAt = -999;
        RectTransform body;

        public override void Build(RectTransform host)
        {
            base.Build(host);
            var c = Page("Arsalar");
            UIKit.Segment(c, new[] { "Pazar", "Arsalarım (" + A.Plots.Count + ")", "İlanlar", "Açık artırma" }, tab, i => { tab = i; city = -1; A.Redraw(); }, 24);
            body = UIKit.VStack(c, 20);
            switch (tab)
            {
                case 0: Market(); break;
                case 1: Mine(); break;
                case 2: Listings(); break;
                default: Auctions(); break;
            }
        }

        /* ---------- Pazar ---------- */
        void Market()
        {
            if (market == null || UnityEngine.Time.realtimeSinceStartup - marketAt > 60)
            {
                UIKit.Label(body, "Yükleniyor…", 30, UIKit.Dim);
                A.StartCoroutine(A.Db.Select("plots?select=*&owner_id=is.null&listed_for_sale=eq.true&order=base_price&limit=1000", (rows, err) =>
                {
                    if (err != null) { A.Toast(err, true); return; }
                    market = rows; marketAt = UnityEngine.Time.realtimeSinceStartup;
                    if (tab == 0) A.Redraw();
                }));
                return;
            }
            UIKit.Label(body, "Fiyatlar il ve ilçenin nüfusuna ve bölgedeki gelişmeye göre değişir. Kentsel dönüşüm arsaları ucuzdur ama önce kat malikleriyle anlaşman gerekir.", 26, UIKit.Dim);
            if (city < 0) CityList(); else CityPlots();
        }

        int CityOf(JToken pl) => A.Districts.TryGetValue((int)pl["district_id"], out var d) ? (int)d["city_id"] : -1;

        void CityList()
        {
            var groups = market.GroupBy(CityOf).Where(g => g.Key >= 0 && A.Cities.ContainsKey(g.Key))
                               .OrderBy(g => (int)A.Cities[g.Key]["plate"]);
            foreach (var g in groups)
            {
                var c = A.Cities[g.Key];
                int id = g.Key;
                double min = g.Min(pl => A.PlotValue(pl)), max = g.Max(pl => A.PlotValue(pl));
                int renew = g.Count(pl => S(pl, "renewal_state") != null);
                var card = UIKit.CardBox(body, UIKit.Card, 22, 6);
                card.gameObject.AddComponent<Button>().onClick.AddListener(() => { city = id; A.Redraw(); });
                bool locked = HoldingSim.Game.RegionManager.Instance != null && !HoldingSim.Game.RegionManager.Instance.IsRegionUnlocked(id);
                UIKit.Label(card, $"{((int)c["plate"]).ToString("00")} · {(string)c["name"]}" + (locked ? " · KİLİTLİ" : ""), 34, locked ? UIKit.Dim : UIKit.Text, FontStyle.Bold);
                UIKit.Label(card, $"{g.Count()} arsa · {UIKit.Money(min)} – {UIKit.Money(max)}" + (renew > 0 ? $" · {renew} dönüşüm" : ""), 26, UIKit.Dim);
            }
        }

        void CityPlots()
        {
            var c = A.Cities[city];
            UIKit.Button(body, "‹ Tüm iller", () => { city = -1; A.Redraw(); }, false, 28);
            UIKit.Label(body, (string)c["name"], 44, UIKit.Text, FontStyle.Bold);
            var rm = HoldingSim.Game.RegionManager.Instance;
            bool locked = rm != null && !rm.IsRegionUnlocked(city);
            if (locked) RegionsScreen.RegionCard(body, rm.Region(city), () => A.Refresh());
            foreach (var pl in market.Where(p => CityOf(p) == city).OrderBy(p => A.PlotValue(p)))
            {
                var card = UIKit.CardBox(body);
                PlotInfo(card, pl);
                double price = A.PlotValue(pl);
                var b = UIKit.Button(card, locked ? "Kilitli bölge" : "Satın al · " + UIKit.Money(price), () => BuySheet(pl), true, 28);
                b.interactable = !locked && A.Cash >= price;
            }
        }

        public static void PlotInfo(Transform card, JToken pl)
        {
            UIKit.Label(card, A.Place(pl), 32, UIKit.Text, FontStyle.Bold);
            string z = S(pl, "zoning");
            UIKit.Label(card, $"{(App.Zoning.ContainsKey(z ?? "") ? App.Zoning[z] : z)} · {UIKit.N0(N(pl, "area_m2"))} m² · en fazla {pl["max_floors"]} kat", 26, UIKit.Dim);
            if (S(pl, "renewal_state") == "bekliyor") UIKit.Label(card, "Eski bina var · kentsel dönüşüm gerekiyor", 26, UIKit.Acc, FontStyle.Bold);
            else if (S(pl, "renewal_state") == "anlasildi") UIKit.Label(card, "Kat malikleriyle anlaşıldı · malik payı " + UIKit.Pct(N(pl, "renewal_share")), 26, UIKit.Green);
        }

        void BuySheet(JToken pl)
        {
            double price = A.PlotValue(pl);
            var c = UIKit.Sheet("Arsa satın al", out var close);
            PlotInfo(c, pl);
            UIKit.KV(c, "Fiyat", UIKit.Full(price));
            UIKit.KV(c, "Kasan", UIKit.Full(A.Cash));
            UIKit.KV(c, "Kalan", UIKit.Full(A.Cash - price), A.Cash - price < 0 ? UIKit.Red : UIKit.Text);
            UIKit.Button(c, "Satın al", () => A.Call("buy_plot", new JObject { ["p_plot"] = pl["id"] }, r =>
            {
                close(); market = null; A.Toast("Arsa senin! Arsalarım sekmesinden proje başlatabilirsin.");
                tab = 1; A.Refresh();
            }));
        }

        /* ---------- Arsalarım ---------- */
        void Mine()
        {
            if (A.Plots.Count == 0) { UIKit.Label(body, "Henüz arsan yok. Pazar sekmesinden satın al.", 30, UIKit.Dim); return; }
            double ratio = A.Cfg("economy.land_sell_ratio", 0.9);
            foreach (var pl in A.Plots)
            {
                string id = S(pl, "id");
                var pr = A.ProjectOnPlot(id);
                bool auc = A.PlotInAuction(id), col = A.PlotIsCollateral(id);
                var lst = A.PlotListing(id);
                bool renew = S(pl, "renewal_state") == "bekliyor";
                var card = UIKit.CardBox(body);
                PlotInfo(card, pl);
                string status = pr != null ? A.TypeName(S(pr, "type")) + " · " + (S(pr, "status") == "insaat" ? "inşaatta" : S(pr, "status") == "kirada" ? "kirada" : S(pr, "status") == "hasarli" ? "hasarlı" : "teslim edildi")
                              : auc ? "Açık artırmada" : lst != null ? "Pazarda " + UIKit.Money(N(lst, "price")) : "Boş · değer " + UIKit.Money(A.PlotValue(pl));
                UIKit.Label(card, status + (col ? " · kredi teminatında" : ""), 26, UIKit.Acc);
                if (lst != null)
                {
                    string lid = S(lst, "id");
                    UIKit.Button(card, "İlanı kaldır", () => A.Call("cancel_listing", new JObject { ["p_id"] = lid }, r => { A.Toast("İlan kaldırıldı"); A.Refresh(); }), false, 28);
                    continue;
                }
                if (pr != null || auc) continue;
                var row = UIKit.HStack(card, 10);
                if (renew) UIKit.Button(row, "Maliklerle anlaş", () => RenewalSheet(pl), true, 26);
                else UIKit.Button(row, "Proje başlat", () => ProjectWizard.Open(id), true, 26);
                if (!col)
                {
                    var row2 = UIKit.HStack(card, 10);
                    UIKit.Button(row2, "Pazara koy", () => ListSheet(pl), false, 26);
                    UIKit.Button(row2, "Açık artırma", () => AuctionSheet(pl), false, 26);
                    UIKit.Button(row2, "Devlete sat · " + UIKit.Money(A.PlotValue(pl) * ratio), () => SellSheet(pl, ratio), false, 24);
                }
            }
        }

        void SellSheet(JToken pl, double ratio)
        {
            var c = UIKit.Sheet("Arsayı sat", out var close);
            PlotInfo(c, pl);
            UIKit.KV(c, "Satış tutarı", UIKit.Full(A.PlotValue(pl) * ratio));
            UIKit.Label(c, $"Devlet arsayı değerinin %{Math.Round(ratio * 100)}'ı karşılığında hemen alır. Daha iyi fiyat için pazara ya da açık artırmaya koyabilirsin.", 26, UIKit.Dim);
            UIKit.Button(c, "Sat", () => A.Call("sell_plot", new JObject { ["p_plot"] = pl["id"] }, r => { close(); A.Toast("Arsa satıldı: +" + UIKit.Money(Num(r))); A.Refresh(); }));
        }

        static double Num(JToken t) => t == null || t.Type == JTokenType.Null ? 0 : (double)t;

        void ListSheet(JToken pl)
        {
            double val = A.PlotValue(pl), fee = A.Cfg("market.player_fee", 0.05);
            double price = Math.Round(val * 1.15 / 1000) * 1000;
            var c = UIKit.Sheet("Arsayı pazara koy", out var close);
            PlotInfo(c, pl);
            UIKit.Label(c, $"Diğer oyuncular arsanı satın alabilir. Satışta %{Math.Round(fee * 100)} komisyon kesilir. Fiyat, değerin %50 ile %300'ü arasında olmalı.", 26, UIKit.Dim);
            UIKit.KV(c, "Piyasa değeri", UIKit.Full(val));
            var input = UIKit.Input(c, "Fiyat (TL)", false, InputField.ContentType.IntegerNumber);
            input.text = ((long)price).ToString();
            var net = UIKit.KV(c, "Eline geçecek", UIKit.Full(price * (1 - fee)));
            input.onValueChanged.AddListener(s => net.text = UIKit.Full(UIKit.ParseNum(s) * (1 - fee)));
            UIKit.Button(c, "İlana koy", () => A.Call("list_plot", new JObject { ["p_plot"] = pl["id"], ["p_price"] = UIKit.ParseNum(input.text) }, r => { close(); A.Toast("Arsan pazarda"); A.Refresh(); }));
        }

        void AuctionSheet(JToken pl)
        {
            double val = A.PlotValue(pl);
            var c = UIKit.Sheet("Açık artırmaya koy", out var close);
            PlotInfo(c, pl);
            UIKit.KV(c, "Piyasa değeri", UIKit.Full(val));
            var input = UIKit.Input(c, "Başlangıç fiyatı (TL)", false, InputField.ContentType.IntegerNumber);
            input.text = ((long)Math.Round(val * 0.8 / 1000) * 1000).ToString();
            int hours = 6;
            var hs = new[] { 2, 6, 12, 24 };
            UIKit.Label(c, "Süre", 26, UIKit.Dim, FontStyle.Bold);
            UIKit.Segment(c, new[] { "2 saat", "6 saat", "12 saat", "24 saat" }, 1, i => hours = hs[i]);
            UIKit.Label(c, "En yüksek teklifi veren kazanır. Teklif gelmeden iptal edebilirsin.", 26, UIKit.Dim);
            UIKit.Button(c, "Açık artırmayı başlat", () => A.Call("list_auction", new JObject { ["p_plot"] = pl["id"], ["p_start"] = Math.Round(UIKit.ParseNum(input.text)), ["p_hours"] = hours },
                r => { close(); A.Toast("Açık artırma başladı"); tab = 3; A.Refresh(); }));
        }

        void RenewalSheet(JToken pl)
        {
            double rep = N(A.Profile, "reputation");
            double demo = Math.Round(N(pl, "area_m2") * A.Cfg("renewal.demolish_m2", 600) / 1000) * 1000;
            int newFloors = (int)Math.Ceiling(N(pl, "max_floors") * A.Cfg("renewal.floor_bonus", 1.5));
            var c = UIKit.Sheet("Kentsel dönüşüm", out var close);
            UIKit.Label(c, $"Bu arsada eski bir bina var. Kat malikleriyle anlaşırsan bina yıkılır ve kat iznin {newFloors} kata çıkar. Karşılığında yeni binanın bir payı maliklere verilir; satış ve kira gelirin bu pay kadar azalır.", 28, UIKit.Text);
            double share = 0.4;
            Func<double, double> chance = s => Math.Min(0.95, Math.Max(0.05, (s - 0.25) / 0.3 * 0.85 + Math.Min(0.15, rep / 5000)));
            Text ch = null;
            var shares = new[] { 0.25, 0.3, 0.35, 0.4, 0.45, 0.5, 0.55, 0.6 };
            UIKit.Label(c, "Maliklere verilecek pay", 26, UIKit.Dim, FontStyle.Bold);
            UIKit.Segment(c, shares.Take(4).Select(x => "%" + Math.Round(x * 100)).ToArray(), 3, i => { share = shares[i]; ch.text = UIKit.Pct(chance(share)); }, 24);
            UIKit.Segment(c, shares.Skip(4).Select(x => "%" + Math.Round(x * 100)).ToArray(), -1, i => { share = shares[i + 4]; ch.text = UIKit.Pct(chance(share)); }, 24);
            ch = UIKit.KV(c, "Kabul olasılığı", UIKit.Pct(chance(share)), UIKit.Green);
            UIKit.KV(c, "Yıkım bedeli (kabulde)", UIKit.Full(demo));
            UIKit.Label(c, "Reddedilirsen 30 dakika sonra yeniden deneyebilirsin. İtibarın arttıkça malikler sana daha çok güvenir.", 26, UIKit.Dim);
            UIKit.Button(c, "Teklif ver", () => A.Call("negotiate_renewal", new JObject { ["p_plot"] = pl["id"], ["p_share"] = share }, r =>
            {
                close();
                if (B(r, "ok")) A.Toast($"Anlaşma sağlandı! Kat izni {N(r, "max_floors")} kata çıktı.");
                else A.Toast("Kat malikleri teklifini reddetti. 30 dakika sonra yeniden dene.", true);
                A.Refresh();
            }));
        }

        /* ---------- Oyuncu ilanları ---------- */
        void Listings()
        {
            UIKit.Label(body, "Diğer oyuncuların satışa çıkardığı arsalar. Kendi arsanı Arsalarım sekmesindeki 'Pazara koy' ile ilana koyabilirsin.", 26, UIKit.Dim);
            var wait = UIKit.Label(body, "Yükleniyor…", 30, UIKit.Dim);
            A.Call("get_listings", new JObject { ["p_kind"] = "plot" }, rows =>
            {
                if (tab != 2 || body == null) return;
                if (wait) UnityEngine.Object.Destroy(wait.gameObject);
                var arr = rows as JArray;
                if (arr == null || arr.Count == 0) { UIKit.Label(body, "Şu an arsa ilanı yok.", 30, UIKit.Dim); return; }
                foreach (var r in arr)
                {
                    var card = UIKit.CardBox(body);
                    UIKit.Label(card, S(r, "place"), 32, UIKit.Text, FontStyle.Bold);
                    string z = S(r, "zoning");
                    UIKit.Label(card, $"{(App.Zoning.ContainsKey(z ?? "") ? App.Zoning[z] : z)} · {UIKit.N0(N(r, "area_m2"))} m² · en fazla {r["max_floors"]} kat", 26, UIKit.Dim);
                    double ratio = N(r, "price") / Math.Max(1, N(r, "plot_value"));
                    UIKit.Label(card, $"Fiyat {UIKit.Money(N(r, "price"))} · değer {UIKit.Money(N(r, "plot_value"))} · " + (ratio < 0.97 ? $"%{Math.Round((1 - ratio) * 100)} ucuz" : ratio > 1.03 ? $"%{Math.Round((ratio - 1) * 100)} pahalı" : "piyasa fiyatı"), 26, ratio < 0.97 ? UIKit.Green : UIKit.Dim);
                    UIKit.Label(card, S(r, "seller") + (B(r, "mine") ? " (sen)" : "") + " · kalan " + Left(r["expires_at"]), 24, UIKit.Dim);
                    string id = S(r, "id");
                    if (B(r, "mine"))
                        UIKit.Button(card, "İlanı kaldır", () => A.Call("cancel_listing", new JObject { ["p_id"] = id }, x => { A.Toast("İlan kaldırıldı"); A.Refresh(); }), false, 28);
                    else
                    {
                        var b = UIKit.Button(card, "Satın al · " + UIKit.Money(N(r, "price")), () => A.Call("buy_listing", new JObject { ["p_id"] = id }, x => { A.Toast("Arsa senin!"); A.Refresh(); }), true, 28);
                        b.interactable = A.Cash >= N(r, "price");
                    }
                }
            });
        }

        /* ---------- Açık artırma ---------- */
        void Auctions()
        {
            UIKit.Label(body, "Devlet düzenli olarak değerli arsaları açık artırmaya çıkarır. Teklifin geçilirse paran hemen iade edilir.", 26, UIKit.Dim);
            var wait = UIKit.Label(body, "Yükleniyor…", 30, UIKit.Dim);
            A.Call("get_auctions", null, r =>
            {
                if (tab != 3 || body == null) return;
                if (wait) UnityEngine.Object.Destroy(wait.gameObject);
                var act = r["active"] as JArray;
                if (act == null || act.Count == 0) { UIKit.Label(body, "Şu an açık artırma yok. Yenisi en geç iki saat içinde gelir.", 30, UIKit.Dim); return; }
                foreach (var a in act)
                {
                    var card = UIKit.CardBox(body);
                    UIKit.Label(card, $"{S(a, "city")} / {S(a, "district")}", 32, UIKit.Text, FontStyle.Bold);
                    string z = S(a, "zoning");
                    UIKit.Label(card, $"{(App.Zoning.ContainsKey(z ?? "") ? App.Zoning[z] : z)} · {UIKit.N0(N(a, "area_m2"))} m² · değer {UIKit.Money(N(a, "value"))}", 26, UIKit.Dim);
                    UIKit.Label(card, (N(a, "current_bid") > 0 ? $"En yüksek teklif {UIKit.Money(N(a, "current_bid"))} · {N(a, "bid_count")} teklif" : $"Başlangıç {UIKit.Money(N(a, "start_price"))}")
                        + " · " + (B(a, "is_state") ? "Devlet" : S(a, "seller")) + " · kalan " + Left(a["ends_at"]), 26, B(a, "i_lead") ? UIKit.Green : UIKit.Dim);
                    var aa = a;
                    if (B(a, "is_mine"))
                    {
                        if (N(a, "bid_count") == 0) UIKit.Button(card, "Açık artırmayı iptal et", () => A.Call("cancel_auction", new JObject { ["p_auction"] = aa["id"] }, x => { A.Toast("İptal edildi"); A.Refresh(); }), false, 28);
                    }
                    else if (B(a, "i_lead")) UIKit.Label(card, "En yüksek teklif sende", 28, UIKit.Green, FontStyle.Bold);
                    else UIKit.Button(card, "Teklif ver", () => BidSheet(aa), true, 28);
                }
            });
        }

        void BidSheet(JToken a)
        {
            var c = UIKit.Sheet("Teklif ver", out var close);
            UIKit.KV(c, "Arsa", $"{S(a, "city")} / {S(a, "district")}");
            UIKit.KV(c, "Piyasa değeri", UIKit.Full(N(a, "value")));
            UIKit.KV(c, "Şu anki teklif", N(a, "current_bid") > 0 ? UIKit.Full(N(a, "current_bid")) : "—");
            UIKit.KV(c, "En az", UIKit.Full(N(a, "min_bid")));
            UIKit.KV(c, "Kasan", UIKit.Full(A.Cash));
            var input = UIKit.Input(c, "Teklif (TL)", false, InputField.ContentType.IntegerNumber);
            input.text = ((long)N(a, "min_bid")).ToString();
            UIKit.Label(c, "Teklif tutarı hemen kasandan düşer. Geçilirsen tamamı iade edilir.", 26, UIKit.Dim);
            UIKit.Button(c, "Teklifi gönder", () =>
            {
                double amt = Math.Round(UIKit.ParseNum(input.text));
                if (amt < N(a, "min_bid")) { A.Toast("Teklif en az " + UIKit.Full(N(a, "min_bid")) + " olmalı", true); return; }
                A.Call("place_bid", new JObject { ["p_auction"] = a["id"], ["p_amount"] = amt }, r => { close(); A.Toast("Teklifin alındı"); A.Refresh(); });
            });
        }
    }
}
