using System;
using System.Collections.Generic;
using HoldingSim.UI;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace HoldingSim.Screens
{
    public class BankScreen : SubScreen
    {
        static int tab;
        static readonly Dictionary<string, string> LoanSt = new Dictionary<string, string>
        { ["aktif"] = "Aktif", ["gecikmede"] = "Gecikmede", ["temerrut"] = "Temerrüt", ["kapandi"] = "Kapandı" };
        RectTransform body;

        public override void Build(RectTransform host)
        {
            base.Build(host);
            var c = SubPage("Banka ve borsa");
            UIKit.Segment(c, new[] { "Kredi", "Borsa" }, tab, i => { tab = i; A.Redraw(); });
            body = UIKit.VStack(c, 20);
            UIKit.Label(body, "Yükleniyor…", 30, UIKit.Dim);
            if (tab == 0) A.Call("loan_offer", null, o => { if (body != null) Loans((JObject)o); });
            else A.Call("get_market", null, m => { if (body != null) Market((JObject)m); });
        }

        // ---------- Kredi ----------
        void Loans(JObject o)
        {
            UIKit.Clear(body);
            var card = UIKit.CardBox(body);
            UIKit.Label(card, "Banka kredisi", 34, UIKit.Text, FontStyle.Bold);
            UIKit.KV(card, "Teminatsız limit", UIKit.Money(N(o, "limit")));
            UIKit.KV(card, "Günlük faiz", UIKit.Pct(N(o, "daily_rate"), 2));
            var col = o["collateral"] as JArray ?? new JArray();
            string cannot = B(o, "overdue") ? "Ödenmemiş taksitin varken yeni kredi çekemezsin."
                : N(o, "active_count") >= 3 ? "En fazla 3 aktif kredin olabilir."
                : (N(o, "limit") < 100000 && col.Count == 0) ? "Kredi limitin şu an yetersiz. Seviye atla ya da arsanı teminat göster." : null;
            if (cannot != null) UIKit.Label(card, cannot, 26, UIKit.Red);
            var b = UIKit.Button(card, "Kredi çek", () => LoanSheet(o));
            b.interactable = cannot == null;
            UIKit.Label(card, "Arsanı teminat gösterirsen limitin arsa değerinin %70'i kadar artar ve faiz %20 düşer. Taksitler her gün, geliri topladığında kasandan otomatik ödenir. Üç taksit kaçarsa teminattaki arsa bankaya geçer. Erken kapatırsan kalan faizin yarısından kurtulursun.", 24, UIKit.Dim);

            var list = UIKit.CardBox(body);
            UIKit.Label(list, "Kredilerim", 34, UIKit.Text, FontStyle.Bold);
            if (A.Loans.Count == 0) UIKit.Label(list, "Aktif kredin yok.", 28, UIKit.Dim);
            foreach (var l in A.Loans)
            {
                string st = S(l, "status");
                bool bad = st != "aktif";
                var r = UIKit.CardBox(list, UIKit.Card2, 18, 6);
                UIKit.Label(r, $"{UIKit.Money(N(l, "principal"))} · {N(l, "term_days")} gün" + (S(l, "collateral_plot_id") != null ? " · teminatlı" : ""), 30, UIKit.Text, FontStyle.Bold);
                UIKit.Label(r, $"Kalan borç {UIKit.Full(N(l, "remaining"))} · taksit {UIKit.Money(N(l, "installment"))}/gün", 26, UIKit.Dim);
                UIKit.Label(r, bad ? $"{(LoanSt.ContainsKey(st ?? "") ? LoanSt[st] : st)} · kaçan taksit {N(l, "missed_payments")}/3" : "Sonraki taksit: " + Time(l["next_payment_at"]).ToLocalTime().ToString("dd.MM HH:mm"), 26, bad ? UIKit.Red : UIKit.Dim);
                double paid = 1 - N(l, "remaining") / Math.Max(1, N(l, "total_due", 1));
                UIKit.ProgressBar(r, (float)paid, UIKit.Green);
                if (st != "temerrut")
                {
                    var ll = l;
                    UIKit.Button(r, "Erken kapat", () => RepaySheet(ll), false, 26);
                }
            }
        }

        void LoanSheet(JObject o)
        {
            var col = o["collateral"] as JArray ?? new JArray();
            var c = UIKit.Sheet("Kredi çek", out var close);
            int colIdx = 0; // 0 = teminatsız
            Action upd = () => { };
            var terms = new List<int>();
            foreach (var t in (o["terms"] as JArray ?? new JArray { 7, 14, 30 })) terms.Add((int)t);
            int days = terms.Contains(14) ? 14 : terms[0];
            Func<double> lim = () => N(o, "limit") + (colIdx > 0 ? N(col[colIdx - 1], "extra") : 0);
            Func<double> rate = () => colIdx > 0 ? N(o, "collateral_rate") : N(o, "daily_rate");

            if (col.Count > 0)
            {
                UIKit.Label(c, "Teminat", 26, UIKit.Dim, FontStyle.Bold);
                var labels = new List<string> { "Teminatsız" };
                foreach (var x in col) labels.Add($"{S(x, "city")}/{S(x, "district")} +{UIKit.Money(N(x, "extra"))}");
                var colBox = UIKit.VStack(c, 8);
                UIKit.Segment(colBox, labels.ToArray(), 0, i => { colIdx = i; upd(); }, 20);
            }
            UIKit.Label(c, "Tutar (TL, en az 100.000)", 26, UIKit.Dim, FontStyle.Bold);
            var amount = UIKit.Input(c, "Tutar", false, InputField.ContentType.IntegerNumber);
            var fr = new[] { 0.25, 0.5, 0.75, 1.0 };
            UIKit.Segment(c, new[] { "%25", "%50", "%75", "Limit" }, -1, i => { amount.text = ((long)(Math.Floor(lim() * fr[i] / 1000) * 1000)).ToString(); upd(); }, 24);
            UIKit.Label(c, "Vade", 26, UIKit.Dim, FontStyle.Bold);
            var tl = new List<string>();
            foreach (var d in terms) tl.Add(d + " gün");
            UIKit.Segment(c, tl.ToArray(), terms.IndexOf(days), i => { days = terms[i]; upd(); }, 24);
            var kLim = UIKit.KV(c, "Limit", "—");
            var kRate = UIKit.KV(c, "Günlük faiz", "—");
            var kInt = UIKit.KV(c, "Toplam faiz", "—", UIKit.Red);
            var kTot = UIKit.KV(c, "Toplam geri ödeme", "—");
            var kInst = UIKit.KV(c, "Günlük taksit", "—");
            upd = () =>
            {
                double a = UIKit.ParseNum(amount.text), L = lim(), R = rate();
                bool ok = a >= 100000 && a <= L;
                double tot = a * (1 + R * days);
                kLim.text = UIKit.Full(L);
                kRate.text = UIKit.Pct(R, 2);
                kInt.text = ok ? UIKit.Full(tot - a) : "—";
                kTot.text = ok ? UIKit.Full(tot) : "—";
                kInst.text = ok ? UIKit.Full(tot / days) : "—";
            };
            amount.onValueChanged.AddListener(_ => upd());
            upd();

            UIKit.Button(c, "Krediyi çek", () =>
            {
                double a = Math.Round(UIKit.ParseNum(amount.text));
                if (a < 100000) { A.Toast("En az 100.000 TL kredi çekebilirsin", true); return; }
                if (a > lim()) { A.Toast("Limitini aşıyorsun", true); return; }
                var args = new JObject { ["p_amount"] = a, ["p_days"] = days };
                args["p_collateral"] = colIdx > 0 ? col[colIdx - 1]["id"] : JValue.CreateNull();
                A.Call("take_loan", args, r => { close(); A.Toast("Kredi hesabına geçti: +" + UIKit.Full(a)); A.Refresh(); });
            });
        }

        void RepaySheet(JToken l)
        {
            var c = UIKit.Sheet("Krediyi erken kapat", out var close);
            double rem = N(l, "remaining");
            double principalLeft = N(l, "principal") * (rem / Math.Max(1, N(l, "total_due", 1)));
            double est = principalLeft + (rem - principalLeft) * 0.5;
            UIKit.KV(c, "Kalan borç", UIKit.Full(rem));
            UIKit.KV(c, "Tahmini kapama tutarı", UIKit.Full(est), UIKit.Acc);
            UIKit.KV(c, "Kasan", UIKit.Full(A.Cash));
            UIKit.Label(c, "Kalan faizin yarısı silinir. Kesin tutarı banka hesaplar.", 24, UIKit.Dim);
            UIKit.Button(c, "Kapat", () => A.Call("repay_loan", new JObject { ["p_loan"] = l["id"] }, r =>
            {
                close(); A.Toast("Kredi kapatıldı: −" + UIKit.Full((double)r)); A.Refresh();
            }));
        }

        // ---------- Borsa ----------
        static string KindTag(string k) => k == "gold" ? "Altın" : k == "fx" ? "Döviz" : k == "fund" ? "Fon" : "Hisse";

        void Market(JObject m)
        {
            UIKit.Clear(body);
            var items = m["items"] as JArray ?? new JArray();
            double value = 0, cost = 0; int held = 0;
            foreach (var i in items) if (N(i, "qty") > 0) { held++; value += N(i, "qty") * N(i, "price"); cost += N(i, "qty") * N(i, "avg_cost"); }
            var top = UIKit.CardBox(body);
            UIKit.KV(top, "Portföy değeri", UIKit.Full(value));
            if (held > 0)
            {
                double pl = value - cost;
                UIKit.KV(top, "Kâr / zarar", (pl >= 0 ? "+" : "") + UIKit.Money(pl) + (cost > 0 ? " (" + UIKit.Pct(pl / cost, 2) + ")" : ""), pl >= 0 ? UIKit.Green : UIKit.Red);
            }
            else UIKit.Label(top, "Henüz yatırımın yok. Aşağıdan bir araç seçip alım yapabilirsin.", 24, UIKit.Dim);
            UIKit.Label(body, $"Fiyatlar her saat güncellenir. Hisseler ve fonlar oyun içi hayalidir. Her işlemde {UIKit.Pct(N(m, "fee"), 2)} ücret alınır.", 24, UIKit.Dim);
            double fee = N(m, "fee");
            foreach (var i in items)
            {
                var card = UIKit.CardBox(body, UIKit.Card, 22, 4);
                int lvl = (int)N(i, "unlock_level");
                bool locked = A.Level < lvl;
                double p = N(i, "price"), p24 = N(i, "price_24h");
                string ch = p24 > 0 ? UIKit.Pct(p / p24 - 1, 2) : "—";
                UIKit.Label(card, $"{S(i, "name")} · {KindTag(S(i, "kind"))}", 30, UIKit.Text, FontStyle.Bold);
                UIKit.Label(card, locked ? $"Seviye {lvl}'de açılır" : $"{Price(p)} / {S(i, "unit")} · 24s {ch}", 26, locked ? UIKit.Dim : (p24 <= 0 || p >= p24 ? UIKit.Green : UIKit.Red));
                if (N(i, "qty") > 0) UIKit.Label(card, $"Sende {Qty(N(i, "qty"))} {S(i, "unit")} · ort. maliyet {Price(N(i, "avg_cost"))}", 24, UIKit.Acc);
                if (!locked)
                {
                    var ii = i;
                    UIKit.Button(card, "Al / sat", () => TradeSheet(ii, fee), false, 26);
                }
            }
        }

        static string Price(double p) => p >= 100 ? UIKit.Full(p) : UIKit.Fmt(p, "#,0.00") + " TL";
        static string Qty(double q) => UIKit.Fmt(q, "#,0.####");

        void TradeSheet(JToken i, double fee)
        {
            double price = N(i, "price"), held = N(i, "qty"), avg = N(i, "avg_cost"), cash = A.Cash;
            var c = UIKit.Sheet(S(i, "name"), out var close);
            UIKit.Label(c, Price(price) + " / " + S(i, "unit"), 40, UIKit.Text, FontStyle.Bold);
            if (held > 0)
            {
                UIKit.KV(c, "Elindeki", Qty(held) + " " + S(i, "unit"));
                UIKit.KV(c, "Ortalama maliyet", Price(avg));
                UIKit.KV(c, "Kâr / zarar", (price >= avg ? "+" : "") + UIKit.Full(held * (price - avg)), price >= avg ? UIKit.Green : UIKit.Red);
            }
            bool sell = false;
            Action upd = () => { };
            InputField qty = null;
            if (held > 0) UIKit.Segment(c, new[] { "Alış", "Satış" }, 0, k => { sell = k == 1; qty.text = ""; upd(); });
            UIKit.Label(c, $"Miktar ({S(i, "unit")})", 26, UIKit.Dim, FontStyle.Bold);
            qty = UIKit.Input(c, "0");
            var fr = new[] { 0.25, 0.5, 0.75, 1.0 };
            UIKit.Segment(c, new[] { "%25", "%50", "%75", "Tümü" }, -1, k =>
            {
                double q = sell ? (fr[k] == 1 ? held : Math.Floor(held * fr[k] * 10000) / 10000) : Math.Floor(Math.Max(0, cash) * fr[k] / (price * (1 + fee)) * 10000) / 10000;
                qty.text = UIKit.Fmt(q, "0.####");
                upd();
            }, 24);
            var kG = UIKit.KV(c, "Tutar", "0 TL");
            var kF = UIKit.KV(c, "İşlem ücreti", "0 TL");
            var kN = UIKit.KV(c, "Ödenecek", "0 TL");
            var kA = UIKit.KV(c, "İşlem sonrası kasa", UIKit.Full(cash));
            upd = () =>
            {
                double q = UIKit.ParseNum(qty.text), g = q > 0 ? q * price : 0, f = g * fee, net = sell ? g - f : g + f;
                kG.text = UIKit.Full(g); kF.text = UIKit.Full(f);
                kN.text = (sell ? "Kasana girecek: " : "") + UIKit.Full(net);
                kA.text = UIKit.Full(cash + (sell ? net : -net));
            };
            qty.onValueChanged.AddListener(_ => upd());

            UIKit.Button(c, "Onayla", () =>
            {
                double q = UIKit.ParseNum(qty.text);
                if (!(q > 0)) { A.Toast("Geçerli bir miktar yaz", true); return; }
                if (!sell && q * price < 1000) { A.Toast("En az 1.000 TL'lik alım yapabilirsin", true); return; }
                if (sell && q > held + 1e-6) { A.Toast("Elindeki miktardan fazlasını satamazsın", true); return; }
                A.Call("trade", new JObject { ["p_symbol"] = i["symbol"], ["p_side"] = sell ? "sell" : "buy", ["p_qty"] = sell ? Math.Min(q, held) : q }, r =>
                {
                    close();
                    A.Toast($"{Qty(N(r, "qty"))} {S(i, "unit")} {S(i, "name")} {(sell ? "satıldı: +" : "alındı: −")}{UIKit.Full(N(r, "total"))}");
                    A.Refresh();
                });
            });
        }
    }
}
