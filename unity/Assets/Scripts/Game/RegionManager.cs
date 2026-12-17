using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HoldingSim.Game
{
    /// <summary>
    /// İl ve ilçe bölgeleri — sunucuya bağlı sürüm (Ümit'in RegionManager betiğinden uyarlandı).
    ///
    /// Bölgeler veritabanındaki 81 il ve ilçelerdir; açık olup olmadıkları oyuncu seviyesinden
    /// (cities.unlock_level) gelir. Arsalar, projeler ve inşaat ilerlemesi sunucuda tutulur, bu yüzden
    /// şehir değiştirince ya da uygulama kapanınca hiçbir şey kaybolmaz ve inşaatlar her yerde ilerler.
    /// İstemci para eklemez ve düşmez: bölge açmak için ödeme yoktur, seviye atlamak gerekir.
    /// </summary>
    public class RegionManager : MonoBehaviour
    {
        public static RegionManager Instance { get; private set; }

        /// <summary>null = tüm iller</summary>
        public int? CurrentCityId { get; private set; }
        public event Action<int?> OnRegionChanged;

        const string PrefKey = "region_city";

        void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(this); return; }
            int saved = PlayerPrefs.GetInt(PrefKey, 0);
            CurrentCityId = saved > 0 ? saved : (int?)null;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        static App A => App.I;

        /// <summary>Sunucudan gelen bölge bilgisi (get_regions): unlocked, unlock_cost, unlock_rep, my_plots, for_sale, value_index</summary>
        public JToken Region(int cityId)
        {
            if (A.Regions == null) return null;
            foreach (var r in A.Regions) if ((int)r["city_id"] == cityId) return r;
            return null;
        }

        /// <summary>Bilgi henüz gelmediyse açık sayılır; asıl denetimi sunucu yapar</summary>
        public bool IsRegionUnlocked(int cityId)
        {
            var r = Region(cityId);
            return r == null || (bool)r["unlocked"];
        }

        public double UnlockCost(int cityId) { var r = Region(cityId); return r == null ? 0 : (double)r["unlock_cost"]; }
        public int UnlockRep(int cityId) { var r = Region(cityId); return r == null ? 0 : (int)r["unlock_rep"]; }

        public bool CanUnlock(int cityId)
        {
            var cm = ContractorManager.Instance;
            double rep = cm != null ? cm.Reputation : 0;
            return !IsRegionUnlocked(cityId) && A.Cash >= UnlockCost(cityId) && rep >= UnlockRep(cityId);
        }

        /// <summary>Bölgeyi sunucuda açar (ücret sunucuda kesilir), sonra veriyi yeniler</summary>
        public void TryUnlockRegion(int cityId, Action onDone = null)
        {
            if (IsRegionUnlocked(cityId)) { onDone?.Invoke(); return; }
            var cm = ContractorManager.Instance;
            if (cm != null && cm.Reputation < UnlockRep(cityId)) { A.Toast($"En az {UnlockRep(cityId)} itibar gerekli", true); return; }
            var args = new JObject { ["p_city"] = cityId };
            Action<JToken> ok = r => { A.Toast(CityName(cityId) + " bölgesi açıldı!"); onDone?.Invoke(); };
            if (cm != null) cm.Spend("unlock_region", args, UnlockCost(cityId), ok);
            else A.Call("unlock_region", args, r => { ok(r); A.Refresh(); });
        }

        public string CityName(int? cityId) =>
            cityId == null ? "Tüm iller" : A.Cities.TryGetValue(cityId.Value, out var c) ? (string)c["name"] : "?";

        public int? CityOfPlot(JToken plot)
        {
            if (plot == null) return null;
            var d = plot["district_id"];
            if (d == null || d.Type == JTokenType.Null) return null;
            return A.Districts.TryGetValue((int)d, out var dist) ? (int?)(int)dist["city_id"] : null;
        }

        JToken PlotOf(string plotId)
        {
            if (plotId == null) return null;
            foreach (var p in A.Plots) if ((string)p["id"] == plotId) return p;
            return null;
        }

        public int? CityOfProject(JToken project)
        {
            var c = CityOfPlot(PlotOf((string)project["plot_id"]));
            if (c != null) return c;
            var tc = project["city_id"];
            return tc != null && tc.Type != JTokenType.Null ? (int?)(int)tc : null;
        }

        /// <summary>Oyuncunun arsası ya da projesi olan iller, en kalabalıktan aza</summary>
        public List<(int cityId, int count)> ActiveCities()
        {
            var counts = new Dictionary<int, int>();
            foreach (var p in A.Plots) { var c = CityOfPlot(p); if (c != null) counts[c.Value] = (counts.TryGetValue(c.Value, out var n) ? n : 0) + 1; }
            foreach (var pr in A.Projects)
                if (PlotOf((string)pr["plot_id"]) == null) { var c = CityOfProject(pr); if (c != null) counts[c.Value] = (counts.TryGetValue(c.Value, out var n) ? n : 0) + 1; }
            var list = new List<(int, int)>();
            foreach (var kv in counts) list.Add((kv.Key, kv.Value));
            list.Sort((a, b) => b.Item2.CompareTo(a.Item2));
            return list;
        }

        public JArray ProjectsInRegion()
        {
            if (CurrentCityId == null) return A.Projects;
            var r = new JArray();
            foreach (var p in A.Projects) if (CityOfProject(p) == CurrentCityId) r.Add(p);
            return r;
        }

        public JArray PlotsInRegion()
        {
            if (CurrentCityId == null) return A.Plots;
            var r = new JArray();
            foreach (var p in A.Plots) if (CityOfPlot(p) == CurrentCityId) r.Add(p);
            return r;
        }

        /// <summary>Bölgenin arsa fiyat çarpanı (ilçe ortalamasına göre), yalnızca gösterim için</summary>
        public double DemandIndex(int cityId)
        {
            return A.Cities.TryGetValue(cityId, out var c) && c["demand_index"] != null && c["demand_index"].Type != JTokenType.Null
                ? (double)c["demand_index"] : 1;
        }

        public void LoadRegion(int? cityId)
        {
            if (cityId != null && !IsRegionUnlocked(cityId.Value))
            {
                A.Toast($"{CityName(cityId)} bölgesi kilitli", true);
                return;
            }
            CurrentCityId = cityId;
            PlayerPrefs.SetInt(PrefKey, cityId ?? 0);
            PlayerPrefs.Save();
            OnRegionChanged?.Invoke(cityId);
        }
    }
}
