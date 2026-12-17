using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HoldingSim.Game
{
    /// <summary>
    /// Oyuncunun projelerinden ve arsalarından kodla kurulan izometrik şantiye haritası.
    /// Her proje bir parselde durur; binanın yüksekliği kat sayısına ve inşaat aşamasına göre değişir.
    /// </summary>
    public class CityWorld : MonoBehaviour
    {
        public static CityWorld Instance { get; private set; }
        public readonly List<ConstructionSite> Sites = new List<ConstructionSite>();

        const float Cell = 9f;     // parsel aralığı
        const int PerRow = 4;
        Transform root;
        Light sun;

        public static CityWorld Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("CityWorld");
            Instance = go.AddComponent<CityWorld>();
            go.SetActive(false);
            return Instance;
        }

        static readonly Color Sand = C("#c9a978"), Grass = C("#5f9e5a"), Road = C("#3a4a52"), Concrete = C("#b9bec2"),
            Wall = C("#e8dcc4"), Glass = C("#7cc4ff"), Yellow = C("#f4c24d"), Rust = C("#a0522d"), Damaged = C("#c97a6e"), Ground = C("#243238");

        static Color C(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        /// <summary>Haritayı App'teki son verilerle yeniden kurar; harita merkezini ve sınırlarını döndürür</summary>
        public Bounds Rebuild(JArray projects, JArray plots, JArray forSale, System.Func<JToken, string> placeName, System.Func<JToken, string> typeName, System.Func<JObject, float> pct)
        {
            if (root != null) Destroy(root.gameObject);
            Sites.Clear();
            root = new GameObject("Root").transform;
            root.SetParent(transform, false);
            if (sun == null)
            {
                sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.05f;
                sun.color = new Color(1f, 0.97f, 0.9f);
                sun.transform.SetParent(transform, false);
                sun.transform.rotation = Quaternion.Euler(50, -30, 0);
                RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.65f);
            }

            // Önce projeler, sonra üzerinde proje olmayan arsalar
            var items = new List<(JObject proj, JObject plot)>();
            var used = new HashSet<string>();
            foreach (JObject p in projects)
            {
                var pid = (string)p["plot_id"];
                if (pid != null) used.Add(pid);
                JObject plot = null;
                if (pid != null) foreach (JObject pl in plots) if ((string)pl["id"] == pid) plot = pl;
                items.Add((p, plot));
            }
            foreach (JObject pl in plots) if (!used.Contains((string)pl["id"])) items.Add((null, pl));
            int ownedCount = items.Count;
            if (forSale != null) foreach (JObject pl in forSale) items.Add((null, pl));

            int n = Mathf.Max(1, items.Count);
            int rows = (n + PerRow - 1) / PerRow;
            float w = Mathf.Min(n, PerRow) * Cell, d = rows * Cell;

            // Zemin ve yollar
            Box(root, new Vector3(w / 2 - Cell / 2, -0.3f, d / 2 - Cell / 2), new Vector3(w + 30, 0.5f, d + 30), Ground, false);
            for (int r = 0; r <= rows; r++) Box(root, new Vector3(w / 2 - Cell / 2, -0.04f, r * Cell - Cell / 2), new Vector3(w + 6, 0.06f, 1.2f), Road, false);
            for (int c = 0; c <= Mathf.Min(n, PerRow); c++) Box(root, new Vector3(c * Cell - Cell / 2, -0.04f, d / 2 - Cell / 2), new Vector3(1.2f, 0.06f, d + 6), Road, false);

            for (int i = 0; i < items.Count; i++)
            {
                var (proj, plot) = items[i];
                var pos = new Vector3((i % PerRow) * Cell, 0, (i / PerRow) * Cell);
                var go = new GameObject("Site_" + i);
                go.transform.SetParent(root, false);
                go.transform.localPosition = pos;
                var site = go.AddComponent<ConstructionSite>();
                site.data = proj;
                site.plotId = plot != null ? (string)plot["id"] : null;
                if (proj != null)
                    site.Bind(proj, plot, typeName(proj) + (plot != null ? " · " + placeName(plot) : ""), (string)proj["status"] == "insaat" ? pct(proj) * 100f : 100f);
                else
                    site.Bind(null, plot, (i >= ownedCount ? "Satılık arsa · " : "Boş arsa · ") + placeName(plot), 0, i >= ownedCount);
                // Seçim için tüm parseli kaplayan görünmez kutu
                var hit = go.AddComponent<BoxCollider>();
                hit.center = new Vector3(0, 2.5f, 0);
                hit.size = new Vector3(Cell - 1.2f, 5f, Cell - 1.2f);
                Sites.Add(site);
            }

            var b = new Bounds(new Vector3(w / 2 - Cell / 2, 0, d / 2 - Cell / 2), new Vector3(w, 0, d));
            return b;
        }

        public static GameObject Box(Transform parent, Vector3 pos, Vector3 size, Color col, bool keepCollider = false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            if (!keepCollider) Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = size;
            g.GetComponent<Renderer>().material.color = col;
            return g;
        }

        public static void BuildPlot(Transform t, bool forSale = false)
        {
            Box(t, new Vector3(0, 0.02f, 0), new Vector3(7.2f, 0.08f, 7.2f), Sand);
            if (forSale)
            {
                // satılık tabelası
                Box(t, new Vector3(-2.6f, 0.9f, -2.6f), new Vector3(0.12f, 1.8f, 0.12f), C("#6b4a2b"));
                Box(t, new Vector3(-2.6f, 1.9f, -2.6f), new Vector3(1.8f, 0.9f, 0.1f), C("#ff9f43"));
                return;
            }
            for (int i = 0; i < 4; i++)
            {
                float a = -3.4f + i * 2.27f;
                Box(t, new Vector3(a, 0.4f, -3.5f), new Vector3(0.12f, 0.8f, 0.12f), Yellow);
                Box(t, new Vector3(a, 0.4f, 3.5f), new Vector3(0.12f, 0.8f, 0.12f), Yellow);
            }
        }

        public static void BuildProject(Transform t, JObject p, string status, float pc)
        {
            bool building = status == "insaat";
            Box(t, new Vector3(0, 0.02f, 0), new Vector3(7.2f, 0.08f, 7.2f), building ? Sand : Grass);
            int floors = p["floors"] != null && p["floors"].Type != JTokenType.Null ? (int)p["floors"] : 3;
            floors = Mathf.Clamp(floors, 1, 20);
            const float fh = 0.75f;
            float full = floors * fh;

            if (building && pc < 0.2f)
            {
                // Temel: çukur, plaka ve filiz demirleri
                Box(t, new Vector3(0, 0.08f, 0), new Vector3(5f, 0.2f, 4f), Concrete);
                for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
                    Box(t, new Vector3(-2f + i * 2f, 0.6f, -1.5f + j * 1.5f), new Vector3(0.08f, 0.9f, 0.08f), Rust);
            }
            else if (building && pc < 0.6f)
            {
                // Kaba inşaat: kolonlar ve döşemeler, yükseklik ilerlemeyle artar
                int built = Mathf.Max(1, Mathf.RoundToInt(floors * (pc - 0.2f) / 0.4f));
                for (int f = 0; f < built; f++)
                {
                    float y = 0.1f + f * fh;
                    foreach (var x in new[] { -2.3f, 0f, 2.3f }) foreach (var z in new[] { -1.8f, 1.8f })
                        Box(t, new Vector3(x, y + fh / 2, z), new Vector3(0.3f, fh, 0.3f), Concrete);
                    Box(t, new Vector3(0, y + fh, 0), new Vector3(5f, 0.14f, 4f), Concrete);
                }
                Crane(t, full + 2f);
            }
            else
            {
                var col = status == "hasarli" ? Damaged : Wall;
                Box(t, new Vector3(0, 0.1f + full / 2, 0), new Vector3(5f, full, 4f), col);
                // pencere şeritleri (ön yüzler)
                for (int f = 0; f < floors; f++)
                {
                    float y = 0.1f + f * fh + fh * 0.55f;
                    Box(t, new Vector3(0, y, -2.01f), new Vector3(4.2f, fh * 0.4f, 0.04f), building && f == floors - 1 ? Concrete : Glass);
                    Box(t, new Vector3(-2.51f, y, 0), new Vector3(0.04f, fh * 0.4f, 3.2f), building && f == floors - 1 ? Concrete : Glass);
                }
                Box(t, new Vector3(0, 0.1f + full + 0.08f, 0), new Vector3(5.2f, 0.16f, 4.2f), C("#9aa0a4"));
                if (building)
                {
                    // ince işçilik: iskele ve vinç
                    Box(t, new Vector3(0, 0.1f + full / 2, -2.4f), new Vector3(5.2f, full, 0.1f), new Color(0.25f, 0.55f, 0.33f, 1f));
                    Crane(t, full + 2.5f);
                }
                else
                {
                    // teslim: ağaçlar
                    foreach (var pos in new[] { new Vector3(-3f, 0, -3f), new Vector3(3f, 0, -3f), new Vector3(3f, 0, 3f) })
                    {
                        Box(t, pos + new Vector3(0, 0.4f, 0), new Vector3(0.15f, 0.8f, 0.15f), C("#6b4a2b"));
                        Box(t, pos + new Vector3(0, 1.1f, 0), new Vector3(0.8f, 0.8f, 0.8f), C("#4e8c4a"));
                    }
                }
            }
        }

        static void Crane(Transform t, float h)
        {
            Box(t, new Vector3(3.2f, h / 2, 2.8f), new Vector3(0.3f, h, 0.3f), Yellow);
            Box(t, new Vector3(1.4f, h, 2.8f), new Vector3(5.2f, 0.22f, 0.22f), Yellow);
            Box(t, new Vector3(4.6f, h - 0.15f, 2.8f), new Vector3(0.8f, 0.5f, 0.5f), C("#6f7a80"));
            Box(t, new Vector3(-0.6f, h - 1.2f, 2.8f), new Vector3(0.03f, 2.2f, 0.03f), C("#cfd5d8"));
            Box(t, new Vector3(-0.6f, h - 2.4f, 2.8f), new Vector3(0.5f, 0.35f, 0.5f), Rust);
        }
    }
}
