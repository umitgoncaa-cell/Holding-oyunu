using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HoldingSim.Game
{
    /// <summary>
    /// Oyuncunun projelerinden ve arsalarından kodla kurulan izometrik şantiye haritası.
    /// Gerçek zamanlı gölge, kodla üretilen dokular (çim, asfalt, kaldırım, cephe pencereleri),
    /// dönen vinçler, sallanan yükler ve yollarda giden araçlar içerir. Prefab ya da hazır model gerekmez.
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

        static readonly Color Sand = C("#d8bd8c"), Concrete = C("#c3c7ca"), Wall = C("#efe6d6"), Glass = C("#8fcdf5"),
            Yellow = C("#f4c24d"), Rust = C("#9c4f2a"), Damaged = C("#d48d80"), Steel = C("#8e9aa1"), Wood = C("#7a5434");

        static Color C(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        /* ---------------- Malzeme ve dokular ---------------- */
        static Shader std;
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static Texture2D texGrass, texAsphalt, texSidewalk, texSand, texConcrete, texFacade, texRoof;

        static Shader Std
        {
            get
            {
                if (std == null)
                {
                    var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    std = tmp.GetComponent<Renderer>().sharedMaterial.shader;
                    Destroy(tmp);
                }
                return std;
            }
        }

        public static Material Mat(Color c, float smooth = 0.12f, Texture2D tex = null, float tx = 1, float ty = 1, float metal = 0)
        {
            string key = ColorUtility.ToHtmlStringRGB(c) + "|" + smooth + "|" + (tex != null ? tex.name : "") + "|" + tx + "|" + ty + "|" + metal;
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Std) { color = c };
            m.SetFloat("_Glossiness", smooth);
            m.SetFloat("_Metallic", metal);
            if (tex != null) { m.mainTexture = tex; m.mainTextureScale = new Vector2(tx, ty); }
            mats[key] = m;
            return m;
        }

        static Texture2D NewTex(string name, int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        }

        static float Hash(int x, int y) { unchecked { int n = x * 374761393 + y * 668265263; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xffff) / 65535f; } }

        static float Noise(float x, float y)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(xi, yi), b = Hash(xi + 1, yi), c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        /// <summary>Dokuyu bir kez üretir: döşenebilir değer gürültüsü üzerine iki renk</summary>
        static Texture2D NoiseTex(string name, Color a, Color b, float scale, float speckle = 0)
        {
            const int S = 128;
            var t = NewTex(name, S, S);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float n = 0, amp = 0.6f, f = scale;
                    for (int o = 0; o < 3; o++)
                    {
                        // döşenebilir: kenarları sarmalayan örnekleme
                        int p = Mathf.RoundToInt(S * f / 16f);
                        n += amp * Noise((x * f / 16f) % p, (y * f / 16f) % p);
                        amp *= 0.5f; f *= 2;
                    }
                    var col = Color.Lerp(a, b, Mathf.Clamp01(n));
                    if (speckle > 0 && Hash(x * 7, y * 13) > 1 - speckle) col *= 0.82f;
                    col.a = 1; px[y * S + x] = col;
                }
            t.SetPixels(px); t.Apply(true, true);
            return t;
        }

        static void EnsureTextures()
        {
            if (texGrass != null) return;
            texGrass = NoiseTex("grass", C("#4f8a46"), C("#78ad5c"), 2.5f, 0.05f);
            texSand = NoiseTex("sand", C("#c9a674"), C("#e2c897"), 3f, 0.08f);
            texConcrete = NoiseTex("concrete", C("#aeb3b6"), C("#d2d5d7"), 4f, 0.04f);

            // Asfalt: koyu gürültü + ortada kesikli beyaz şerit (V yönünde)
            const int S = 128;
            texAsphalt = NewTex("asphalt", S, S);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float n = Noise(x / 9f % 14.2f, y / 9f % 14.2f) * 0.5f + Hash(x, y) * 0.18f;
                    var col = Color.Lerp(C("#2c3236"), C("#3c444a"), n);
                    if (Mathf.Abs(x - S / 2) <= 2 && (y % 64) < 34) col = C("#e9e3cf");
                    if (x < 4 || x >= S - 4) col = C("#9aa1a5");      // bordür
                    col.a = 1; px[y * S + x] = col;
                }
            texAsphalt.SetPixels(px); texAsphalt.Apply(true, true);

            // Kaldırım: karo derzleri
            texSidewalk = NewTex("sidewalk", 64, 64);
            px = new Color[64 * 64];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    bool joint = x % 32 < 2 || y % 32 < 2;
                    var col = joint ? C("#8f969a") : Color.Lerp(C("#b8bec1"), C("#cfd3d5"), Hash(x / 32, y / 32));
                    col.a = 1; px[y * 64 + x] = col;
                }
            texSidewalk.SetPixels(px); texSidewalk.Apply(true, true);

            // Cephe: bir kat × bir pencere aralığı; açık sıva, mavi cam, koyu çerçeve, pervaz
            texFacade = NewTex("facade", 64, 64);
            px = new Color[64 * 64];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    Color col = Color.Lerp(new Color(0.93f, 0.93f, 0.93f), Color.white, Hash(x / 4, y / 4) * 0.5f);
                    bool win = x >= 14 && x < 50 && y >= 18 && y < 54;
                    bool frame = x >= 12 && x < 52 && y >= 16 && y < 56;
                    if (frame) col = new Color(0.32f, 0.34f, 0.36f);
                    if (win)
                    {
                        float g = (y - 18) / 36f;
                        col = Color.Lerp(new Color(0.42f, 0.62f, 0.78f), new Color(0.75f, 0.88f, 0.97f), g);
                        if (x == 32 || x == 33) col = new Color(0.32f, 0.34f, 0.36f);    // orta kayıt
                    }
                    if (y >= 12 && y < 16 && x >= 10 && x < 54) col = new Color(0.8f, 0.8f, 0.8f); // pervaz
                    col.a = 1; px[y * 64 + x] = col;
                }
            texFacade.SetPixels(px); texFacade.Apply(true, true);

            texRoof = NoiseTex("roof", C("#7d868b"), C("#9aa2a6"), 5f, 0.1f);
        }

        /* ---------------- Sahne ---------------- */
        void SetupLighting()
        {
            if (sun != null) return;
            sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.3f;
            sun.transform.SetParent(transform, false);
            sun.transform.rotation = Quaternion.Euler(52, -35, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.7f, 0.8f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.55f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.3f, 0.27f);
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.Medium;
            QualitySettings.shadowDistance = 220;
            QualitySettings.shadowCascades = 1;
            QualitySettings.antiAliasing = 2;
        }

        /// <summary>Haritayı App'teki son verilerle yeniden kurar; harita merkezini ve sınırlarını döndürür</summary>
        public Bounds Rebuild(JArray projects, JArray plots, JArray forSale, System.Func<JToken, string> placeName, System.Func<JToken, string> typeName, System.Func<JObject, float> pct)
        {
            EnsureTextures();
            SetupLighting();
            if (root != null) Destroy(root.gameObject);
            Sites.Clear();
            root = new GameObject("Root").transform;
            root.SetParent(transform, false);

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
            int cols = Mathf.Min(n, PerRow), rows = (n + PerRow - 1) / PerRow;
            float w = cols * Cell, d = rows * Cell;
            var center = new Vector3(w / 2 - Cell / 2, 0, d / 2 - Cell / 2);

            // Zemin: çim, kenarda ağaçlık şerit
            float gw = w + 40, gd = d + 40;
            Box(root, center + new Vector3(0, -0.3f, 0), new Vector3(gw, 0.5f, gd), Mat(Color.white, 0.05f, texGrass, gw / 6f, gd / 6f));
            var rng = new System.Random(n * 31 + rows);
            for (int k = 0; k < 26; k++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2;
                float rx = (w / 2 + 6 + (float)rng.NextDouble() * 10) * Mathf.Cos(ang), rz = (d / 2 + 6 + (float)rng.NextDouble() * 10) * Mathf.Sin(ang);
                Tree(root, center + new Vector3(rx, 0, rz), 0.8f + (float)rng.NextDouble() * 0.7f, rng);
            }

            // Yollar: asfalt (şeritli) ve kaldırımlar
            for (int r = 0; r <= rows; r++)
            {
                float z = r * Cell - Cell / 2;
                Box(root, new Vector3(center.x, -0.02f, z), new Vector3(1.6f, 0.06f, w + 8), Mat(Color.white, 0.25f, texAsphalt, 1, (w + 8) / 4f)).transform.localRotation = Quaternion.Euler(0, 90, 0);
                var car = new GameObject("Car_" + r).AddComponent<CarMover>();
                car.transform.SetParent(root, false);
                car.Setup(new Vector3(center.x - (w + 6) / 2, 0, z - 0.4f), new Vector3(center.x + (w + 6) / 2, 0, z - 0.4f), 2.2f + r * 0.3f, (float)rng.NextDouble(), CarColor(rng));
            }
            for (int c = 0; c <= cols; c++)
            {
                float x = c * Cell - Cell / 2;
                Box(root, new Vector3(x, -0.015f, center.z), new Vector3(1.6f, 0.06f, d + 8), Mat(Color.white, 0.25f, texAsphalt, 1, (d + 8) / 4f));
                if (c % 2 == 0)
                {
                    var car = new GameObject("CarV_" + c).AddComponent<CarMover>();
                    car.transform.SetParent(root, false);
                    car.Setup(new Vector3(x + 0.4f, 0, center.z + (d + 6) / 2), new Vector3(x + 0.4f, 0, center.z - (d + 6) / 2), 2f + c * 0.25f, (float)rng.NextDouble(), CarColor(rng));
                }
            }

            for (int i = 0; i < items.Count; i++)
            {
                var (proj, plot) = items[i];
                var pos = new Vector3((i % PerRow) * Cell, 0, (i / PerRow) * Cell);
                var go = new GameObject("Site_" + i);
                go.transform.SetParent(root, false);
                go.transform.localPosition = pos;
                // kaldırım çerçevesi
                Box(go.transform, new Vector3(0, 0.03f, 0), new Vector3(7.6f, 0.1f, 7.6f), Mat(Color.white, 0.1f, texSidewalk, 7.6f / 1.6f, 7.6f / 1.6f));
                var site = go.AddComponent<ConstructionSite>();
                site.data = proj;
                site.plotId = plot != null ? (string)plot["id"] : null;
                if (proj != null)
                    site.Bind(proj, plot, typeName(proj) + (plot != null ? " · " + placeName(plot) : ""), (string)proj["status"] == "insaat" ? pct(proj) * 100f : 100f);
                else
                    site.Bind(null, plot, (i >= ownedCount ? "Satılık arsa · " : "Boş arsa · ") + placeName(plot), 0, i >= ownedCount);
                var hit = go.AddComponent<BoxCollider>();
                hit.center = new Vector3(0, 2.5f, 0);
                hit.size = new Vector3(Cell - 1.2f, 5f, Cell - 1.2f);
                Sites.Add(site);
            }

            return new Bounds(center, new Vector3(w, 0, d));
        }

        static Color CarColor(System.Random rng)
        {
            var list = new[] { "#e05a47", "#f0f0f0", "#2f6fb2", "#3b3f44", "#f4c24d", "#6aa84f" };
            return C(list[rng.Next(list.Length)]);
        }

        /* ---------------- Yapı taşları ---------------- */
        public static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 size, Material m)
        {
            var g = GameObject.CreatePrimitive(type);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        public static GameObject Box(Transform parent, Vector3 pos, Vector3 size, Material m) => Prim(PrimitiveType.Cube, parent, pos, size, m);
        public static GameObject Box(Transform parent, Vector3 pos, Vector3 size, Color col, bool keepCollider = false) => Prim(PrimitiveType.Cube, parent, pos, size, Mat(col));

        static void Tree(Transform t, Vector3 pos, float s, System.Random rng)
        {
            Prim(PrimitiveType.Cylinder, t, pos + new Vector3(0, 0.55f * s, 0), new Vector3(0.16f * s, 0.55f * s, 0.16f * s), Mat(Wood, 0.05f));
            var leaf = Mat(Color.Lerp(C("#3f7a3a"), C("#6aa84f"), (float)rng.NextDouble()), 0.08f);
            Prim(PrimitiveType.Sphere, t, pos + new Vector3(0, 1.35f * s, 0), new Vector3(1.1f, 1f, 1.1f) * s, leaf);
            Prim(PrimitiveType.Sphere, t, pos + new Vector3(0.25f * s, 1.8f * s, 0.1f * s), new Vector3(0.75f, 0.7f, 0.75f) * s, leaf);
        }

        public static void BuildPlot(Transform t, bool forSale = false)
        {
            EnsureTextures();
            Box(t, new Vector3(0, 0.06f, 0), new Vector3(7f, 0.1f, 7f), Mat(Color.white, 0.05f, texSand, 2, 2));
            if (forSale)
            {
                // satılık tabelası
                Prim(PrimitiveType.Cylinder, t, new Vector3(-2.6f, 0.9f, -2.6f), new Vector3(0.1f, 0.9f, 0.1f), Mat(Wood));
                Box(t, new Vector3(-2.6f, 1.9f, -2.6f), new Vector3(1.8f, 0.9f, 0.1f), Mat(C("#ff9f43"), 0.3f));
                Box(t, new Vector3(-2.6f, 1.9f, -2.66f), new Vector3(1.4f, 0.18f, 0.02f), Mat(Color.white, 0.3f));
                return;
            }
            // şantiye çiti: direkler ve sarı-siyah bant
            for (int i = 0; i < 5; i++)
            {
                float a = -3.4f + i * 1.7f;
                foreach (var z in new[] { -3.4f, 3.4f })
                    Prim(PrimitiveType.Cylinder, t, new Vector3(a, 0.45f, z), new Vector3(0.08f, 0.45f, 0.08f), Mat(Steel, 0.4f, null, 1, 1, 0.5f));
            }
            Box(t, new Vector3(0, 0.75f, -3.4f), new Vector3(6.9f, 0.12f, 0.03f), Mat(Yellow, 0.3f));
            Box(t, new Vector3(0, 0.75f, 3.4f), new Vector3(6.9f, 0.12f, 0.03f), Mat(Yellow, 0.3f));
        }

        public static void BuildProject(Transform t, JObject p, string status, float pc)
        {
            EnsureTextures();
            bool building = status == "insaat";
            Box(t, new Vector3(0, 0.06f, 0), new Vector3(7f, 0.1f, 7f), building ? Mat(Color.white, 0.05f, texSand, 2, 2) : Mat(Color.white, 0.05f, texGrass, 2, 2));
            int floors = p["floors"] != null && p["floors"].Type != JTokenType.Null ? (int)p["floors"] : 3;
            floors = Mathf.Clamp(floors, 1, 20);
            const float fh = 0.75f, bw = 5f, bd = 4f;
            float full = floors * fh;
            var conc = Mat(Color.white, 0.08f, texConcrete, 2, 2);

            if (building && pc < 0.2f)
            {
                // Temel: kazı çukuru, grobeton plaka, filiz demirleri, ekskavatör
                Box(t, new Vector3(0, 0.05f, 0), new Vector3(5.8f, 0.06f, 4.8f), Mat(C("#7a5c3e"), 0.02f));
                Box(t, new Vector3(0, 0.14f, 0), new Vector3(bw, 0.2f, bd), conc);
                var rust = Mat(Rust, 0.2f, null, 1, 1, 0.4f);
                for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++)
                    Box(t, new Vector3(-2.1f + i * 1.4f, 0.75f, -1.5f + j * 1.5f), new Vector3(0.07f, 1.1f, 0.07f), rust);
                Excavator(t, new Vector3(2.8f, 0, 2.6f));
            }
            else if (building && pc < 0.6f)
            {
                // Kaba inşaat: kolonlar, döşemeler, iskele; yükseklik ilerlemeyle artar
                int built = Mathf.Max(1, Mathf.RoundToInt(floors * (pc - 0.2f) / 0.4f));
                for (int f = 0; f < built; f++)
                {
                    float y = 0.16f + f * fh;
                    foreach (var x in new[] { -2.3f, 0f, 2.3f }) foreach (var z in new[] { -1.8f, 1.8f })
                        Box(t, new Vector3(x, y + fh / 2, z), new Vector3(0.3f, fh, 0.3f), conc);
                    Box(t, new Vector3(0, y + fh, 0), new Vector3(bw + 0.1f, 0.14f, bd + 0.1f), conc);
                }
                Scaffold(t, built * fh + 0.2f);
                Crane(t, full + 2.2f);
            }
            else
            {
                // İnce işçilik ya da teslim: pencereli cephe
                var wallCol = status == "hasarli" ? Damaged : Wall;
                var facade = Mat(wallCol, 0.1f, texFacade, 5, floors);
                Box(t, new Vector3(0, 0.16f + full / 2, 0), new Vector3(bw, full, bd), facade);
                // zemin kat girişi ve çatı
                Box(t, new Vector3(0, 0.16f + 0.35f, -bd / 2 - 0.02f), new Vector3(1.2f, 0.7f, 0.05f), Mat(C("#3b2a1c"), 0.3f));
                Box(t, new Vector3(0, 0.16f + 0.78f, -bd / 2 - 0.35f), new Vector3(1.8f, 0.06f, 0.7f), Mat(Steel, 0.5f, null, 1, 1, 0.3f));
                Box(t, new Vector3(0, 0.16f + full + 0.08f, 0), new Vector3(bw + 0.2f, 0.16f, bd + 0.2f), Mat(Color.white, 0.15f, texRoof, 2, 2));
                if (!building)
                {
                    // balkonlar, çatı odası, çatı üstü, peyzaj
                    for (int f = 1; f < floors; f++)
                        foreach (var x in new[] { -1.5f, 1.5f })
                        {
                            Box(t, new Vector3(x, 0.16f + f * fh, -bd / 2 - 0.3f), new Vector3(1.4f, 0.07f, 0.6f), Mat(C("#e4ded2"), 0.2f));
                            Box(t, new Vector3(x, 0.16f + f * fh + 0.22f, -bd / 2 - 0.58f), new Vector3(1.4f, 0.32f, 0.03f), Mat(Glass, 0.8f));
                        }
                    Box(t, new Vector3(1.2f, 0.16f + full + 0.5f, 0.6f), new Vector3(1.4f, 0.7f, 1.2f), Mat(C("#d9d1c2"), 0.1f));
                    var rng = new System.Random(floors * 13 + (int)(pc * 100));
                    foreach (var pos in new[] { new Vector3(-3f, 0, -3f), new Vector3(3f, 0, -3f), new Vector3(3f, 0, 3f), new Vector3(-3f, 0, 3f) })
                        Tree(t, pos, 0.7f, rng);
                    Box(t, new Vector3(0, 0.12f, -3.1f), new Vector3(1.2f, 0.04f, 1.6f), Mat(Color.white, 0.1f, texSidewalk, 1, 1));
                }
                else
                {
                    // ince işçilik: yeşil filesiyle iskele ve vinç
                    Scaffold(t, full + 0.2f);
                    Box(t, new Vector3(1.3f, 0.16f + full / 2, -bd / 2 - 0.55f), new Vector3(2.6f, full, 0.03f), Mat(new Color(0.24f, 0.55f, 0.32f), 0.1f));
                    Crane(t, full + 2.6f);
                }
            }
        }

        static void Scaffold(Transform t, float h)
        {
            var pipe = Mat(Steel, 0.5f, null, 1, 1, 0.6f);
            var plank = Mat(Wood, 0.1f);
            const float z = -2.5f;
            for (int i = 0; i < 4; i++)
                Prim(PrimitiveType.Cylinder, t, new Vector3(-2.4f + i * 1.6f, h / 2, z), new Vector3(0.05f, h / 2, 0.05f), pipe);
            for (float y = 0.75f; y < h; y += 0.75f)
            {
                Box(t, new Vector3(0, y, z), new Vector3(5f, 0.04f, 0.04f), pipe);
                Box(t, new Vector3(0, y - 0.02f, z + 0.18f), new Vector3(5f, 0.04f, 0.32f), plank);
            }
        }

        static void Excavator(Transform t, Vector3 at)
        {
            var body = Mat(Yellow, 0.35f);
            Box(t, at + new Vector3(0, 0.18f, 0), new Vector3(1.3f, 0.28f, 0.9f), Mat(C("#2e3236"), 0.2f));
            Box(t, at + new Vector3(0, 0.55f, 0), new Vector3(1.1f, 0.45f, 0.8f), body);
            Box(t, at + new Vector3(-0.2f, 0.95f, 0), new Vector3(0.5f, 0.4f, 0.6f), Mat(Glass, 0.8f));
            var arm = Box(t, at + new Vector3(0.75f, 0.95f, 0), new Vector3(1.2f, 0.16f, 0.16f), body);
            arm.transform.localRotation = Quaternion.Euler(0, 0, 32);
            var arm2 = Box(t, at + new Vector3(1.35f, 0.75f, 0), new Vector3(0.9f, 0.14f, 0.14f), body);
            arm2.transform.localRotation = Quaternion.Euler(0, 0, -55);
        }

        static void Crane(Transform t, float h)
        {
            var yellow = Mat(Yellow, 0.35f);
            var mast = new Vector3(3.2f, 0, 2.8f);
            Box(t, mast + new Vector3(0, 0.15f, 0), new Vector3(0.9f, 0.3f, 0.9f), Mat(C("#8d9499"), 0.1f));
            // kafes kule
            for (float y = 0.3f; y < h; y += 0.6f)
            {
                Box(t, mast + new Vector3(0, y + 0.3f, 0), new Vector3(0.36f, 0.6f, 0.36f), Mat(yellow.color * 0.85f, 0.3f));
                Box(t, mast + new Vector3(0, y + 0.3f, 0), new Vector3(0.42f, 0.06f, 0.42f), yellow);
            }
            // dönen üst kısım
            var head = new GameObject("CraneHead").transform;
            head.SetParent(t, false);
            head.localPosition = mast + new Vector3(0, h, 0);
            Box(head, new Vector3(0, 0.25f, 0), new Vector3(0.5f, 0.5f, 0.5f), Mat(Glass, 0.8f));
            Box(head, new Vector3(-2f, 0.6f, 0), new Vector3(5.6f, 0.2f, 0.25f), yellow);
            Box(head, new Vector3(1.7f, 0.6f, 0), new Vector3(1.8f, 0.2f, 0.25f), yellow);
            Box(head, new Vector3(2.3f, 0.35f, 0), new Vector3(0.7f, 0.5f, 0.5f), Mat(C("#6f7a80"), 0.2f));
            Box(head, new Vector3(0, 1.05f, 0), new Vector3(0.12f, 0.9f, 0.12f), yellow);
            var hook = new GameObject("Hook").transform;
            hook.SetParent(head, false);
            hook.localPosition = new Vector3(-3.4f, 0.5f, 0);
            Box(hook, new Vector3(0, -1.1f, 0), new Vector3(0.025f, 2.2f, 0.025f), Mat(C("#cfd5d8"), 0.6f, null, 1, 1, 0.8f));
            Box(hook, new Vector3(0, -2.35f, 0), new Vector3(0.6f, 0.3f, 0.6f), Mat(Rust, 0.2f));
            var spin = head.gameObject.AddComponent<Spin>();
            spin.speed = 6f + (t.GetInstanceID() % 7);
            hook.gameObject.AddComponent<Bob>();
        }
    }

    /// <summary>Vinç üst kısmını yavaşça döndürür, ara sıra yön değiştirir</summary>
    public class Spin : MonoBehaviour
    {
        public float speed = 8f;
        float dir = 1, timer;
        void Update()
        {
            timer += Time.deltaTime;
            if (timer > 9f) { timer = 0; dir = -dir; }
            transform.Rotate(0, speed * dir * Time.deltaTime, 0, Space.Self);
        }
    }

    /// <summary>Vinç kancasındaki yükü hafifçe sallar</summary>
    public class Bob : MonoBehaviour
    {
        Vector3 basePos; float phase;
        void Start() { basePos = transform.localPosition; phase = Random.value * 6f; }
        void Update() { transform.localPosition = basePos + new Vector3(0, Mathf.Sin(Time.time * 0.8f + phase) * 0.25f, 0); }
    }

    /// <summary>Yol boyunca gidip gelen basit araç</summary>
    public class CarMover : MonoBehaviour
    {
        Vector3 a, b; float speed, t; bool forward = true;

        public void Setup(Vector3 from, Vector3 to, float spd, float start, Color color)
        {
            a = from; b = to; speed = spd; t = start;
            var body = CityWorld.Mat(color, 0.6f, null, 1, 1, 0.2f);
            CityWorld.Box(transform, new Vector3(0, 0.22f, 0), new Vector3(0.9f, 0.25f, 0.45f), body);
            CityWorld.Box(transform, new Vector3(-0.05f, 0.42f, 0), new Vector3(0.5f, 0.2f, 0.4f), CityWorld.Mat(new Color(0.55f, 0.75f, 0.9f), 0.9f));
            var tyre = CityWorld.Mat(new Color(0.1f, 0.1f, 0.1f), 0.1f);
            foreach (var x in new[] { -0.3f, 0.3f }) foreach (var z in new[] { -0.22f, 0.22f })
                CityWorld.Box(transform, new Vector3(x, 0.1f, z), new Vector3(0.2f, 0.2f, 0.06f), tyre);
            Place();
        }

        void Place()
        {
            transform.localPosition = Vector3.Lerp(a, b, t);
            var dirv = (forward ? b - a : a - b);
            if (dirv.sqrMagnitude > 0.001f) transform.localRotation = Quaternion.LookRotation(Vector3.Cross(dirv.normalized, Vector3.up) * -1f, Vector3.up);
        }

        void Update()
        {
            float len = Mathf.Max(0.1f, Vector3.Distance(a, b));
            t += (forward ? 1 : -1) * speed * Time.deltaTime / len;
            if (t >= 1f) { t = 1f; forward = false; }
            else if (t <= 0f) { t = 0f; forward = true; }
            Place();
        }
    }
}
