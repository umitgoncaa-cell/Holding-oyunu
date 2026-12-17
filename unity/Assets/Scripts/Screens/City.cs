using HoldingSim.Game;
using Newtonsoft.Json.Linq;
using HoldingSim.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HoldingSim.Screens
{
    /// <summary>İzometrik şantiye haritası: sürükle, iki parmakla yakınlaştır, şantiyeye dokunup ayrıntısını gör</summary>
    public class CityScreen : ScreenBase
    {
        public override string NavId => "home";
        IsometricCameraController ctl;
        RectTransform panel, panelBody;
        static int? saleCity;
        static JArray saleRows;
        static bool saleLoading;

        /// <summary>Seçili ildeki en ucuz satılık arsalar (en fazla 8)</summary>
        static void LoadSale(int cityId)
        {
            if (saleLoading) return;
            var ids = new System.Collections.Generic.List<string>();
            foreach (var kv in A.Districts) if ((int)kv.Value["city_id"] == cityId) ids.Add(kv.Key.ToString());
            if (ids.Count == 0) return;
            saleLoading = true;
            A.StartCoroutine(A.Db.Select("plots?select=*&owner_id=is.null&listed_for_sale=eq.true&district_id=in.(" + string.Join(",", ids) + ")&order=base_price&limit=8", (rows, err) =>
            {
                saleLoading = false;
                saleCity = cityId; saleRows = rows ?? new JArray();
                if (A.Current is CityScreen) A.Redraw();
            }));
        }

        public override void Build(RectTransform host)
        {
            base.Build(host);
            if (ctl != null) ctl.OnSiteSelected -= OnSelect;
            var rmNow = RegionManager.Instance;
            int? city = rmNow != null ? rmNow.CurrentCityId : null;
            ctl = A.ShowWorld(true, city != null && saleCity == city ? saleRows : null);
            if (city != null && saleCity != city) LoadSale(city.Value);
            ctl.OnSiteSelected += OnSelect;

            // Üst şerit
            var top = UIKit.Panel(host, new Color(0.08f, 0.13f, 0.15f, 0.92f), "Top").rectTransform;
            top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1); top.pivot = new Vector2(0.5f, 1);
            top.sizeDelta = new Vector2(0, 150); top.anchoredPosition = Vector2.zero;
            var row = UIKit.Row(top, 20);
            UIKit.Stretch(row, 30, 20, 30, 20);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            var back = UIKit.Button(row, "‹ Geri", () => A.Show(new HomeScreen()), false, 28);
            UIKit.Width(back.gameObject, 200);
            var col = UIKit.Flex(UIKit.VStack(row, 2));
            int sites = CityWorld.Instance != null ? CityWorld.Instance.Sites.Count : 0;
            var rm = RegionManager.Instance;
            UIKit.Label(col, "Şantiye haritası", 40, UIKit.Text, FontStyle.Bold);
            UIKit.Label(col, sites == 0 ? "Bu bölgede arsan ya da projen yok" : sites + " parsel · sürükle, yakınlaştır, dokun", 24, UIKit.Dim);
            var region = UIKit.Button(row, (rm != null ? rm.CityName(rm.CurrentCityId) : "Tüm iller"), RegionSheet, true, 26);
            UIKit.Width(region.gameObject, 260);

            // Alt bilgi paneli (seçince açılır)
            panel = UIKit.Panel(host, new Color(0.13f, 0.2f, 0.23f, 0.97f), "Info").rectTransform;
            panel.anchorMin = new Vector2(0, 0); panel.anchorMax = new Vector2(1, 0); panel.pivot = new Vector2(0.5f, 0);
            panel.sizeDelta = new Vector2(-40, 330); panel.anchoredPosition = new Vector2(0, 20);
            panelBody = UIKit.Rect("Body", panel);
            UIKit.Stretch(panelBody);
            var vl = panelBody.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 12; vl.padding = new RectOffset(28, 28, 24, 24);
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            panel.gameObject.SetActive(false);

            if (sites == 0)
            {
                panel.gameObject.SetActive(true);
                UIKit.Label(panelBody, "Haritan boş", 34, UIKit.Text, FontStyle.Bold);
                UIKit.Label(panelBody, "Arsalar sekmesinden arsa al; aldığın arsalar ve başlattığın projeler burada görünür.", 26, UIKit.Dim);
                UIKit.Button(panelBody, "Arsa al", () => A.Show(new LandScreen()), true, 28);
            }
        }

        void RegionSheet()
        {
            var rm = RegionManager.Instance;
            if (rm == null) return;
            var c = UIKit.Sheet("Bölge seç", out var close);
            UIKit.Label(c, "Haritada yalnızca seçtiğin ildeki arsaların ve projelerin görünür. İnşaatlar her ilde aynı anda ilerler.", 24, UIKit.Dim);
            UIKit.Button(c, "Tüm iller · " + (A.Plots.Count) + " arsa, " + A.Projects.Count + " proje", () => { close(); rm.LoadRegion(null); A.Redraw(); }, rm.CurrentCityId == null, 28);
            foreach (var (cityId, count) in rm.ActiveCities())
            {
                int id = cityId;
                bool open = rm.IsRegionUnlocked(id);
                var b = UIKit.Button(c, rm.CityName(id) + " · " + count + " parsel" + (open ? "" : " · " + rm.RequiredLevel(id) + ". seviye"),
                    () => { close(); rm.LoadRegion(id); A.Redraw(); }, rm.CurrentCityId == id, 28);
                b.interactable = open;
            }
            UIKit.Label(c, "Yeni bir ilde arsa almak için Arsalar sekmesine git. İller oyuncu seviyesi yükseldikçe açılır.", 24, UIKit.Dim);
            UIKit.Button(c, "Arsalar", () => { close(); A.Show(new LandScreen()); }, false, 26);
        }

        void OnSelect(ConstructionSite site)
        {
            if (panel == null) return;
            UIKit.Clear(panelBody);
            panel.gameObject.SetActive(site != null);
            if (site == null) return;

            UIKit.Label(panelBody, site.projectName, 34, UIKit.Text, FontStyle.Bold);
            string st = site.status == "satilik" ? "Satılık" : site.status == "insaat" ? (site.progress >= 100 ? "Teslime hazır" : "İnşaatta · %" + Mathf.FloorToInt(site.progress))
                : site.status == "kirada" ? "Kirada" : site.status == "teslim" ? "Teslim edildi" : site.status == "hasarli" ? "Depremde hasar gördü" : "Boş arsa";
            UIKit.Label(panelBody, st, 28, site.status == "hasarli" ? UIKit.Red : site.status == "insaat" ? UIKit.Acc : UIKit.Green, FontStyle.Bold);
            if (site.status == "insaat")
            {
                UIKit.ProgressBar(panelBody, site.progress / 100f, UIKit.Acc);
                if (site.data != null) UIKit.Label(panelBody, "Kalan " + Left(site.data["finish_at"]), 24, UIKit.Dim);
            }
            var buttons = UIKit.HStack(panelBody, 14);
            if (site.status == "satilik")
            {
                UIKit.Label(panelBody, "Fiyat " + UIKit.Full(site.PlotPrice) + (site.plot != null && site.plot["area_m2"] != null ? " · " + site.plot["area_m2"] + " m²" : ""), 26, UIKit.Text);
                buttons.SetAsLastSibling();
                var cm = ContractorManager.Instance;
                var buy = UIKit.Button(buttons, "Satın al", () => site.BuyPlot(() => { saleCity = null; saleRows = null; }), true, 28);
                buy.interactable = cm == null || cm.CanAfford(site.PlotPrice);
            }
            else if (site.status == "arsa")
                UIKit.Button(buttons, "Proje başlat", () => site.AssignAndStartProject(), true, 28);
            else UIKit.Button(buttons, "Projelerde aç", () => A.Show(new ProjectsScreen()), true, 28);
            UIKit.Button(buttons, "Kapat", () => ctl.SelectSite(null), false, 28);
        }

        public override void Leave()
        {
            if (ctl != null) ctl.OnSiteSelected -= OnSelect;
            panel = null;
            A.ShowWorld(false);
        }
    }
}
