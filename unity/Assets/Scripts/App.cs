using System;
using System.Collections;
using System.Collections.Generic;
using HoldingSim.Net;
using HoldingSim.Screens;
using HoldingSim.UI;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoldingSim
{
    /// <summary>
    /// Uygulamanın giriş noktası. Kamera, tuval, olay sistemi ve tüm ekranları kodla kurar.
    /// Veriler web sürümüyle aynı Supabase veritabanından gelir.
    /// </summary>
    public class App : MonoBehaviour
    {
        public const string Version = "0.2.0-unity";
        public const string WebUrl = "https://umitgoncaa-cell.github.io/Holding-oyunu/";

        public static App I { get; private set; }
        public Supa Db { get; private set; }

        /* ---------- Sabit veriler (bir kez yüklenir) ---------- */
        public readonly Dictionary<int, JObject> Cities = new Dictionary<int, JObject>();
        public readonly Dictionary<int, JObject> Districts = new Dictionary<int, JObject>();
        public JArray Types = new JArray();
        public readonly Dictionary<string, JToken> Config = new Dictionary<string, JToken>();
        bool staticLoaded;

        /* ---------- Oyuncu verisi ---------- */
        public JObject Profile;
        public JArray Projects = new JArray(), Companies = new JArray(), Plots = new JArray(), Staff = new JArray(), Loans = new JArray();
        public JArray Invites = new JArray(), MyListings = new JArray(), MyAuctions = new JArray();
        public JObject Insurance, Quests, GuildMember, CurrentEvent, Weather;
        public JArray Regions;

        RectTransform safeRoot, screenHost, navBar;
        CanvasGroup screenFade;
        float fadeT = 1f, fadeBaseY;
        readonly Dictionary<string, Image> navPills = new Dictionary<string, Image>();
        Text toastText; CanvasGroup toastGroup; Coroutine toastCo;
        IScreen current;
        public IScreen Current => current;
        readonly Dictionary<string, Button> navButtons = new Dictionary<string, Button>();
        readonly Dictionary<string, RawImage> navIcons = new Dictionary<string, RawImage>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (FindObjectOfType<App>() == null) new GameObject("App").AddComponent<App>();
        }

        void Awake()
        {
            if (I != null) { Destroy(gameObject); return; }
            I = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            Db = gameObject.AddComponent<Supa>();
            gameObject.AddComponent<HoldingSim.Game.ContractorManager>();
            gameObject.AddComponent<HoldingSim.Game.RegionManager>();
            BuildShell();
        }

        void Start()
        {
            if (Db.SignedIn) StartCoroutine(EnterGame());
            else Show(new LoginScreen());
        }

        /* ---------------- Şantiye haritası (3B) ---------------- */
        public Camera WorldCam { get; private set; }
        Image backgroundImage;

        /// <summary>İzometrik haritayı açar/kapatır; açıkken arayüz arka planı saydamlaşır ve kamera haritayı çizer</summary>
        public HoldingSim.Game.IsometricCameraController ShowWorld(bool on, JArray forSale = null)
        {
            var world = HoldingSim.Game.CityWorld.Ensure();
            world.gameObject.SetActive(on);
            if (backgroundImage != null) backgroundImage.enabled = !on;
            var ctl = WorldCam.GetComponent<HoldingSim.Game.IsometricCameraController>();
            if (ctl == null) { ctl = WorldCam.gameObject.AddComponent<HoldingSim.Game.IsometricCameraController>(); ctl.enabled = false; }
            if (on)
            {
                var rm = HoldingSim.Game.RegionManager.Instance;
                var b = world.Rebuild(rm != null ? rm.ProjectsInRegion() : Projects, rm != null ? rm.PlotsInRegion() : Plots, forSale, Place, p => TypeName((string)p["type"]), HoldingSim.Screens.ProjectsScreen.Pct);
                WorldCam.backgroundColor = UIKit.Hex("#142026");
                WorldCam.transform.rotation = Quaternion.Euler(32, 45, 0);
                WorldCam.transform.position = b.center - WorldCam.transform.forward * 80f;
                WorldCam.orthographicSize = 16;
                ctl.cam = WorldCam;
                ctl.minZoom = 6; ctl.maxZoom = 40;
                ctl.panLimitMin = new Vector2(b.min.x - 6, b.min.z - 6);
                ctl.panLimitMax = new Vector2(b.max.x + 6, b.max.z + 6);
                ctl.enabled = true;
                ctl.JumpTo(b.center, Mathf.Clamp(Mathf.Max(b.size.x, b.size.z) * 0.55f + 8, 10, 36));
            }
            else
            {
                ctl.enabled = false;
                ctl.SelectSite(null);
                WorldCam.backgroundColor = UIKit.Bg;
            }
            return ctl;
        }

        /* ---------------- Kabuk ---------------- */
        void BuildShell()
        {
            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = UIKit.Bg; cam.orthographic = true;
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 400f;
            cam.transform.SetParent(transform);
            WorldCam = cam;

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            es.transform.SetParent(transform);

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform);
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920); scaler.matchWidthOrHeight = 0.35f;

            var bg = UIKit.Panel(canvasGo.transform, UIKit.Bg, "Background");
            UIKit.Stretch(bg.rectTransform);
            backgroundImage = bg;
            bg.sprite = UIKit.BackgroundGradient(); bg.color = Color.white;

            safeRoot = UIKit.Rect("SafeArea", canvasGo.transform);
            ApplySafeArea();

            screenHost = UIKit.Rect("Screens", safeRoot);
            UIKit.Stretch(screenHost);
            screenFade = screenHost.gameObject.AddComponent<CanvasGroup>();

            navBar = UIKit.Panel(safeRoot, UIKit.Hex("#121c20"), "Nav").rectTransform;
            navBar.anchorMin = Vector2.zero; navBar.anchorMax = new Vector2(1, 0); navBar.pivot = new Vector2(0.5f, 0);
            navBar.sizeDelta = new Vector2(0, 150); navBar.anchoredPosition = Vector2.zero;
            var navLine = UIKit.Panel(navBar, new Color(1, 1, 1, 0.06f), "TopLine");
            navLine.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var nlr = navLine.rectTransform; nlr.anchorMin = new Vector2(0, 1); nlr.anchorMax = new Vector2(1, 1); nlr.pivot = new Vector2(0.5f, 1);
            nlr.sizeDelta = new Vector2(0, 2); nlr.anchoredPosition = Vector2.zero; navLine.raycastTarget = false;
            var hl = navBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            AddNav("home", "Ana ekran", "ev", () => Show(new HomeScreen()));
            AddNav("land", "Arsalar", "arsa", () => Show(new LandScreen()));
            AddNav("projects", "Projeler", "bina", () => Show(new ProjectsScreen()));
            AddNav("tenders", "İhaleler", "ihale", () => Show(new TendersScreen()));
            AddNav("more", "Diğer", "diger", () => Show(new MoreScreen()));
            navBar.gameObject.SetActive(false);

            var overlay = UIKit.Rect("Overlay", safeRoot);
            UIKit.Stretch(overlay);
            UIKit.OverlayHost = overlay;

            var toast = UIKit.Panel(safeRoot, UIKit.Hex("#0f1a1e"), "Toast");
            toast.rectTransform.anchorMin = new Vector2(0, 1); toast.rectTransform.anchorMax = new Vector2(1, 1); toast.rectTransform.pivot = new Vector2(0.5f, 1);
            toast.rectTransform.sizeDelta = new Vector2(-60, 170); toast.rectTransform.anchoredPosition = new Vector2(0, -30);
            toastText = UIKit.Label(toast.transform, "", 30, UIKit.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            UIKit.Stretch(toastText.rectTransform, 24, 8, 24, 8);
            toastGroup = toast.gameObject.AddComponent<CanvasGroup>(); toastGroup.alpha = 0; toastGroup.blocksRaycasts = false;
        }

        void ApplySafeArea()
        {
            var sa = Screen.safeArea;
            var min = sa.position; var max = sa.position + sa.size;
            min.x /= Screen.width; min.y /= Screen.height; max.x /= Screen.width; max.y /= Screen.height;
            safeRoot.anchorMin = min; safeRoot.anchorMax = max; safeRoot.offsetMin = Vector2.zero; safeRoot.offsetMax = Vector2.zero;
        }

        void AddNav(string id, string label, string icon, Action onClick)
        {
            var img = UIKit.Panel(navBar, new Color(0, 0, 0, 0), "Nav_" + id);
            var b = img.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => onClick());
            var pill = UIKit.Panel(img.transform, new Color(UIKit.Acc.r, UIKit.Acc.g, UIKit.Acc.b, 0.16f), "Pill");
            UIKit.Round(pill, 40);
            var prt = pill.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 1); prt.pivot = new Vector2(0.5f, 1);
            prt.sizeDelta = new Vector2(132, 76); prt.anchoredPosition = new Vector2(0, -11);
            pill.raycastTarget = false; pill.enabled = false;
            navPills[id] = pill;
            var ic = UIKit.Rect("Icon", img.transform).gameObject.AddComponent<RawImage>();
            ic.texture = UIKit.Tex("Icons/" + icon);
            ic.color = ic.texture != null ? UIKit.Dim : new Color(0, 0, 0, 0);
            ic.raycastTarget = false;
            var ir = ic.rectTransform;
            ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 1); ir.pivot = new Vector2(0.5f, 1);
            ir.sizeDelta = new Vector2(58, 58); ir.anchoredPosition = new Vector2(0, -20);
            var t = UIKit.Label(img.transform, label, 25, UIKit.Dim, FontStyle.Bold, TextAnchor.MiddleCenter);
            var tr = t.rectTransform;
            tr.anchorMin = new Vector2(0, 0); tr.anchorMax = new Vector2(1, 0); tr.pivot = new Vector2(0.5f, 0);
            tr.sizeDelta = new Vector2(0, 50); tr.anchoredPosition = new Vector2(0, 18);
            navButtons[id] = b;
            navIcons[id] = ic;
        }

        public void Show(IScreen s)
        {
            current?.Leave();
            UIKit.Clear(screenHost);
            UIKit.Clear(UIKit.OverlayHost);
            current = s;
            bool nav = s.NavId != null;
            navBar.gameObject.SetActive(nav);
            screenHost.offsetMin = new Vector2(0, nav ? 150 : 0); screenHost.offsetMax = Vector2.zero;
            foreach (var kv in navButtons) kv.Value.GetComponentInChildren<Text>().color = kv.Key == s.NavId ? UIKit.Acc : UIKit.Dim;
            foreach (var kv in navIcons) if (kv.Value.texture != null) kv.Value.color = kv.Key == s.NavId ? UIKit.Acc : UIKit.Dim;
            foreach (var kv in navPills) kv.Value.enabled = kv.Key == s.NavId;
            s.Build(screenHost);
            // Ekran geçişi: hafif kayarak belirme
            fadeT = 0f;
            fadeBaseY = screenHost.anchoredPosition.y;
            if (screenFade != null) screenFade.alpha = 0f;
        }

        void AnimateScreen()
        {
            if (fadeT >= 1f || screenFade == null) return;
            fadeT = Mathf.Min(1f, fadeT + Time.unscaledDeltaTime / 0.18f);
            float e = 1f - Mathf.Pow(1f - fadeT, 3f);
            screenFade.alpha = e;
            screenHost.anchoredPosition = new Vector2(screenHost.anchoredPosition.x, fadeBaseY - 36f * (1f - e));
        }

        /// <summary>Geçerli ekranı verileri koruyarak yeniden çizer</summary>
        public void Redraw()
        {
            if (current == null) return;
            UIKit.Clear(screenHost);
            current.Build(screenHost);
        }

        void Update()
        {
            current?.Tick(Time.unscaledDeltaTime);
            AnimateScreen();
            autoTimer += Time.unscaledDeltaTime;
            if (autoTimer >= 20f) { autoTimer = 0; if (NeedsAutoCollect()) StartCoroutine(AutoCollect()); }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (UIKit.OverlayHost.childCount > 0) UIKit.Clear(UIKit.OverlayHost);
                else if (current != null && current.NavId != "home" && current.NavId != null) Show(new HomeScreen());
            }
        }

        /* ---------------- Otomatik gelir ----------------
           Kira, maaş ve kredi taksitleri sunucuda saatlik işlenir; uygulama açıkken
           biten projeleri de beklemeden teslim eder. Toplama butonu yok. */
        float autoTimer;
        bool autoBusy;
        bool NeedsAutoCollect()
        {
            if (Profile == null || autoBusy || !Db.SignedIn) return false;
            foreach (var pr in Projects)
                if ((string)pr["status"] == "insaat" && pr["finish_at"] != null && pr["finish_at"].Type != JTokenType.Null
                    && DateTime.Parse((string)pr["finish_at"], null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal) <= DateTime.UtcNow) return true;
            var lc = Profile["last_collect_at"];
            if (lc == null || lc.Type == JTokenType.Null) return false;
            var last = DateTime.Parse((string)lc, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal);
            return (DateTime.UtcNow - last).TotalMinutes > 65;
        }
        public IEnumerator AutoCollect()
        {
            if (autoBusy) yield break;
            autoBusy = true;
            JToken res = null; string err = null;
            yield return Db.Rpc("collect_income", null, (r, e) => { res = r; err = e; });
            if (err == null && res != null)
            {
                int done = res["completed"] != null && res["completed"].Type != JTokenType.Null ? (int)res["completed"] : 0;
                double sold = res["sold"] != null && res["sold"].Type != JTokenType.Null ? (double)res["sold"] : 0;
                yield return LoadAll(_ => { });
                Redraw();
                if (done > 0) Toast($"{done} proje teslim edildi" + (sold > 0 ? $" · +{UIKit.Money(sold)}" : ""));
            }
            autoBusy = false;
        }

        public void Toast(string msg, bool error = false)
        {
            toastText.text = msg;
            toastText.color = error ? UIKit.Red : UIKit.Text;
            toastText.transform.parent.SetAsLastSibling();
            if (toastCo != null) StopCoroutine(toastCo);
            toastCo = StartCoroutine(ToastRoutine());
        }

        IEnumerator ToastRoutine()
        {
            toastGroup.alpha = 1;
            yield return new WaitForSecondsRealtime(3.4f);
            for (float a = 1; a > 0; a -= Time.unscaledDeltaTime * 3) { toastGroup.alpha = a; yield return null; }
            toastGroup.alpha = 0;
        }

        /* ---------------- Sunucu çağrısı kısayolu ---------------- */
        /// <summary>RPC çağırır; hata olursa kırmızı bildirim gösterir, başarılıysa onOk çalışır.</summary>
        public void Call(string fn, JObject args, Action<JToken> onOk, Action onFail = null)
        {
            StartCoroutine(Db.Rpc(fn, args, (r, err) =>
            {
                if (err != null) { Toast(err, true); onFail?.Invoke(); return; }
                onOk?.Invoke(r);
            }));
        }

        /// <summary>Tüm oyuncu verisini yeniler, ardından geçerli ekranı yeniden çizer</summary>
        public void Refresh(Action then = null)
        {
            StartCoroutine(LoadAll(err =>
            {
                if (err != null) Toast(err, true);
                Redraw();
                then?.Invoke();
            }));
        }

        /* ---------------- Veri ---------------- */
        public IEnumerator EnterGame()
        {
            Show(new LoadingScreen("Oyun yükleniyor…"));
            string err = null;
            yield return Db.Rpc("ensure_profile", null, (r, e) => err = e);
            if (err != null && !Db.SignedIn) { Show(new LoginScreen()); Toast(err, true); yield break; }
            yield return LoadStatic();
            yield return LoadAll(e => err = e);
            if (err != null) { Show(new LoginScreen()); Toast(err, true); yield break; }
            Show(new HomeScreen());
            StartCoroutine(AutoCollect());
            StartCoroutine(Updater.Check(true));
        }

        IEnumerator LoadStatic()
        {
            if (staticLoaded) yield break;
            yield return Db.Select("cities?select=*&order=plate", (rows, e) => { if (rows != null) foreach (JObject r in rows) Cities[(int)r["id"]] = r; });
            yield return Db.Select("districts?select=id,city_id,name,base_price_m2,demand_index,dev_index&limit=3000", (rows, e) => { if (rows != null) foreach (JObject r in rows) Districts[(int)r["id"]] = r; });
            yield return Db.Select("project_types?select=*&order=sort", (rows, e) => { if (rows != null) Types = rows; });
            yield return Db.Select("game_config?select=key,value", (rows, e) => { if (rows != null) foreach (JObject r in rows) Config[(string)r["key"]] = r["value"]; });
            staticLoaded = true;
        }

        public IEnumerator LoadAll(Action<string> done)
        {
            string err = null;
            string uid = Db.UserId;
            yield return Db.Select("profiles?select=*&id=eq." + uid, (rows, e) => { err = e; if (rows != null && rows.Count > 0) Profile = (JObject)rows[0]; });
            if (err != null) { done(err); yield break; }
            yield return Db.Select("companies?select=*&owner_id=eq." + uid + "&order=created_at", (rows, e) => { if (rows != null) Companies = rows; });
            yield return Db.Select("projects?select=*&order=started_at.desc", (rows, e) => { if (rows != null) Projects = rows; });
            yield return Db.Select("plots?select=*&owner_id=eq." + uid + "&order=created_at", (rows, e) => { if (rows != null) Plots = rows; });
            yield return Db.Select("staff?select=*&status=eq.calisiyor&order=hired_at", (rows, e) => { if (rows != null) Staff = rows; });
            yield return Db.Select("loans?select=*&player_id=eq." + uid + "&status=in.(aktif,gecikmede,temerrut)&order=created_at", (rows, e) => { if (rows != null) Loans = rows; });
            yield return Db.Select("market_listings?select=id,kind,plot_id,price&seller_id=eq." + uid + "&status=eq.aktif", (rows, e) => { if (rows != null) MyListings = rows; });
            yield return Db.Select("auctions?select=plot_id&seller_id=eq." + uid + "&status=eq.active", (rows, e) => { if (rows != null) MyAuctions = rows; });
            yield return Db.Select("guild_members?select=*&player_id=eq." + uid, (rows, e) => { GuildMember = rows != null && rows.Count > 0 ? (JObject)rows[0] : null; });
            yield return Db.Rpc("insurance_quote", null, (r, e) => Insurance = r as JObject);
            yield return Db.Rpc("my_consortium_invites", null, (r, e) => Invites = r as JArray ?? new JArray());
            yield return Db.Rpc("get_my_quests", null, (r, e) => Quests = r as JObject);
            yield return Db.Rpc("get_my_event", null, (r, e) => CurrentEvent = r as JObject);
            yield return Db.Rpc("get_weather", new JObject(), (r, e) => Weather = r as JObject);
            yield return Db.Rpc("get_regions", new JObject(), (r, e) => Regions = r as JArray);
            HoldingSim.Game.ContractorManager.Instance?.Sync(Profile, Staff);
            done(Profile == null ? "Profil bulunamadı." : null);
        }

        public void SignOut()
        {
            Db.SignOut();
            Profile = null; Projects = new JArray(); CurrentEvent = null;
            Show(new LoginScreen());
        }

        /* ---------------- Yardımcılar ---------------- */
        public double Cfg(string key, double def)
        {
            if (!Config.TryGetValue(key, out var v) || v == null) return def;
            try { return v.Type == JTokenType.String ? double.Parse((string)v, System.Globalization.CultureInfo.InvariantCulture) : (double)v; }
            catch { return def; }
        }

        public JObject TypeOf(string id)
        {
            foreach (JObject t in Types) if ((string)t["id"] == id) return t;
            return null;
        }

        public string TypeName(string id) => (string)TypeOf(id)?["name"] ?? id ?? "Proje";

        public string Place(JToken plot)
        {
            if (plot == null) return "";
            int did = (int)plot["district_id"];
            if (!Districts.TryGetValue(did, out var d)) return "";
            string city = Cities.TryGetValue((int)d["city_id"], out var c) ? (string)c["name"] : "";
            return city + " / " + (string)d["name"];
        }

        public double LandIndex => Cfg("market.land_index", 1);

        public double PlotValue(JToken plot)
        {
            double dev = 1;
            if (Districts.TryGetValue((int)plot["district_id"], out var d) && d["dev_index"] != null && d["dev_index"].Type != JTokenType.Null) dev = (double)d["dev_index"];
            return (double)plot["base_price"] * LandIndex * dev;
        }

        public JObject ProjectOnPlot(string plotId)
        {
            foreach (JObject p in Projects) if ((string)p["plot_id"] == plotId) return p;
            return null;
        }

        public bool PlotInAuction(string plotId) { foreach (var a in MyAuctions) if ((string)a["plot_id"] == plotId) return true; return false; }
        public JObject PlotListing(string plotId) { foreach (JObject l in MyListings) if ((string)l["plot_id"] == plotId) return l; return null; }
        public bool PlotIsCollateral(string plotId) { foreach (var l in Loans) if ((string)l["collateral_plot_id"] == plotId) return true; return false; }

        /* ---------------- Hava ---------------- */
        public static readonly Dictionary<string, string> WxName = new Dictionary<string, string>
        { ["gunesli"] = "Güneşli", ["yagmurlu"] = "Yağmurlu", ["karli"] = "Karlı", ["firtina"] = "Fırtına" };
        public static readonly Dictionary<string, string> WxIcon = new Dictionary<string, string>
        { ["gunesli"] = "gunes", ["yagmurlu"] = "yagmur", ["karli"] = "kar", ["firtina"] = "firtina" };

        public JToken WeatherOfCity(int? cityId)
        {
            if (cityId == null || !(Weather?["cities"] is JArray list)) return null;
            foreach (var c in list) if ((int)c["city_id"] == cityId.Value) return c;
            return null;
        }

        /// <summary>En ileri giden inşaatın ilindeki hava; yoksa listedeki ilk il</summary>
        public JToken MainWeather()
        {
            if (!(Weather?["cities"] is JArray list) || list.Count == 0) return null;
            var rm = HoldingSim.Game.RegionManager.Instance;
            JToken best = null; float bestPct = -1;
            foreach (JObject p in Projects)
            {
                if ((string)p["status"] != "insaat") continue;
                float v = HoldingSim.Screens.ProjectsScreen.Pct(p);
                if (v >= 1 || v <= bestPct) continue;
                var w = rm != null ? WeatherOfCity(rm.CityOfProject(p)) : null;
                if (w != null) { best = w; bestPct = v; }
            }
            return best ?? list[0];
        }

        public double Cash => Profile == null ? 0 : (double)Profile["cash"];
        public int Level => Profile == null ? 1 : (int)Profile["level"];

        public static readonly string[] Tiers = { "Şahıs firması", "Limited şirket", "Anonim şirket", "Holding", "Halka arz", "Uluslararası" };
        public static readonly Dictionary<string, string> Zoning = new Dictionary<string, string>
        { ["konut"] = "Konut", ["ticari"] = "Ticari", ["sanayi"] = "Sanayi", ["turizm"] = "Turizm", ["kamu"] = "Kamu" };
        public static readonly Dictionary<string, string> Quality = new Dictionary<string, string>
        { ["ekonomik"] = "Ekonomik", ["standart"] = "Standart", ["luks"] = "Lüks" };
    }
}
