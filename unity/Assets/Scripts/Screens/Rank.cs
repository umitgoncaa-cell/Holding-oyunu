using HoldingSim.UI;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HoldingSim.Screens
{
    public class RankScreen : SubScreen
    {
        static int tab;
        static readonly string[] Periods = { "weekly", "season", "guilds", "all_time" };
        RectTransform body;

        public override void Build(RectTransform host)
        {
            base.Build(host);
            var c = SubPage("Sıralama");
            UIKit.Segment(c, new[] { "Haftalık", "Sezon", "Ortaklık", "Tüm zaman" }, tab, i => { tab = i; A.Redraw(); }, 22);
            body = UIKit.VStack(c, 14);
            UIKit.Label(body, "Yükleniyor…", 30, UIKit.Dim);
            string per = Periods[tab];
            if (per == "season") A.Call("season_status", new JObject(), s => { if (body != null) Season(s); });
            else if (per == "guilds") A.Call("list_guilds", new JObject(), g => { if (body != null) Guilds(g as JArray ?? new JArray()); });
            else A.Call("get_leaderboard", new JObject { ["p_period"] = per }, r => { if (body != null) Board(r, per); });
        }

        static string Medal(int rank) => rank == 1 ? "1." : rank == 2 ? "2." : rank == 3 ? "3." : rank + ".";

        Transform Row(int rank, string name, string value, bool me)
        {
            var r = UIKit.HStack(UIKit.CardBox(body, me ? UIKit.AccDark : UIKit.Card, 18, 0), 12);
            var a = UIKit.Label(r, Medal(rank), 32, rank <= 3 ? UIKit.Acc : UIKit.Dim, FontStyle.Bold);
            UIKit.Width(a.gameObject, 100);
            var n = UIKit.Label(r, name + (me ? " (sen)" : ""), 28, UIKit.Text, FontStyle.Bold);
            UIKit.Width(n.gameObject, 500, true);
            var v = UIKit.Label(r, value, 28, UIKit.Text, FontStyle.Bold, TextAnchor.MiddleRight);
            UIKit.Width(v.gameObject, 260);
            return r;
        }

        void Board(JToken r, string per)
        {
            UIKit.Clear(body);
            var me = r?["me"];
            if (me != null && me.Type != JTokenType.Null)
            {
                var card = UIKit.CardBox(body, UIKit.AccDark);
                UIKit.KV(card, "Senin sıran", N(me, "rank") + ".", UIKit.Acc);
                UIKit.KV(card, "Net servet", UIKit.Money(N(me, "net_worth")));
            }
            UIKit.Label(body, "Net servet = nakit + projeler + arsalar + yatırımlar + makineler − kredi borcu." + (per == "weekly" ? " Haftalık sıralama her pazar gecesi kapanır." : ""), 24, UIKit.Dim);
            var top = r?["top"] as JArray;
            if (top == null || top.Count == 0) { UIKit.Label(body, "Henüz oyuncu yok.", 28, UIKit.Dim); return; }
            foreach (var x in top) Row((int)N(x, "rank"), S(x, "company_name") ?? "Oyuncu", UIKit.Money(N(x, "net_worth")), B(x, "is_me"));
        }

        void Season(JToken s)
        {
            UIKit.Clear(body);
            var season = s?["season"];
            if (season == null || season.Type == JTokenType.Null) { UIKit.Label(body, "Şu an açık sezon yok. Yeni sezon yakında başlar.", 28, UIKit.Dim); return; }
            var card = UIKit.CardBox(body, UIKit.AccDark);
            UIKit.Label(card, S(season, "name"), 30, UIKit.Acc, FontStyle.Bold);
            UIKit.KV(card, "Puanın", UIKit.N0(N(s, "my_points")));
            UIKit.KV(card, "Bitişe", Left(season["ends_at"]));
            UIKit.Label(body, "Sezon puanı, sezon boyunca kazandığın itibardır. Sezon sonunda ilk 100 kalıcı rozet kazanır; para ödülü yoktur.", 24, UIKit.Dim);
            var top = s["top"] as JArray ?? new JArray();
            if (top.Count == 0) UIKit.Label(body, "Bu sezon henüz puan alan yok. İlk sen ol!", 28, UIKit.Dim);
            for (int i = 0; i < top.Count; i++) Row(i + 1, S(top[i], "name"), UIKit.N0(N(top[i], "points")), B(top[i], "me"));
            var badges = s["badges"] as JArray;
            if (badges != null && badges.Count > 0)
            {
                var b = UIKit.CardBox(body);
                UIKit.Label(b, "Sezon rozetlerin", 30, UIKit.Text, FontStyle.Bold);
                foreach (var x in badges) UIKit.Label(b, $"{S(x, "season")} · {N(x, "rank")}. sıra", 26, UIKit.Acc);
            }
        }

        void Guilds(JArray list)
        {
            UIKit.Clear(body);
            UIKit.Label(body, "Ortaklıklar, üyelerinin bu hafta kazandığı itibarla sıralanır. Pazartesi gecesi ilk 3 ortaklığın her üyesi elmas kazanır.", 24, UIKit.Dim);
            if (list.Count == 0) { UIKit.Label(body, "Henüz ortaklık yok.", 28, UIKit.Dim); return; }
            string mine = A.GuildMember != null ? S(A.GuildMember, "guild_id") : null;
            for (int i = 0; i < list.Count; i++)
                Row(i + 1, $"[{S(list[i], "tag")}] {S(list[i], "name")} · {N(list[i], "members")} üye", UIKit.N0(N(list[i], "week_score")), S(list[i], "id") == mine);
        }
    }
}
