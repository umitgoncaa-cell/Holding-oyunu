using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HoldingSim.Game
{
    /// <summary>
    /// İzometrik şantiye haritası kamerası: sürükleyerek gezinme, iki parmakla / tekerlekle yakınlaştırma,
    /// kısa dokunuşla şantiye seçme. (Ümit'in IsometricCameraController betiğinin oyuna uyarlanmış hali.)
    /// Uyarlamalar: klavye ekseni yerine doğrudan tuşlar (Input Manager ekseni tanımlı olmasa da çalışır),
    /// sürükleme ile dokunuş ayrımı (sürüklemeden sonra yanlışlıkla seçim olmaz), seçim olayı arayüze haber verir.
    /// </summary>
    public class IsometricCameraController : MonoBehaviour
    {
        [Header("Kamera Referansı")]
        public Camera cam;

        [Header("Hareket (Pan) Ayarları")]
        public float panSpeed = 20f;
        public float dragSpeed = 0.05f;
        public float smoothTime = 0.1f;

        [Header("Harita Sınırları (X ve Z)")]
        public Vector2 panLimitMin = new Vector2(-50f, -50f);
        public Vector2 panLimitMax = new Vector2(50f, 50f);

        [Header("Yakınlaştırma (Zoom) Ayarları")]
        public float zoomSpeed = 5f;
        public float touchZoomSpeed = 0.05f;
        public float minZoom = 8f;
        public float maxZoom = 35f;

        [Header("Arsa Seçim Ayarları")]
        public LayerMask siteLayerMask = ~0;
        public ConstructionSite selectedSite;
        /// <summary>Bu kadar pikselden fazla kayan dokunuş seçim sayılmaz</summary>
        public float tapThreshold = 18f;

        public event Action<ConstructionSite> OnSiteSelected;

        Vector3 targetPosition;
        Vector3 velocity = Vector3.zero;
        Vector3 dragOrigin, pressOrigin;
        bool isDragging, pressStartedOnUI, wasPinching;
        float targetZoom;

        void OnEnable()
        {
            if (cam == null) cam = GetComponent<Camera>();
            if (cam == null) cam = Camera.main;
            targetPosition = transform.position;
            targetZoom = cam.orthographic ? cam.orthographicSize : cam.fieldOfView;
            velocity = Vector3.zero;
            isDragging = false;
        }

        /// <summary>Kamerayı bir noktaya anında taşır (harita yeniden kurulduğunda)</summary>
        public void JumpTo(Vector3 groundPoint, float zoom)
        {
            var offset = transform.position - GroundUnderCamera();
            targetPosition = groundPoint + offset;
            transform.position = targetPosition;
            targetZoom = Mathf.Clamp(zoom, minZoom, maxZoom);
            if (cam.orthographic) cam.orthographicSize = targetZoom; else cam.fieldOfView = targetZoom;
        }

        void Update()
        {
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) pressStartedOnUI = IsPointerOverUI();

            if (!pressStartedOnUI)
            {
                HandleKeyboardMovement();
                HandleMouseAndTouchInput();
                HandleSelection();
            }
            if (Input.GetMouseButtonUp(0) || Input.GetMouseButtonUp(1)) { pressStartedOnUI = false; isDragging = false; }

            // Sınırları, kameranın baktığı yer üzerinden uygula
            var ground = targetPosition - (transform.position - GroundUnderCamera());
            var clamped = new Vector3(Mathf.Clamp(ground.x, panLimitMin.x, panLimitMax.x), ground.y, Mathf.Clamp(ground.z, panLimitMin.y, panLimitMax.y));
            targetPosition += clamped - ground;

            transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref velocity, smoothTime);
            if (cam.orthographic) cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetZoom, Time.deltaTime * 10f);
            else cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetZoom, Time.deltaTime * 10f);
        }

        Vector3 GroundUnderCamera()
        {
            var f = transform.forward;
            if (Mathf.Abs(f.y) < 0.01f) return transform.position;
            float t = -transform.position.y / f.y;
            return transform.position + f * t;
        }

        void HandleKeyboardMovement()
        {
            float h = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            float v = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
            if (h == 0 && v == 0) return;
            Vector3 forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
            targetPosition += (forward * v + right * h).normalized * panSpeed * Time.deltaTime;
        }

        void HandleMouseAndTouchInput()
        {
            // MOBİL: iki parmakla yakınlaştırma
            if (Input.touchCount == 2)
            {
                isDragging = false;
                wasPinching = true;
                Touch t0 = Input.GetTouch(0), t1 = Input.GetTouch(1);
                float prev = ((t0.position - t0.deltaPosition) - (t1.position - t1.deltaPosition)).magnitude;
                float cur = (t0.position - t1.position).magnitude;
                targetZoom = Mathf.Clamp(targetZoom - (cur - prev) * touchZoomSpeed, minZoom, maxZoom);
                return;
            }

            // PC: tekerlek
            float scroll = Input.mouseScrollDelta.y;
            if (scroll != 0f) targetZoom = Mathf.Clamp(targetZoom - scroll * zoomSpeed, minZoom, maxZoom);

            // Sürükleyerek gezinme
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
            {
                dragOrigin = pressOrigin = Input.mousePosition;
                isDragging = true;
                wasPinching = false;
            }
            if ((Input.GetMouseButton(0) || Input.GetMouseButton(1)) && isDragging && Input.touchCount < 2)
            {
                Vector3 delta = Input.mousePosition - dragOrigin;
                dragOrigin = Input.mousePosition;
                Vector3 forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                Vector3 right = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
                // Ekran yoğunluğuna göre ölçekle (yüksek çözünürlüklü telefonlarda aşırı hızlanmasın)
                float density = 1080f / Mathf.Max(1, Screen.width);
                float zoomFactor = targetZoom / 15f;
                targetPosition += (-right * delta.x - forward * delta.y) * dragSpeed * zoomFactor * density;
            }
        }

        void HandleSelection()
        {
            if (!Input.GetMouseButtonUp(0) || wasPinching) return;
            if ((Input.mousePosition - pressOrigin).magnitude > tapThreshold) return; // sürüklemeydi
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 500f, siteLayerMask))
            {
                var site = hit.collider.GetComponentInParent<ConstructionSite>();
                if (site != null) { SelectSite(site); return; }
            }
            SelectSite(null);
        }

        public void SelectSite(ConstructionSite site)
        {
            if (selectedSite != null) selectedSite.SetSelected(false);
            selectedSite = site;
            if (site != null)
            {
                site.SetSelected(true);
                // Kamerayı seçilen şantiyeye yumuşakça odakla
                var offset = transform.position - GroundUnderCamera();
                targetPosition = new Vector3(site.transform.position.x, 0, site.transform.position.z) + offset;
            }
            OnSiteSelected?.Invoke(site);
        }

        static bool IsPointerOverUI()
        {
            if (EventSystem.current == null) return false;
            if (EventSystem.current.IsPointerOverGameObject()) return true;
            for (int i = 0; i < Input.touchCount; i++)
                if (EventSystem.current.IsPointerOverGameObject(Input.GetTouch(i).fingerId)) return true;
            return false;
        }
    }
}
