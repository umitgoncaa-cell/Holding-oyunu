using System;
using System.Collections.Generic;
using HoldingSim.UI;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace HoldingSim.Screens
{
    public class TendersScreen : ScreenBase
    {
        public override string NavId => "tenders";
        RectTransform body;

        public override void Build(RectTransform host)
        {
            base.Build(host);
            var c = Page("Kamu ihaleleri");
            Invites(c);
            UIKit.Label(c, "Teklifler kapalı zarfla verilir. Puan: fiyat %60, itibar %25, geçmiş kalite %15. Teklif verirken keşif bedelinin %2'si teminat olarak alınır, ihale bitince iade edilir.", 26, UIKit.Dim);
            body = UIKit.VStack(c, 20);
            UIKit.Label(body, "Yükleniyor…", 30, UIKit.Dim);
            string now = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
            JArray open = null, past = null, bids = null;
            int pending = 3;
            Action draw = () => { if (--pending == 0 && body != null) Draw(open, past, bids); };
            A.StartCoroutine(A.Db.Select("tenders?select=*&status=eq.acik&closes_at=gt." + now + "&order=closes_at", (r, e) => { open = r ?? new JArray(); draw(); }));
            A.StartCoroutine(A.Db.Select("tenders?select=*&status=neq.acik&order=closes_at.desc&limit=10", (r, e) => { past = r ?? new JArray(); draw(); }));
            A.StartCoroutine(A.Db.Select("tender_bids?select=*&order=created_at.desc&limit=50", (r, e) => { bids = r ?? new JArray(); draw(); }));
        }

        static void Invites(Transform c)
        {
            foreach (var x in A.Invites)
            {
                if (B(x, "accepted")) continue;
                var card = UIKit.CardBox(c, UIKit.AccDark);
                UIKit.Label(card, "Konsorsiyum daveti", 26, UIKit.Acc, FontStyle.Bold);
                UIKit.Label(card, S(x, "tender"), 32, UIKit.Text, FontStyle.Bold);
                double share = N(x, "share");
                UIKit.Label(card, $"{S(x, "lead")} seni %{Math.Round(share * 100)} ortak olarak davet etti · teklif {UIKit.Money(N(x, "amount"))}", 26, UIKit.Text);
                UIKit.Label(card, $"Payına düşen teminat {UIKit.Money(N(x, "deposit") * share)} · kazanılırsa maliyet payın {UIKit.Money(N(x, "estimated_cost") * 0.8 * share * A.Cfg("market.construction_index", 1))} · hakediş payın {UIKit.Money(N(x, "amount") * share)}", 24, UIKit.Dim);
                var row = UIKit.HStack(card, 10);
                var bid = x["bid_id"];
                UIKit.Button(row, "Kabul et", () => A.Call("respond_consortium", new JObject { ["p_bid"] = bid, ["p_accept"] = true }, r => { A.Toast("Konsorsiyuma katıldın"); A.Refresh(); }), true, 28);
                UIKit.Button(row, "Reddet", () => A.Call("respond_consortium", new JObject { ["p_bid"] = bid, ["p_accept"] = false }, r => { A.Toast("Davet reddedildi"); A.Refresh(); }), false, 28);
            }
        }

        bool IsMine(JToken bid)
        {
            foreach (var c in A.Companies) if (S(c, "id") == S(bid, "company_id")) return true;
            return false;
        }

        void Draw(JArray open, JArray past, JArray bids)
        {
            UIKit.Clear(body);
            int tier = (int)N(A.Profile, "tier", 1);
            double rep = N(A.Profile, "reputation");
            if (open.Count == 0) UIKit.Label(body, "Şu an açık ihale yok. Yenileri sık sık açılır.", 30, UIKit.Dim);
            foreach (var t in open)
            {
                JToken myBid = null;
                foreach (var b in bids) if (S(b, "tender_id") == S(t, "id") && IsMine(b)) myBid = b;
                var card = UIKit.CardBox(body);
                bool cons = N(t, "min_partners") > 0;
                UIKit.Label(card, S(t, "title") + (cons ? " · KONSORSİYUM" : ""), 32, cons ? UIKit.Acc : UIKit.Text, FontStyle.Bold);
                string city = A.Cities.TryGetValue((int)N(t, "city_id"), out var ci) ? (string)ci["name"] : "";
                UIKit.Label(card, $"{city} · keşif {UIKit.Money(N(t, "estimated_cost"))} · teminat {UIKit.Money(N(t, "deposit"))}", 26, UIKit.Dim);
                UIKit.Label(card, $"Şart: {App.Tiers[Mathf.Clamp((int)N(t, "min_tier", 1) - 1, 0, 5)]} ve {UIKit.N0(N(t, "min_reputation"))} itibar · kapanışa {Left(t["closes_at"])}", 26, UIKit.Dim);
                if (myBid != null) { UIKit.Label(card, "Teklifin: " + UIKit.Money(N(myBid, "amount")) + ConsText(myBid), 28, UIKit.Green, FontStyle.Bold); continue; }
                bool ok = tier >= N(t, "min_tier", 1) && rep >= N(t, "min_reputation");
                var tt = t;
                var btn = UIKit.Button(card, ok ? "Teklif ver" : "Şartları karşılamıyorsun", () => BidSheet(tt), ok, 28);
                btn.interactable = ok && A.Companies.Count > 0;
            }
            if (past.Count > 0)
            {
                UIKit.Label(body, "Sonuçlanan ihaleler", 34, UIKit.Text, FontStyle.Bold);
                foreach (var t in past)
                {
                    JToken myBid = null;
                    foreach (var b in bids) if (S(b, "tender_id") == S(t, "id") && IsMine(b)) myBid = b;
                    bool won = myBid != null && S(t, "winner_bid_id") == S(myBid, "id");
                    var card = UIKit.CardBox(body, UIKit.Card, 22, 6);
                    UIKit.Label(card, S(t, "title"), 28, UIKit.Text, FontStyle.Bold);
                    UIKit.Label(card, myBid == null ? "Teklif vermedin" : won ? "Kazandın! Proje Projeler sekmesinde." : "Kaybettin · teminatın iade edildi", 26, won ? UIKit.Green : UIKit.Dim);
                }
            }
        }

        static string ConsText(JToken bid)
        {
            var cons = bid["consortium"] as JArray;
            if (cons == null || cons.Count == 0) return "";
            var parts = new List<string>();
            foreach (var x in cons) parts.Add(S(x, "name") + (B(x, "accepted") ? " (onayladı)" : " (bekliyor)"));
            return "\nOrtaklar: " + string.Join(", ", parts);
        }

        void BidSheet(JToken t)
        {
            double est = N(t, "estimated_cost");
            bool cons = N(t, "min_partners") > 0;
            var c = UIKit.Sheet(S(t, "title"), out var close);
            UIKit.KV(c, "Keşif bedeli", UIKit.Full(est));
            UIKit.KV(c, "Teminat", UIKit.Full(N(t, "deposit")));
            UIKit.KV(c, "Kazanırsan inşaat maliyeti", UIKit.Full(est * 0.8 * A.Cfg("market.construction_index", 1)));
            string co = S(A.Companies[0], "id");
            if (A.Companies.Count > 1)
            {
                var names = new List<string>();
                foreach (var x in A.Companies) names.Add(S(x, "name"));
                UIKit.Segment(c, names.ToArray(), 0, i => co = S(A.Companies[i], "id"), 24);
            }
            UIKit.Label(c, "Teklif tutarı (keşfin %70–110'u)", 26, UIKit.Dim, FontStyle.Bold);
            var input = UIKit.Input(c, "Teklif (TL)", false, InputField.ContentType.IntegerNumber);
            input.text = ((long)Math.Round(est * 0.92 / 1000) * 1000).ToString();
            var pcts = new[] { 0.75, 0.85, 0.92, 1.0 };
            UIKit.Segment(c, new[] { "%75", "%85", "%92", "%100" }, 2, i => input.text = ((long)Math.Round(est * pcts[i] / 1000) * 1000).ToString(), 24);
            UIKit.Label(c, "Düşük teklif fiyat puanını artırır ama kazanırsan hakediş de o kadar olur.", 24, UIKit.Dim);

            var shares = new Dictionary<string, double>();
            var partnersBox = UIKit.VStack(c, 14);
            if (A.GuildMember != null)
            {
                UIKit.Label(partnersBox, "Yükleniyor…", 26, UIKit.Dim);
                A.Call("guild_info", new JObject(), g =>
                {
                    if (partnersBox == null) return;
                    UIKit.Clear(partnersBox);
                    var members = g?["members"] as JArray;
                    int n = 0;
                    if (members != null) foreach (var m in members) if (!B(m, "me")) n++;
                    if (n == 0) { UIKit.Label(partnersBox, cons ? "Ortaklığında davet edebileceğin başka üye yok." : "Ortaklığında başka üye yok.", 26, cons ? UIKit.Red : UIKit.Dim); return; }
                    UIKit.Label(partnersBox, "Konsorsiyum ortakları " + (cons ? "(zorunlu)" : "(isteğe bağlı)"), 28, UIKit.Acc, FontStyle.Bold);
                    var opts = new[] { 0.0, 0.1, 0.2, 0.3, 0.4, 0.5 };
                    foreach (var m in members)
                    {
                        if (B(m, "me")) continue;
                        string pid = S(m, "id");
                        UIKit.Label(partnersBox, S(m, "name") + " · " + App.Tiers[Mathf.Clamp((int)N(m, "tier", 1) - 1, 0, 5)], 26, UIKit.Text);
                        UIKit.Segment(partnersBox, new[] { "Yok", "%10", "%20", "%30", "%40", "%50" }, 0, i => shares[pid] = opts[i], 22);
                    }
                    UIKit.Label(partnersBox, $"Ortaklar daveti kabul edince teminat paylarını öder. Kazanırsanız maliyet ve hakediş paylara göre bölünür. Kabul eden her ortak puana +{A.Cfg("consortium.bonus_per_partner", 5)} ekler.", 24, UIKit.Dim);
                });
            }
            else if (cons) UIKit.Label(partnersBox, "Bu büyük ihale yalnızca konsorsiyumla teklif kabul ediyor. Önce bir ortaklığa katıl (Diğer > Ortaklık).", 26, UIKit.Red);

            UIKit.Button(c, "Teklifi gönder", () =>
            {
                double amt = Math.Round(UIKit.ParseNum(input.text));
                if (amt < est * 0.7 || amt > est * 1.1) { A.Toast("Teklif keşfin %70 ile %110'u arasında olmalı", true); return; }
                var partners = new JArray(); double tot = 0;
                foreach (var kv in shares) if (kv.Value > 0) { partners.Add(new JObject { ["player"] = kv.Key, ["share"] = kv.Value }); tot += kv.Value; }
                if (cons && partners.Count < N(t, "min_partners")) { A.Toast("Bu ihale için en az " + N(t, "min_partners") + " ortak seçmelisin", true); return; }
                if (tot > 0.7) { A.Toast("Ortakların toplam payı en fazla %70 olabilir", true); return; }
                var args = new JObject { ["p_tender"] = t["id"], ["p_company"] = co, ["p_amount"] = amt };
                args["p_partners"] = partners.Count > 0 ? (JToken)partners : JValue.CreateNull();
                A.Call("place_tender_bid", args, r => { close(); A.Toast(partners.Count > 0 ? "Teklif verildi, ortaklarına davet gitti" : "Teklifin alındı"); A.Refresh(); });
            });
        }
    }
}
