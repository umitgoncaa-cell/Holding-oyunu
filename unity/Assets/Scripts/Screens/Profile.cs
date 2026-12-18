using System.Collections.Generic;
using HoldingSim.Net;
using HoldingSim.UI;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace HoldingSim.Screens
{
    public class ProfileScreen : SubScreen
    {
        static readonly Dictionary<string, string> Ledger = new Dictionary<string, string>
        {
            ["baslangic"] = "Başlangıç sermayesi", ["arsa"] = "Arsa alımı", ["satis"] = "Satış", ["sirket"] = "Şirket kuruluşu", ["insaat"] = "İnşaat",
            ["teslim"] = "Proje teslimi", ["kira"] = "Kira geliri", ["maas"] = "Maaş ve personel", ["kredi"] = "Kredi", ["taksit"] = "Kredi taksiti",
            ["gorev"] = "Görev ödülü", ["gunluk"] = "Günlük ödül", ["trade"] = "Borsa", ["makine"] = "İş makinesi", ["reklam"] = "Reklam ödülü",
            ["hizlandirma"] = "Hızlandırma", ["acik_artirma"] = "Açık artırma", ["magaza"] = "Mağaza", ["vip"] = "VIP", ["ihale"] = "Kamu ihalesi",
            ["hakedis"] = "Hakediş", ["malzeme"] = "Malzeme", ["egitim"] = "Eğitim", ["basarim"] = "Başarım ödülü", ["olay"] = "Olay",
            ["admin"] = "Yönetici düzeltmesi", ["sigorta"] = "Deprem sigortası", ["onarim"] = "Deprem onarımı", ["ortaklik"] = "Ortaklık",
            ["pazar"] = "Oyuncu pazarı", ["donusum"] = "Kentsel dönüşüm", ["prestij"] = "Prestij", ["bolge"] = "Bölge açma", ["denetim"] = "Belediye denetimi"
        };

        public override void Build(RectTransform host)
        {
            base.Build(host);
            var c = SubPage("Profil");
            var p = A.Profile;

            var me = UIKit.CardBox(c, UIKit.Card2);
            UIKit.Label(me, S(p, "username") ?? "Oyuncu", 40, UIKit.Text, FontStyle.Bold);
            UIKit.KV(me, "Seviye", A.Level.ToString());
            UIKit.KV(me, "Kademe", App.Tiers[Mathf.Clamp((int)N(p, "tier", 1) - 1, 0, 5)]);
            UIKit.KV(me, "İtibar", UIKit.N0(N(p, "reputation")));
            UIKit.KV(me, "Elmas", UIKit.N0(N(p, "diamonds")));
            UIKit.KV(me, "Kasa", UIKit.Full(A.Cash));
            if (N(p, "prestige") > 0) UIKit.KV(me, "Prestij", N(p, "prestige").ToString(), UIKit.Acc);
            UIKit.Button(me, "Kullanıcı adını değiştir", RenameSheet, false, 28);

            InsuranceCard(c);

            var pres = UIKit.CardBox(c);
            UIKit.Label(pres, "Prestij", 32, UIKit.Text, FontStyle.Bold);
            var presBody = UIKit.VStack(pres, 10);
            UIKit.Label(presBody, "Yükleniyor…", 26, UIKit.Dim);
            A.Call("prestige_status", new JObject(), s => { if (presBody != null) Prestige(presBody, s); });

            var ach = UIKit.CardBox(c);
            UIKit.Label(ach, "Başarımlar", 32, UIKit.Text, FontStyle.Bold);
            var achBody = UIKit.VStack(ach, 10);
            UIKit.Label(achBody, "Yükleniyor…", 26, UIKit.Dim);
            A.Call("get_my_achievements", null, bs => { if (achBody != null) Achievements(achBody, bs as JArray ?? new JArray()); });

            var led = UIKit.CardBox(c);
            UIKit.Label(led, "Hesap hareketleri", 32, UIKit.Text, FontStyle.Bold);
            var ledBody = UIKit.VStack(led, 8);
            UIKit.Label(ledBody, "Yükleniyor…", 26, UIKit.Dim);
            A.StartCoroutine(A.Db.Select("transactions?select=*&player_id=eq." + A.Db.UserId + "&order=id.desc&limit=40", (rows, e) =>
            {
                if (ledBody == null) return;
                UIKit.Clear(ledBody);
                if (rows == null || rows.Count == 0) { UIKit.Label(ledBody, "Hareket yok.", 26, UIKit.Dim); return; }
                foreach (var l in rows)
                {
                    string kind = S(l, "kind"), cur = S(l, "currency") ?? "cash";
                    double amt = N(l, "amount");
                    string v = cur == "diamond" ? UIKit.N0(amt) + " elmas" : cur == "reputation" ? UIKit.N0(amt) + " itibar" : UIKit.Money(amt);
                    var row = UIKit.HStack(ledBody, 10);
                    var left = UIKit.VStack(row, 2);
                    UIKit.Width(left.gameObject, 560, true);
                    UIKit.Label(left, kind != null && Ledger.ContainsKey(kind) ? Ledger[kind] : kind, 26, UIKit.Text, FontStyle.Bold);
                    string note = S(l, "note");
                    UIKit.Label(left, (note != null ? note + " · " : "") + Time(l["created_at"]).ToLocalTime().ToString("dd.MM HH:mm"), 22, UIKit.Dim);
                    var val = UIKit.Label(row, (amt > 0 ? "+" : "") + v, 26, amt < 0 ? UIKit.Red : UIKit.Green, FontStyle.Bold, TextAnchor.MiddleRight);
                    UIKit.Width(val.gameObject, 280);
                }
            }));

            var store = UIKit.CardBox(c);
            UIKit.Label(store, "Mağaza ve VIP", 32, UIKit.Text, FontStyle.Bold);
            UIKit.Label(store, "Android sürümünde mağaza henüz kapalı. Satın almalar Google Play üzerinden ve sunucuda doğrulanarak eklenecek. Satın alınan hiçbir şey gerçek paraya çevrilemez ve rakiplere doğrudan üstünlük vermez.", 24, UIKit.Dim);

            var acc = UIKit.CardBox(c);
            UIKit.KV(acc, "E-posta", A.Db.Email ?? "—");
            UIKit.KV(acc, "Sürüm", Application.version + " (derleme " + Updater.CurrentBuild + ")");
            UIKit.Button(acc, "Güncellemeleri denetle", () => A.StartCoroutine(Updater.Check(false)), true, 28);
            UIKit.Button(acc, "Web sürümünü aç", () => Application.OpenURL(App.WebUrl), false, 28);
            UIKit.Button(acc, "Çıkış yap", () => A.SignOut(), false, 28);
            if (p?["delete_requested_at"] != null && p["delete_requested_at"].Type != JTokenType.Null)
                UIKit.Button(acc, "Hesap silmeyi iptal et", () => A.Call("cancel_account_deletion", null, r => { A.Toast("Hesap silme iptal edildi"); A.Refresh(); }), false, 28);
            else UIKit.Button(acc, "Hesabımı sil", DeleteSheet, false, 26);
        }

        static void InsuranceCard(Transform c)
        {
            var ins = A.Insurance;
            var card = UIKit.CardBox(c);
            UIKit.Label(card, "Deprem sigortası", 32, UIKit.Text, FontStyle.Bold);
            bool active = B(ins, "active");
            UIKit.Label(card, active ? "Aktif · bitiş " + Time(ins["until"]).ToLocalTime().ToString("dd.MM.yyyy HH:mm") : "Sigortan yok", 28, active ? UIKit.Green : UIKit.Red);
            UIKit.Button(card, active ? "Sigortayı uzat" : "Sigorta yaptır", InsuranceSheet, !active, 28);
        }

        public static void InsuranceSheet()
        {
            var ins = App.I.Insurance;
            var c = UIKit.Sheet("Deprem sigortası", out var close);
            UIKit.Label(c, $"Türkiye'de her gün bir ilde deprem olabilir. Hasar olasılığı depremin büyüklüğüne ve binanın kalitesine bağlıdır. Sigortasız hasarlı binanın kira geliri onarılana kadar durur. Sigortalıysan onarımı sigorta karşılar, sen yalnızca {UIKit.Pct(N(ins, "deductible", 0.1))} muafiyet ödersin.", 24, UIKit.Dim);
            UIKit.KV(c, "Sigortalanacak değer", UIKit.Full(N(ins, "value")));
            bool active = B(ins, "active");
            UIKit.KV(c, "Durum", active ? "Aktif · " + Time(ins["until"]).ToLocalTime().ToString("dd.MM HH:mm") : "Sigorta yok", active ? UIKit.Green : UIKit.Red);
            var q = ins?["last_quake"];
            if (q != null && q.Type != JTokenType.Null)
                UIKit.KV(c, "Son deprem", $"{S(q, "city")} · {UIKit.Fmt(N(q, "magnitude"), "0.0")} · {Time(q["at"]).ToLocalTime():dd.MM HH:mm}");
            if (N(ins, "value") <= 0) { UIKit.Label(c, "Sigortalanacak binan yok. Önce bir proje tamamla.", 26, UIKit.Acc); return; }
            UIKit.Button(c, "7 gün · " + UIKit.Money(N(ins, "week")), () => Buy(7, close), false);
            UIKit.Button(c, "30 gün · " + UIKit.Money(N(ins, "month")) + " (%15 indirimli)", () => Buy(30, close), true);
        }

        static void Buy(int days, System.Action close)
        {
            App.I.Call("buy_insurance", new JObject { ["p_days"] = days }, r =>
            {
                close();
                App.I.Toast("Sigortan " + Time(r?["until"]).ToLocalTime().ToString("dd.MM.yyyy HH:mm") + " tarihine kadar aktif");
                App.I.Refresh();
            });
        }

        void Prestige(Transform box, JToken s)
        {
            UIKit.Clear(box);
            UIKit.Label(box, $"Kalıcı bonusların: kira +%{System.Math.Round(N(s, "income_bonus") * 100)} · inşaat hızı +%{System.Math.Round(N(s, "speed_bonus") * 100)}", 26, UIKit.Acc);
            double req = System.Math.Max(1, N(s, "required"));
            UIKit.ProgressBar(box, (float)(N(s, "net_worth") / req), UIKit.Acc);
            UIKit.Label(box, $"Net servet {UIKit.Money(N(s, "net_worth"))} / {UIKit.Money(req)}", 24, UIKit.Dim);
            UIKit.Label(box, $"Holdingini devret ve {UIKit.Money(N(s, "start_cash"))} ile yeniden başla. Projelerin, arsaların, ekibin ve yatırımların sıfırlanır; elmasların, VIP'in, başarımların, ortaklığın ve rozetlerin kalır. Sonraki prestijde kira +%{System.Math.Round(N(s, "next_income_bonus") * 100)}, hız +%{System.Math.Round(N(s, "next_speed_bonus") * 100)} olur.", 24, UIKit.Text);
            var bl = s?["blockers"] as JArray;
            if (bl != null && bl.Count > 0 && !(bl.Count == 1 && (string)bl[0] == "Net servet yetersiz"))
            {
                var parts = new List<string>();
                foreach (var x in bl) parts.Add((string)x);
                UIKit.Label(box, string.Join(" · ", parts), 24, UIKit.Red);
            }
            bool ok = B(s, "eligible");
            var b = UIKit.Button(box, ok ? "Prestij yap" : "Henüz hazır değil", () => PrestigeSheet(N(s, "start_cash")), ok, 28);
            b.interactable = ok;
        }

        static void PrestigeSheet(double startCash)
        {
            var c = UIKit.Sheet("Prestij", out var close);
            UIKit.Label(c, $"Bu işlem geri alınamaz. Tüm projelerin, arsaların, ekibin, depon ve yatırımların silinir; kasan {UIKit.Full(startCash)} olur, seviyen ve itibarın sıfırlanır.", 28, UIKit.Text);
            UIKit.Label(c, "Onaylamak için PRESTİJ yaz", 26, UIKit.Acc, FontStyle.Bold);
            var input = UIKit.Input(c, "PRESTİJ");
            UIKit.Button(c, "Holdingi devret ve yeniden başla", () =>
            {
                if (UIKit.TrUpper(input.text.Trim()) != "PRESTİJ") { App.I.Toast("Onay için PRESTİJ yaz", true); return; }
                App.I.Call("do_prestige", new JObject(), r =>
                {
                    close();
                    App.I.Toast("Prestij " + N(r, "prestige") + "! Yeni bir başlangıç.");
                    App.I.Refresh(() => App.I.Show(new HomeScreen()));
                });
            });
        }

        static void Achievements(Transform box, JArray bs)
        {
            UIKit.Clear(box);
            int got = 0;
            foreach (var b in bs) if (b["earned_at"] != null && b["earned_at"].Type != JTokenType.Null) got++;
            UIKit.Label(box, $"{got} / {bs.Count} başarım", 26, UIKit.Dim);
            foreach (var b in bs)
            {
                bool earned = b["earned_at"] != null && b["earned_at"].Type != JTokenType.Null;
                var card = UIKit.CardBox(box, earned ? UIKit.AccDark : UIKit.Card2, 16, 4);
                UIKit.Label(card, S(b, "name"), 28, earned ? UIKit.Acc : UIKit.Text, FontStyle.Bold);
                UIKit.Label(card, S(b, "description"), 22, UIKit.Dim);
                if (!earned && N(b, "target") > 0) UIKit.ProgressBar(card, (float)(N(b, "value") / N(b, "target")), UIKit.Blue, 12);
            }
        }

        static void RenameSheet()
        {
            var c = UIKit.Sheet("Kullanıcı adı", out var close);
            var input = UIKit.Input(c, "Yeni kullanıcı adı");
            input.characterLimit = 20;
            input.text = S(App.I.Profile, "username") ?? "";
            UIKit.Label(c, "3-20 karakter; harf, rakam ve alt çizgi.", 24, UIKit.Dim);
            UIKit.Button(c, "Kaydet", () => App.I.Call("set_username", new JObject { ["p_name"] = input.text.Trim() }, r =>
            {
                close(); App.I.Toast("Kullanıcı adın güncellendi"); App.I.Refresh();
            }));
        }

        static void DeleteSheet()
        {
            var c = UIKit.Sheet("Hesabımı sil", out var close);
            UIKit.Label(c, "Hesabın ve tüm oyun verilerin 7 gün sonra kalıcı olarak silinir. Bu süre içinde Profil'den vazgeçebilirsin.", 28, UIKit.Text);
            UIKit.Label(c, "Onaylamak için SİL yaz", 26, UIKit.Red, FontStyle.Bold);
            var input = UIKit.Input(c, "SİL");
            UIKit.Button(c, "Silme talebi oluştur", () =>
            {
                if (UIKit.TrUpper(input.text.Trim()) != "SİL") { App.I.Toast("Onay için SİL yaz", true); return; }
                App.I.Call("request_account_deletion", null, r =>
                {
                    close(); App.I.Toast("Hesabın " + Time(r).ToLocalTime().ToString("dd.MM.yyyy") + " tarihinde silinecek", true); App.I.Refresh();
                });
            }, false);
        }
    }
}
