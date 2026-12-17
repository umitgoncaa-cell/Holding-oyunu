using System;
using System.Collections.Generic;
using HoldingSim.UI;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace HoldingSim.Screens
{
    public class TeamScreen : SubScreen
    {
        static readonly Dictionary<string, string> RoleName = new Dictionary<string, string>
        {
            ["usta_ekibi"] = "Usta ekibi", ["muhendis"] = "Mühendis", ["mimar"] = "Mimar",
            ["satis"] = "Satış uzmanı", ["santiye_sefi"] = "Şantiye şefi", ["finans"] = "Finans müdürü"
        };

        public static string RoleEffect(string role, double s)
        {
            switch (role)
            {
                case "usta_ekibi": return $"İnşaatı %{s * 0.04:0.#} hızlandırır";
                case "muhendis": return $"İnşaatı %{s * 0.08:0.#} hızlandırır";
                case "santiye_sefi": return $"İnşaatı %{s * 0.06:0.#} hızlandırır";
                case "mimar": return $"Kaliteye +{s / 10:0.#} puan";
                case "satis": return $"Satış kârını %{s * 0.05:0.#} artırır";
                case "finans": return $"Kredi faizini %{s * 0.2:0.#} düşürür";
                default: return "";
            }
        }

        static string Role(string r) => r != null && RoleName.TryGetValue(r, out var n) ? n : r;

        public override void Build(RectTransform host)
        {
            base.Build(host);
            var c = SubPage("Ekip ve şirketler");
            UIKit.Button(c, "+ Şirket kur", CreateCompanySheet);
            UIKit.Label(c, "Her gün 3 yeni aday gelir. Maaşlar gelir toplanırken düşülür. Sadakati 30'un altına inen çalışan istifa edebilir; zam ve eğitim sadakati artırır.", 26, UIKit.Dim);
            if (A.Companies.Count == 0) { UIKit.Label(c, "Henüz şirketin yok. İlk şirketini kurarak başla.", 30, UIKit.Dim); return; }
            foreach (var co in A.Companies)
            {
                string cid = S(co, "id");
                var card = UIKit.CardBox(c);
                UIKit.Label(card, S(co, "name"), 38, UIKit.Text, FontStyle.Bold);
                int projects = 0, building = 0; double rentDay = 0;
                foreach (var p in A.Projects)
                {
                    if (S(p, "company_id") != cid) continue;
                    projects++;
                    if (S(p, "status") == "insaat") building++;
                    if (S(p, "status") == "kirada") rentDay += N(p, "monthly_rent") / 30;
                }
                var staff = new List<JToken>();
                double salary = 0;
                foreach (var s in A.Staff) if (S(s, "company_id") == cid) { staff.Add(s); salary += N(s, "salary_monthly"); }
                UIKit.Label(card, $"{App.Tiers[Mathf.Clamp((int)N(A.Profile, "tier", 1) - 1, 0, 5)]} · {projects} proje ({building} süren) · kira {UIKit.Money(rentDay)}/gün · maaş {UIKit.Money(salary)}/ay", 26, UIKit.Dim);

                UIKit.Label(card, "Personel", 30, UIKit.Acc, FontStyle.Bold);
                if (staff.Count == 0) UIKit.Label(card, "Bu şirkette çalışan yok.", 26, UIKit.Dim);
                foreach (var s in staff)
                {
                    var ss = s;
                    var row = UIKit.CardBox(card, UIKit.Card2, 18, 4);
                    row.gameObject.AddComponent<Button>().onClick.AddListener(() => StaffSheet(ss));
                    UIKit.Label(row, $"{S(s, "full_name")} · {Role(S(s, "role"))}", 28, UIKit.Text, FontStyle.Bold);
                    double loy = N(s, "loyalty");
                    UIKit.Label(row, $"Yetenek {N(s, "skill")} · sadakat {loy} · {UIKit.Money(N(s, "salary_monthly"))}/ay · {RoleEffect(S(s, "role"), N(s, "skill"))}", 24, loy < 30 ? UIKit.Red : UIKit.Dim);
                }
                UIKit.Button(card, "Aday havuzu", () => CandidatesSheet(co), false, 28);
                UIKit.Button(card, "İş makineleri", () => MachinesSheet(co), false, 28);
            }
        }

        public static void CreateCompanySheet()
        {
            var c = UIKit.Sheet("Şirket kur", out var close);
            var input = UIKit.Input(c, "Şirket adı (ör. Kuzey İnşaat)");
            input.characterLimit = 40;
            UIKit.KV(c, "Kuruluş ücreti", UIKit.Full(App.I.Cfg("economy.company_fee", 250000)));
            UIKit.KV(c, "Kasan", UIKit.Full(App.I.Cash));
            UIKit.Label(c, "Şirketin, kademen yükseldikçe şahıs firmasından limited ve anonim şirkete dönüşür.", 26, UIKit.Dim);
            UIKit.Button(c, "Kur", () =>
            {
                var name = input.text.Trim();
                if (name.Length < 3) { App.I.Toast("Şirket adı en az 3 harf olmalı", true); return; }
                App.I.Call("create_company", new JObject { ["p_name"] = name }, r => { close(); App.I.Toast("Şirket kuruldu! +100 XP"); App.I.Refresh(); });
            });
        }

        static void StaffSheet(JToken s)
        {
            var c = UIKit.Sheet(S(s, "full_name"), out var close);
            UIKit.KV(c, "Görev", Role(S(s, "role")));
            UIKit.KV(c, "Yetenek", N(s, "skill").ToString());
            UIKit.KV(c, "Sadakat", N(s, "loyalty").ToString());
            UIKit.KV(c, "Maaş", UIKit.Full(N(s, "salary_monthly")) + "/ay");
            UIKit.KV(c, "Etkisi", RoleEffect(S(s, "role"), N(s, "skill")));
            UIKit.Label(c, "Zam yap (zam oranı kadar sadakat artar)", 28, UIKit.Acc, FontStyle.Bold);
            var row = UIKit.HStack(c, 10);
            foreach (var p in new[] { 5, 10, 20 })
            {
                int pp = p;
                UIKit.Button(row, "%" + p, () => Act("raise_salary", new JObject { ["p_staff"] = s["id"], ["p_pct"] = pp }, close, r => "Yeni maaş: " + UIKit.Full((double)r) + "/ay"), false, 28);
            }
            double train = Math.Round(N(s, "salary_monthly") * 0.5);
            var tb = UIKit.Button(c, $"Eğitime gönder: {UIKit.Full(train)} (+5 yetenek, +3 sadakat)", () => Act("train_staff", new JObject { ["p_staff"] = s["id"] }, close, r => "Yeni yetenek: " + r), false, 28);
            tb.interactable = N(s, "skill") < 100;
            UIKit.Button(c, $"İşten çıkar (tazminat {UIKit.Full(N(s, "salary_monthly"))})", () => Act("fire_staff", new JObject { ["p_staff"] = s["id"] }, close, r => S(s, "full_name") + " işten çıkarıldı"), false, 28);
        }

        static void Act(string fn, JObject args, Action close, Func<JToken, string> msg)
        {
            App.I.Call(fn, args, r => { close(); App.I.Toast(msg(r)); App.I.Refresh(); });
        }

        static void CandidatesSheet(JToken co)
        {
            var c = UIKit.Sheet("Aday havuzu", out var close);
            UIKit.Label(c, S(co, "name") + " için bugünkü adaylar. İşe alırken bir aylık maaş peşin ödenir.", 26, UIKit.Dim);
            var wait = UIKit.Label(c, "Yükleniyor…", 28, UIKit.Dim);
            App.I.Call("refresh_candidates", null, list =>
            {
                if (wait) UnityEngine.Object.Destroy(wait.gameObject);
                var arr = list as JArray;
                if (arr == null || arr.Count == 0) { UIKit.Label(c, "Bugünkü adayların hepsini işe aldın. Yarın yenileri gelir.", 28, UIKit.Dim); return; }
                foreach (var s in arr)
                {
                    var card = UIKit.CardBox(c, UIKit.Card2, 20, 6);
                    UIKit.Label(card, $"{S(s, "full_name")} · {Role(S(s, "role"))}", 30, UIKit.Text, FontStyle.Bold);
                    UIKit.Label(card, $"Yetenek {N(s, "skill")} · sadakat {N(s, "loyalty")} · {UIKit.Money(N(s, "salary_monthly"))}/ay · {RoleEffect(S(s, "role"), N(s, "skill"))}", 24, UIKit.Dim);
                    var b = UIKit.Button(card, "İşe al", () => Act("hire_staff", new JObject { ["p_staff"] = s["id"], ["p_company"] = co["id"] }, close, r => S(s, "full_name") + " işe alındı"), true, 28);
                    b.interactable = App.I.Cash >= N(s, "salary_monthly");
                }
            });
        }

        static void MachinesSheet(JToken co)
        {
            var c = UIKit.Sheet("İş makineleri", out var close);
            UIKit.Label(c, "Her şirkete her makineden bir tane alınır. Personel ve makineler birlikte inşaat süresini en fazla yarı yarıya kısaltır. İstediğin zaman fiyatının %60'ına satabilirsin.", 26, UIKit.Dim);
            var box = UIKit.VStack(c, 16);
            UIKit.Label(box, "Yükleniyor…", 28, UIKit.Dim);
            JArray types = null, owned = null; int pending = 2;
            Action draw = () =>
            {
                if (--pending > 0 || box == null) return;
                UIKit.Clear(box);
                string cid = S(co, "id");
                foreach (var t in types)
                {
                    JToken own = null;
                    foreach (var v in owned) if (S(v, "company_id") == cid && S(v, "type") == S(t, "id")) own = v;
                    int lvl = (int)N(t, "unlock_level");
                    var card = UIKit.CardBox(box, UIKit.Card2, 18, 4);
                    UIKit.Label(card, S(t, "name_tr") + (own != null ? " · sende" : ""), 30, own != null ? UIKit.Green : UIKit.Text, FontStyle.Bold);
                    UIKit.Label(card, $"İnşaat süresini {UIKit.Pct(N(t, "build_bonus"))} kısaltır · fiyat {UIKit.Money(N(t, "price"))}", 24, UIKit.Dim);
                    var tt = t; var oo = own;
                    if (own != null)
                        UIKit.Button(card, $"Sat ({UIKit.Money(N(own, "value") * 0.6)})", () => Act("sell_machine", new JObject { ["p_vehicle"] = oo["id"] }, close, r => S(tt, "name_tr") + " satıldı"), false, 26);
                    else
                    {
                        var b = UIKit.Button(card, App.I.Level < lvl ? $"Seviye {lvl} gerekli" : "Satın al", () => Act("buy_machine", new JObject { ["p_company"] = co["id"], ["p_type"] = tt["id"] }, close, r => S(tt, "name_tr") + " şantiyede!"), true, 26);
                        b.interactable = App.I.Level >= lvl && App.I.Cash >= N(t, "price");
                    }
                }
            };
            App.I.StartCoroutine(App.I.Db.Select("machine_types?select=*&order=unlock_level", (r, e) => { types = r ?? new JArray(); draw(); }));
            App.I.StartCoroutine(App.I.Db.Select("vehicles?select=*", (r, e) => { owned = r ?? new JArray(); draw(); }));
        }
    }
}
