using System.Collections.Generic;
using HoldingSim.Game;
using HoldingSim.UI;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace HoldingSim.Screens
{
    /// <summary>
    /// Bölge haritası paneli (Ümit'in RegionMapUI betiğinin karşılığı).
    /// Her ekrandan açılan bir alt panel: tüm iller kart olarak dizilir, "Bölgeye git" paneli kapatır.
    /// Aktif bölge başlığı RegionManager.OnRegionChanged ile, kartlar ContractorManager.OnStatsUpdated ile kendiliğinden yenilenir.
    /// </summary>
    public static class RegionMapUI
    {
        static RectTransform cardsContainer;
        static System.Action closePanel;
        static readonly List<Text> headers = new List<Text>();
        static bool subscribed;

        static void EnsureSubscribed()
        {
            if (subscribed) return;
            if (RegionManager.Instance != null) RegionManager.Instance.OnRegionChanged += UpdateHeaderText;
            if (ContractorManager.Instance != null) ContractorManager.Instance.OnStatsUpdated += RefreshAllCards;
            subscribed = RegionManager.Instance != null && ContractorManager.Instance != null;
        }

        /// <summary>Üst barda aktif bölgeyi gösteren metni kaydeder; bölge değişince kendiliğinden güncellenir</summary>
        public static Text HeaderLabel(Transform parent, int size = 26)
        {
            EnsureSubscribed();
            var t = UIKit.Label(parent, "", size, UIKit.Acc, FontStyle.Bold);
            headers.Add(t);
            UpdateHeaderText(RegionManager.Instance != null ? RegionManager.Instance.CurrentCityId : null);
            return t;
        }

        static void UpdateHeaderText(int? cityId)
        {
            var rm = RegionManager.Instance;
            string text = "Aktif bölge: " + (rm != null ? rm.CityName(cityId) : "Tüm iller");
            headers.RemoveAll(h => h == null);
            foreach (var h in headers) h.text = text;
        }

        public static void OpenMapPanel()
        {
            EnsureSubscribed();
            var c = UIKit.Sheet("Bölge haritası", out var close);
            closePanel = () => { cardsContainer = null; close(); };
            UpdateHeaderText(RegionManager.Instance?.CurrentCityId);
            HeaderLabel(c, 28);
            var allBtn = UIKit.Button(c, "Tüm illeri göster", () =>
            {
                RegionManager.Instance?.LoadRegion(null);
                CloseMapPanel();
                App.I.Show(new CityScreen());
            }, false, 26);
            allBtn.interactable = RegionManager.Instance != null && RegionManager.Instance.CurrentCityId != null;
            cardsContainer = UIKit.VStack(c, 14);
            PopulateRegions();
        }

        public static void CloseMapPanel() => closePanel?.Invoke();

        static void PopulateRegions()
        {
            if (cardsContainer == null) return;
            UIKit.Clear(cardsContainer);
            var list = App.I.Regions;
            if (list == null) { UIKit.Label(cardsContainer, "Bölge bilgisi yüklenemedi.", 26, UIKit.Dim); return; }
            var rm = RegionManager.Instance;
            // Sıra: aktif bölge, arsan olan açık iller, diğer açık iller, açılabilir kilitliler, diğer kilitliler
            var rows = new List<JToken>(list);
            int Rank(JToken r)
            {
                int id = (int)r["city_id"];
                if (rm != null && rm.CurrentCityId == id) return 0;
                if ((bool)r["unlocked"]) return (int)r["my_plots"] > 0 ? 1 : 2;
                return rm != null && rm.CanUnlock(id) ? 3 : 4;
            }
            rows.Sort((a, b) => Rank(a) != Rank(b) ? Rank(a).CompareTo(Rank(b))
                : Rank(a) >= 3 ? ((double)a["unlock_cost"]).CompareTo((double)b["unlock_cost"])
                : string.Compare((string)a["name"], (string)b["name"], System.StringComparison.Ordinal));
            foreach (var r in rows) RegionsScreen.RegionCard(cardsContainer, r, CloseMapPanel);
        }

        /// <summary>Para ya da itibar değişince açık paneldeki kartların durumunu yeniler</summary>
        static void RefreshAllCards()
        {
            if (cardsContainer == null) return;
            PopulateRegions();
        }
    }
}
