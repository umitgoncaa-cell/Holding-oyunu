using System;
using System.Collections.Generic;
using HoldingSim.Game;
using HoldingSim.UI;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace HoldingSim.Screens
{
    /// <summary>
    /// Bölgeler: 81 il, açık olanlar ve para + itibarla açılabilenler.
    /// Her kart Ümit'in RegionCardUI betiğinin karşılığıdır (TextMeshPro yerine koddan kurulan arayüz).
    /// </summary>
    public class RegionsScreen : SubScreen
    {
        static int tab; // 0 açık, 1 kilitli

        // RegionCardUI durum renkleri
        static readonly Color ActiveColor = new Color(0.15f, 0.45f, 0.25f, 1f);
        static readonly Color UnlockedColor = new Color(0.2f, 0.25f, 0.3f, 1f);
        static readonly Color LockedColor = new Color(0.15f, 0.15f, 0.15f, 0.9f);
        static readonly Color Ok = UIKit.Hex("#4ADE80"), Bad = UIKit.Hex("#F87171");

        public override void Build(RectTransform host)
        {
            base.Build(host);
            var c = SubPage("Bölgeler");
            var list = A.Regions;
            if (list == null) { UIKit.Label(c, "Bölge bilgisi yüklenemedi. Biraz sonra yeniden dene.", 28, UIKit.Dim); return; }
            int open = 0;
            foreach (var r in list) if ((bool)r["unlocked"]) open++;
            UIKit.Label(c, $"{open} / {list.Count} il açık. Başlangıçta 5 büyük il açıktır; diğerleri para ve itibarla açılır. Arsası olan bir ilin her zaman açık kalır.", 26, UIKit.Dim);
            UIKit.Segment(c, new[] { $"Açık ({open})", $"Kilitli ({list.Count - open})" }, tab, i => { tab = i; A.Redraw(); });

            var rows = new List<JToken>();
            foreach (var r in list) if ((bool)r["unlocked"] == (tab == 0)) rows.Add(r);
            if (tab == 0)
                rows.Sort((a, b) => ((int)b["my_plots"]).CompareTo((int)a["my_plots"]) != 0 ? ((int)b["my_plots"]).CompareTo((int)a["my_plots"]) : string.Compare((string)a["name"], (string)b["name"], StringComparison.Ordinal));
            else
                rows.Sort((a, b) => ((double)a["unlock_cost"]).CompareTo((double)b["unlock_cost"]));
            foreach (var r in rows) RegionCard(c, r, () => A.Redraw());
        }

        /// <summary>Tek bölge kartı: aktif, açık ya da kilitli durumuna göre renk, gereksinim ve düğme</summary>
        public static void RegionCard(Transform parent, JToken region, Action onActionCompleted)
        {
            if (region == null) return;
            var rm = RegionManager.Instance;
            var cm = ContractorManager.Instance;
            int cityId = (int)region["city_id"];
            bool isUnlocked = (bool)region["unlocked"];
            bool isCurrent = rm != null && rm.CurrentCityId == cityId;

            var card = UIKit.CardBox(parent, isCurrent ? ActiveColor : isUnlocked ? UnlockedColor : LockedColor, 24, 8);
            int plate = region["plate"] != null && region["plate"].Type != JTokenType.Null ? (int)region["plate"] : 0;
            UIKit.Label(card, $"{plate:00} · {(string)region["name"]}", 34, UIKit.Text, FontStyle.Bold);
            double vi = region["value_index"] != null && region["value_index"].Type != JTokenType.Null ? (double)region["value_index"] : 1;
            UIKit.Label(card, $"{(int)region["my_plots"]} arsan · {(int)region["for_sale"]} satılık arsa · değer ×{UIKit.Fmt(vi, "0.0")}", 26, UIKit.Dim);

            Text req;
            Button action;
            if (isCurrent)
            {
                req = UIKit.Label(card, "Şu an buradasın", 26, Color.green, FontStyle.Bold);
                action = UIKit.Button(card, "Aktif bölge", () => { }, false, 28);
                action.interactable = false;
            }
            else if (isUnlocked)
            {
                req = UIKit.Label(card, "Bölge açık", 26, Color.white);
                action = UIKit.Button(card, "Bölgeye git", () =>
                {
                    rm?.LoadRegion(cityId);
                    onActionCompleted?.Invoke();
                    A.Show(new CityScreen());
                }, false, 28);
            }
            else
            {
                double cost = (double)region["unlock_cost"];
                int rep = (int)region["unlock_rep"];
                bool hasEnoughMoney = A.Cash >= cost;
                bool hasEnoughRep = (cm != null ? cm.Reputation : 0) >= rep;
                var row = UIKit.Row(card, 18);
                UIKit.Label(row, UIKit.Full(cost), 28, hasEnoughMoney ? Ok : Bad, FontStyle.Bold);
                UIKit.Label(row, "·", 28, UIKit.Dim);
                req = UIKit.Label(row, rep + " itibar", 28, hasEnoughRep ? Ok : Bad, FontStyle.Bold);
                action = UIKit.Button(card, "Kilidi aç", () => ConfirmUnlock(region, onActionCompleted), true, 28);
                action.interactable = hasEnoughMoney && hasEnoughRep;
            }
        }

        static void ConfirmUnlock(JToken region, Action onActionCompleted)
        {
            int cityId = (int)region["city_id"];
            var c = UIKit.Sheet((string)region["name"] + " bölgesini aç", out var close);
            UIKit.KV(c, "Ücret", UIKit.Full((double)region["unlock_cost"]));
            UIKit.KV(c, "Gereken itibar", ((int)region["unlock_rep"]).ToString());
            UIKit.KV(c, "Kasan", UIKit.Full(A.Cash));
            UIKit.Label(c, "Bölge açılınca bu ildeki arsaları alabilirsin. Ücret bir kez ödenir ve hesap hareketlerine yazılır.", 24, UIKit.Dim);
            UIKit.Button(c, "Bölgeyi aç", () =>
            {
                RegionManager.Instance?.TryUnlockRegion(cityId, () => { close(); onActionCompleted?.Invoke(); });
            });
        }
    }
}
