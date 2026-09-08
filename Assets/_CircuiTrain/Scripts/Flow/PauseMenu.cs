using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace CircuiTrain.Flow
{
    /// <summary>
    /// In-mission pause menu. Esc toggles it. Continue resumes, Retry reloads the current mission
    /// scene, Exit returns to the Main hub. Freezes the mission with Time.timeScale while open.
    /// Builds its own overlay canvas in the shared CircuiTrain style (dark panel, amber accents).
    /// Put one in each mission scene.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        private static readonly Color Amber = new Color(1f, 0.66f, 0f, 1f);
        private static readonly Color Ink = new Color(0.93f, 0.94f, 0.96f, 1f);
        private static readonly Color PanelBg = new Color(0.06f, 0.06f, 0.09f, 0.98f);
        private static readonly Color Dim = new Color(0f, 0f, 0f, 0.72f);
        private static readonly Color BtnNormal = new Color(0.14f, 0.14f, 0.18f, 1f);
        private static readonly Color BtnHi = new Color(0.26f, 0.26f, 0.32f, 1f);
        private static readonly Color BtnPress = new Color(0.34f, 0.34f, 0.40f, 1f);

        private GameObject root;
        private bool paused;

        private void Start()
        {
            EnsureEventSystem();
            BuildUI();
            SetPaused(false);
        }

        private void OnDisable()
        {
            // never leave the game frozen if this object goes away
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                TogglePause();
        }

        public void TogglePause() { SetPaused(!paused); }

        public void SetPaused(bool value)
        {
            paused = value;
            if (root != null) root.SetActive(value);
            Time.timeScale = value ? 0f : 1f;
        }

        public void OnContinue() { SetPaused(false); }

        public void OnRetry()
        {
            Time.timeScale = 1f;
            var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            UnityEngine.SceneManagement.SceneManager.LoadScene(s.name);
        }

        public void OnExit()
        {
            Time.timeScale = 1f;
            GameFlow.ReturnToHub(false);
        }

        // A mission scene has no EventSystem of its own, so UI clicks never register. Create one
        // (with the new Input System UI module) so Continue / Retry / Exit are clickable.
        private void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        // ---------- UI ----------
        private void BuildUI()
        {
            root = new GameObject("PauseMenuCanvas");
            root.transform.SetParent(transform, false);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000; // above every mission HUD
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            root.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // full-screen dim (also blocks clicks to the mission behind)
            var dim = MakeImage(root.transform, "Dim", Dim);
            var drt = dim.rectTransform;
            drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.offsetMin = Vector2.zero; drt.offsetMax = Vector2.zero;

            // centered panel
            var panel = MakeImage(root.transform, "Panel", PanelBg);
            var prt = panel.rectTransform;
            prt.anchorMin = new Vector2(0.5f, 0.5f); prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.pivot = new Vector2(0.5f, 0.5f); prt.anchoredPosition = Vector2.zero; prt.sizeDelta = new Vector2(560, 500);

            // amber top rule
            var rule = MakeImage(panel.transform, "Rule", Amber);
            var rrt = rule.rectTransform;
            rrt.anchorMin = new Vector2(0.5f, 1f); rrt.anchorMax = new Vector2(0.5f, 1f); rrt.pivot = new Vector2(0.5f, 1f);
            rrt.anchoredPosition = new Vector2(0, -28); rrt.sizeDelta = new Vector2(120, 5);

            var title = MakeText(panel.transform, "Title", font, 52, TextAnchor.MiddleCenter, Amber);
            title.fontStyle = FontStyle.Bold; title.text = "PAUSED";
            var trt = title.rectTransform;
            trt.anchorMin = new Vector2(0.5f, 1f); trt.anchorMax = new Vector2(0.5f, 1f); trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0, -48); trt.sizeDelta = new Vector2(500, 80);

            MakeButton(panel.transform, font, "Continue", 60f, OnContinue);
            MakeButton(panel.transform, font, "Retry Mission", -30f, OnRetry);
            MakeButton(panel.transform, font, "Exit to Map", -120f, OnExit);

            var hint = MakeText(panel.transform, "Hint", font, 22, TextAnchor.MiddleCenter, new Color(0.6f,0.62f,0.68f,1f));
            hint.text = "Press Esc to resume";
            var hrt = hint.rectTransform;
            hrt.anchorMin = new Vector2(0.5f, 0f); hrt.anchorMax = new Vector2(0.5f, 0f); hrt.pivot = new Vector2(0.5f, 0f);
            hrt.anchoredPosition = new Vector2(0, 26); hrt.sizeDelta = new Vector2(500, 40);
        }

        private Image MakeImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private void MakeButton(Transform parent, Font font, string label, float y, UnityAction onClick)
        {
            var go = new GameObject(label.Replace(" ", "") + "Btn");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = Color.white; // tinted by the Button color block
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0, y); rt.sizeDelta = new Vector2(380, 76);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = BtnNormal; cb.highlightedColor = BtnHi; cb.pressedColor = BtnPress;
            cb.selectedColor = BtnNormal; cb.disabledColor = BtnNormal; cb.colorMultiplier = 1f; cb.fadeDuration = 0.08f;
            btn.colors = cb;
            btn.onClick.AddListener(onClick);

            var t = MakeText(go.transform, "Label", font, 30, TextAnchor.MiddleCenter, Amber);
            t.fontStyle = FontStyle.Bold; t.text = label;
            t.raycastTarget = false;
            var lrt = t.rectTransform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
        }

        private Text MakeText(Transform parent, string name, Font font, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = anchor; t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
    }
}
