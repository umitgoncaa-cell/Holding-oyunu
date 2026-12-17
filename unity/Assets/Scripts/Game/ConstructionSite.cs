using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HoldingSim.Game
{
    /// <summary>
    /// Haritadaki bir parsel: kendi arsan, üzerindeki proje ya da satılık bir arsa.
    /// (Ümit'in ConstructionSite betiğinden uyarlandı.) Arsa alma ve proje başlatma sunucuda yapılır;
    /// burada yalnızca istek gönderilir, sonuç gelince harita yeniden kurulur. Para ve stok istemcide değişmez.
    /// </summary>
    public class ConstructionSite : MonoBehaviour
    {
        public string projectName;
        public string projectId;   // boş arsada null
        public string plotId;
        /// <summary>insaat, teslim, kirada, hasarli; kendi boş arsanda "arsa", satılıkta "satilik"</summary>
        public string status;
        /// <summary>0–100</summary>
        public float progress;
        public JObject data;       // proje
        public JObject plot;       // arsa

        public bool IsOwned => status != "satilik";
        public bool IsConstructing => status == "insaat";

        GameObject currentBuildingInstance;
        Transform highlight;

        /// <summary>Sunucudan gelen proje ve arsa verisini bağlar ve modeli kurar</summary>
        public void Bind(JObject project, JObject plotData, string displayName, float progress01To100, bool forSale = false)
        {
            data = project;
            plot = plotData;
            projectName = displayName;
            plotId = plotData != null ? (string)plotData["id"] : null;
            projectId = project != null ? (string)project["id"] : null;
            status = project != null ? (string)project["status"] : forSale ? "satilik" : "arsa";
            progress = progress01To100;
            SpawnBuildingModel();
        }

        /// <summary>Satılık arsanın fiyatı (gösterim; kesin fiyatı sunucu belirler)</summary>
        public double PlotPrice => plot != null ? App.I.PlotValue(plot) : 0;

        /// <summary>Satılık arsayı sunucudan satın alır</summary>
        public void BuyPlot(System.Action onDone = null)
        {
            if (IsOwned || plot == null) return;
            var cm = ContractorManager.Instance;
            var args = new JObject { ["p_plot"] = plotId };
            if (cm != null) cm.Spend("buy_plot", args, PlotPrice, r => { App.I.Toast("Arsa senin! Şimdi proje başlatabilirsin."); onDone?.Invoke(); });
            else App.I.Call("buy_plot", args, r => { App.I.Refresh(); onDone?.Invoke(); });
        }

        /// <summary>Boş arsada proje sihirbazını açar; başlatma (maliyet, seviye, itibar denetimi) sunucuda yapılır</summary>
        public bool AssignAndStartProject()
        {
            if (!IsOwned || data != null) return false;
            HoldingSim.Screens.ProjectWizard.Open(plotId);
            return true;
        }

        /// <summary>Modeli kodla kurar (prefab gerekmez): aşamaya göre temel, kaba inşaat, ince işçilik ya da teslim</summary>
        void SpawnBuildingModel()
        {
            if (currentBuildingInstance != null) Destroy(currentBuildingInstance);
            currentBuildingInstance = new GameObject("Model");
            currentBuildingInstance.transform.SetParent(transform, false);
            if (data != null) CityWorld.BuildProject(currentBuildingInstance.transform, data, status, progress / 100f);
            else CityWorld.BuildPlot(currentBuildingInstance.transform, status == "satilik");
        }

        public void SetSelected(bool on)
        {
            if (highlight == null)
            {
                var h = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(h.GetComponent<Collider>());
                h.name = "Secim";
                h.transform.SetParent(transform, false);
                h.transform.localPosition = new Vector3(0, 0.06f, 0);
                h.transform.localScale = new Vector3(7.6f, 0.04f, 7.6f);
                h.GetComponent<Renderer>().material.color = new Color(0.96f, 0.76f, 0.3f);
                highlight = h.transform;
            }
            highlight.gameObject.SetActive(on);
        }
    }
}
