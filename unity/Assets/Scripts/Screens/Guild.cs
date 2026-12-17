using System;
using HoldingSim.UI;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace HoldingSim.Screens
{
    public class GuildScreen : SubScreen
    {
        static readonly System.Collections.Generic.Dictionary<string, string> RoleTr = new System.Collections.Generic.Dictionary<string, string>
        { ["lider"] = "Lider", ["yardimci"] = "Yardımcı", ["uye"] = "Üye" };
        RectTransform body;
        float refreshTimer;
        bool hasGuild;
        InputField chatInput;

        public override void Build(RectTransform host)
        {
            base.Build(host);
            var c = SubPage("Ortaklık");
            body = UIKit.VStack(c, 20);
            UIKit.Label(body, "Yükleniyor…", 30, UIKit.Dim);
            Load();
        }

        void Load()
        {
            A.Call("guild_info", new JObject(), g =>
            {
                if (body == null) return;
                UIKit.Clear(body);
                if (g == null || g.Type == JTokenType.Null) { hasGuild = false; NoGuild(); }
                else { hasGuild = true; Mine((JObject)g); }
            });
        }

        public override void Tick(float dt)
        {
            if (!hasGuild) return;
            refreshTimer += dt;
            if (refreshTimer > 15f) { refreshTimer = 0; if (chatInput == null || (!chatInput.isFocused && chatInput.text.Length == 0)) Load(); }
        }

        void NoGuild()
        {
            var hero = UIKit.CardBox(body, UIKit.Card2);
            UIKit.Label(hero, "Bir ortaklığa katıl ya da kendininkini kur. Ortaklarınla büyük kamu ihalelerine konsorsiyum olarak girebilir, sohbet edebilir ve haftalık sıralamada elmas kazanabilirsin.", 28, UIKit.Text);
            UIKit.Button(hero, "+ Ortaklık kur · " + UIKit.Money(A.Cfg("guild.create_cost", 5000000)), CreateSheet);
            A.Call("list_guilds", new JObject(), list =>
            {
                if (body == null) return;
                var arr = list as JArray;
                if (arr == null || arr.Count == 0) { UIKit.Label(body, "Henüz ortaklık yok. İlkini sen kur!", 30, UIKit.Dim); return; }
                foreach (var g in arr)
                {
                    var card = UIKit.CardBox(body);
                    UIKit.Label(card, $"[{S(g, "tag")}] {S(g, "name")}", 34, UIKit.Text, FontStyle.Bold);
                    UIKit.Label(card, $"{N(g, "members")} / {A.Cfg("guild.max_members", 20)} üye · bu hafta {UIKit.N0(N(g, "week_score"))} itibar", 26, UIKit.Dim);
                    if (S(g, "description") != null) UIKit.Label(card, S(g, "description"), 26, UIKit.Dim, FontStyle.Italic);
                    var gid = g["id"];
                    if (B(g, "is_open")) UIKit.Button(card, "Katıl", () => A.Call("join_guild", new JObject { ["p_guild"] = gid }, r => { A.Toast("Ortaklığa katıldın"); A.Refresh(); }), true, 28);
                    else UIKit.Label(card, "Yeni üye almıyor", 26, UIKit.Red);
                }
            });
        }

        static void CreateSheet()
        {
            var c = UIKit.Sheet("Ortaklık kur", out var close);
            var name = UIKit.Input(c, "Ortaklık adı"); name.characterLimit = 30;
            var tag = UIKit.Input(c, "Kısaltma (2-5 harf)"); tag.characterLimit = 5;
            var desc = UIKit.Input(c, "Açıklama (isteğe bağlı)"); desc.characterLimit = 200;
            UIKit.Label(c, $"En az seviye 3 gerekir. Kuruluş ücreti {UIKit.Full(App.I.Cfg("guild.create_cost", 5000000))}.", 26, UIKit.Dim);
            UIKit.Button(c, "Kur", () => App.I.Call("create_guild", new JObject
            {
                ["p_name"] = name.text.Trim(),
                ["p_tag"] = UIKit.TrUpper(tag.text.Trim()),
                ["p_desc"] = desc.text.Trim()
            }, r => { close(); App.I.Toast("Ortaklığın kuruldu!"); App.I.Refresh(); }));
        }

        void Mine(JObject g)
        {
            string role = S(g, "my_role");
            bool lead = role == "lider", mgr = role != "uye";
            var hero = UIKit.CardBox(body, UIKit.Card2);
            UIKit.Label(hero, $"[{S(g, "tag")}] {S(g, "name")}", 40, UIKit.Acc, FontStyle.Bold);
            var members = g["members"] as JArray ?? new JArray();
            UIKit.Label(hero, $"{members.Count} / {N(g, "max_members")} üye · {(B(g, "is_open") ? "yeni üyelere açık" : "kapalı")} · rolün: {(role != null && RoleTr.ContainsKey(role) ? RoleTr[role] : role)}", 26, UIKit.Dim);
            if (S(g, "description") != null) UIKit.Label(hero, S(g, "description"), 26, UIKit.Text, FontStyle.Italic);
            UIKit.Label(hero, $"Bu hafta {UIKit.N0(N(g, "week_score"))} itibar · geçen hafta {(N(g, "last_rank") > 0 ? N(g, "last_rank") + ". sıra" : "—")}", 28, UIKit.Text, FontStyle.Bold);
            var row = UIKit.HStack(hero, 10);
            if (mgr) UIKit.Button(row, B(g, "is_open") ? "Alımı kapat" : "Alımı aç", () => A.Call("guild_manage", new JObject { ["p_action"] = "open", ["p_value"] = (!B(g, "is_open")).ToString().ToLower() }, r => Load()), false, 24);
            UIKit.Button(row, "Ayrıl", () => LeaveSheet(g, lead), false, 24);

            // Sohbet
            var chat = UIKit.CardBox(body);
            UIKit.Label(chat, "Sohbet", 32, UIKit.Text, FontStyle.Bold);
            var msgs = g["messages"] as JArray;
            if (msgs == null || msgs.Count == 0) UIKit.Label(chat, "İlk mesajı sen yaz.", 26, UIKit.Dim);
            else
            {
                int start = Math.Max(0, msgs.Count - 30);
                for (int i = start; i < msgs.Count; i++)
                {
                    var m = msgs[i];
                    string who = S(m, "who");
                    var time = Time(m["at"]).ToLocalTime().ToString("HH:mm");
                    if (who == null) UIKit.Label(chat, $"{S(m, "body")} · {time}", 24, UIKit.Dim, FontStyle.Italic, TextAnchor.MiddleCenter);
                    else
                    {
                        bool me = B(m, "me");
                        var bubble = UIKit.CardBox(chat, me ? UIKit.AccDark : UIKit.Card2, 16, 2);
                        if (!me) UIKit.Label(bubble, who, 22, UIKit.Acc, FontStyle.Bold);
                        UIKit.Label(bubble, S(m, "body"), 28, UIKit.Text, FontStyle.Normal, me ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
                        UIKit.Label(bubble, time, 20, UIKit.Dim, FontStyle.Normal, TextAnchor.MiddleRight);
                    }
                }
            }
            var input = UIKit.Input(chat, "Mesaj yaz…"); input.characterLimit = 300;
            chatInput = input;
            UIKit.Button(chat, "Gönder", () =>
            {
                var t = input.text.Trim();
                if (t.Length == 0) return;
                A.Call("guild_send", new JObject { ["p_body"] = t }, r => Load());
            }, true, 28);

            // Üyeler
            var mem = UIKit.CardBox(body);
            UIKit.Label(mem, "Üyeler", 32, UIKit.Text, FontStyle.Bold);
            foreach (var m in members)
            {
                string mrole = S(m, "role");
                var r2 = UIKit.CardBox(mem, UIKit.Card2, 16, 2);
                UIKit.Label(r2, S(m, "name") + (B(m, "me") ? " (sen)" : ""), 28, UIKit.Text, FontStyle.Bold);
                UIKit.Label(r2, $"{(mrole != null && RoleTr.ContainsKey(mrole) ? RoleTr[mrole] : mrole)} · seviye {N(m, "level")} · {App.Tiers[Mathf.Clamp((int)N(m, "tier", 1) - 1, 0, 5)]} · bu hafta {UIKit.N0(N(m, "week_rep"))} itibar", 24, UIKit.Dim);
                if (mgr && !B(m, "me") && (lead || mrole == "uye"))
                {
                    var mm = m;
                    UIKit.Button(r2, "Yönet", () => ManageSheet(mm, lead), false, 24);
                }
            }
        }

        void LeaveSheet(JObject g, bool lead)
        {
            var c = UIKit.Sheet("Ortaklıktan ayrıl", out var close);
            UIKit.Label(c, $"{S(g, "name")} ortaklığından ayrılmak istiyor musun?" + (lead ? " Liderliği en eski yardımcı ya da üye devralır; son üyeysen ortaklık kapanır." : ""), 28, UIKit.Text);
            UIKit.Button(c, "Ayrıl", () => A.Call("leave_guild", new JObject(), r => { close(); A.Toast("Ortaklıktan ayrıldın"); A.Refresh(); }));
        }

        void ManageSheet(JToken m, bool lead)
        {
            var c = UIKit.Sheet(S(m, "name"), out var close);
            Action<string, string> act = (a, msg) => A.Call("guild_manage", new JObject { ["p_action"] = a, ["p_player"] = m["id"] }, r => { close(); A.Toast(msg); Load(); });
            if (lead)
            {
                if (S(m, "role") == "uye") UIKit.Button(c, "Yardımcı yap", () => act("promote", "Yardımcı yapıldı"), false);
                else UIKit.Button(c, "Üyeliğe düşür", () => act("demote", "Üyeliğe düşürüldü"), false);
                UIKit.Button(c, "Liderliği devret", () => act("transfer", "Liderlik devredildi"), false);
            }
            UIKit.Button(c, "Ortaklıktan çıkar", () => act("kick", "Üye çıkarıldı"), false);
        }
    }
}
