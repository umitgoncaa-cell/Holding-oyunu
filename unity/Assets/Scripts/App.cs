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
    /// Uygulamanın giriş noktası. Sahnede tek bir boş nesneye eklenir (derleme betiği bunu otomatik yapar);
    /// kamera, tuval, olay sistemi ve tüm ekranları kodla kurar.
    /// </summary>
    public class App : MonoBehaviour
    {
        public const string Version = "0.1.0-unity";
        public const string WebUrl = "https://umitgoncaa-cell.github.io/Holding-oyunu/";

        public static App I { get; private set; }
        public Supa Db { get; private set; }

        /* Oyun verisi (web sürümündeki G nesnesinin karşılığı) */
        public JObject Profile;
        public JArray Projects = new JArray();
        public JArray Companies = new JArray();
        public readonly Dictionary<string, string> TypeNames = new Dictionary<string, string>();
        public JObject CurrentEvent;

        RectTransform safeRoot, screenHost, navBar;
        Text toastText; CanvasGroup toastGroup; Coroutine toastCo;
        IScreen current;
        readonly Dictionary<string, Button> navButtons = new Dictionary<string, Button>();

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
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            Db = gameObject.AddComponent<Supa>();
            BuildShell();
        }

        void Start()
        {
            if (Db.SignedIn) StartCoroutine(EnterGame());
            else Show(new LoginScreen());
        }

        /* ---------------- Kabuk ---------------- */
        void BuildShell()
        {
            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = UIKit.Bg; cam.orthographic = true;
            cam.transform.SetParent(transform);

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

            safeRoot = UIKit.Rect("SafeArea", canvasGo.transform);
            ApplySafeArea();

            navBar = UIKit.Panel(safeRoot, UIKit.Hex("#121c20"), "Nav").rectTransform;
            navBar.anchorMin = Vector2.zero; navBar.anchorMax = new Vector2(1, 0); navBar.pivot = new Vector2(0.5f, 0);
            navBar.sizeDelta = new Vector2(0, 150); navBar.anchoredPosition = Vector2.zero;
            var hl = navBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            AddNav("home", "Ana ekran", () => Show(new HomeScreen()));
            AddNav("projects", "Projeler", () => Show(new ProjectsScreen()));
            AddNav("more", "Diğer", () => Show(new MoreScreen()));
            navBar.gameObject.SetActive(false);

            screenHost = UIKit.Rect("Screens", safeRoot);
            UIKit.Stretch(screenHost, 0, 0, 0, 0);

            // Bildirim balonu
            var toast = UIKit.Panel(safeRoot, UIKit.Hex("#0f1a1e"), "Toast");
            toast.rectTransform.anchorMin = new Vector2(0, 1); toast.rectTransform.anchorMax = new Vector2(1, 1); toast.rectTransform.pivot = new Vector2(0.5f, 1);
            toast.rectTransform.sizeDelta = new Vector2(-60, 150); toast.rectTransform.anchoredPosition = new Vector2(0, -30);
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

        void AddNav(string id, string label, Action onClick)
        {
            var img = UIKit.Panel(navBar, new Color(0, 0, 0, 0), "Nav_" + id);
            var b = img.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => onClick());
            var t = UIKit.Label(img.transform, label, 30, UIKit.Dim, FontStyle.Bold, TextAnchor.MiddleCenter);
            UIKit.Stretch(t.rectTransform);
            navButtons[id] = b;
        }

        public void Show(IScreen s)
        {
            current?.Leave();
            UIKit.Clear(screenHost);
            current = s;
            bool nav = s.NavId != null;
            navBar.gameObject.SetActive(nav);
            screenHost.offsetMin = new Vector2(0, nav ? 150 : 0);
            foreach (var kv in navButtons) kv.Value.GetComponentInChildren<Text>().color = kv.Key == s.NavId ? UIKit.Acc : UIKit.Dim;
            s.Build(screenHost);
        }

        void Update()
        {
            current?.Tick(Time.unscaledDeltaTime);
            if (Input.GetKeyDown(KeyCode.Escape) && current is ProjectsScreen) Show(new HomeScreen());
        }

        public void Toast(string msg, bool error = false)
        {
            toastText.text = msg;
            toastText.color = error ? UIKit.Red : UIKit.Text;
            if (toastCo != null) StopCoroutine(toastCo);
            toastCo = StartCoroutine(ToastRoutine());
        }

        IEnumerator ToastRoutine()
        {
            toastGroup.alpha = 1;
            yield return new WaitForSecondsRealtime(3.2f);
            for (float a = 1; a > 0; a -= Time.unscaledDeltaTime * 3) { toastGroup.alpha = a; yield return null; }
            toastGroup.alpha = 0;
        }

        /* ---------------- Veri ---------------- */
        public IEnumerator EnterGame()
        {
            Show(new LoadingScreen("Oyun yükleniyor…"));
            string err = null;
            yield return Db.Rpc("ensure_profile", null, (r, e) => err = e);
            if (err != null && !Db.SignedIn) { Show(new LoginScreen()); Toast(err, true); yield break; }
            yield return LoadAll(e => err = e);
            if (err != null) { Show(new LoginScreen()); Toast(err, true); yield break; }
            Show(new HomeScreen());
        }

        public IEnumerator LoadAll(Action<string> done)
        {
            string err = null;
            yield return Db.Select("profiles?select=*&id=eq." + Db.UserId, (rows, e) => { err = e; if (rows != null && rows.Count > 0) Profile = (JObject)rows[0]; });
            if (err != null) { done(err); yield break; }
            yield return Db.Select("companies?select=*&order=created_at", (rows, e) => { if (rows != null) Companies = rows; });
            yield return Db.Select("projects?select=*&order=started_at.desc", (rows, e) => { if (rows != null) Projects = rows; });
            if (TypeNames.Count == 0)
                yield return Db.Select("project_types?select=id,name", (rows, e) =>
                {
                    if (rows != null) foreach (var r in rows) TypeNames[(string)r["id"]] = (string)r["name"];
                });
            yield return Db.Rpc("get_my_event", null, (r, e) => CurrentEvent = r as JObject);
            done(Profile == null ? "Profil bulunamadı." : null);
        }

        public void SignOut()
        {
            Db.SignOut();
            Profile = null; Projects = new JArray(); CurrentEvent = null;
            Show(new LoginScreen());
        }

        public string TypeName(string id) => id != null && TypeNames.TryGetValue(id, out var n) ? n : id ?? "Proje";
    }
}
