using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace CircuiTrain.UI.Briefing
{
    /// <summary>
    /// A "Safety Gear" briefing. Shows the electrician's PPE one piece at a time on a slow
    /// turntable, with a card naming it and saying what it is for. The player cycles through with
    /// the on-screen buttons or the Left/Right arrow keys. This is a teaching screen only, not
    /// gear worn in gameplay.
    ///
    /// Self-building: it creates its own camera, lights, pedestal, turntable and UI, so it runs in
    /// an otherwise empty scene. Fill <see cref="items"/> with the PPE prefabs and their captions.
    /// </summary>
    public class PPEBriefing : MonoBehaviour
    {
        [Serializable]
        public class Item
        {
            public GameObject prefab;
            public string title = "Item";
            [TextArea] public string whatFor = "";
            public float targetHeight = 0.4f;
            public bool placeholder;
        }

        [SerializeField] private Item[] items = Array.Empty<Item>();

        private static readonly Color Amber = new Color(1f, 0.66f, 0f, 1f);
        private static readonly Color AmberDim = new Color(1f, 0.79f, 0.23f, 1f);
        private static readonly Color Ink = new Color(0.92f, 0.94f, 0.96f, 1f);
        private static readonly Color PanelBg = new Color(0.06f, 0.07f, 0.10f, 0.96f);
        private static readonly Color BtnNormal = new Color(0.14f, 0.14f, 0.18f, 1f);
        private static readonly Color BtnHi = new Color(0.26f, 0.26f, 0.32f, 1f);
        private static readonly Color BtnPress = new Color(0.34f, 0.34f, 0.40f, 1f);

        private Transform turntable;
        private GameObject current;
        private int index;

        private Text titleText, bodyText, counterText, tagText;

        private void Start()
        {
            EnsureEventSystem();
            BuildWorld();
            BuildUI();
            Show(0);
        }

        private void Update()
        {
            if (turntable != null) turntable.Rotate(0f, 18f * Time.deltaTime, 0f, Space.World);

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.rightArrowKey.wasPressedThisFrame) Next();
                else if (kb.leftArrowKey.wasPressedThisFrame) Prev();
            }
        }

        public void Next() { if (items.Length > 0) Show((index + 1) % items.Length); }
        public void Prev() { if (items.Length > 0) Show((index - 1 + items.Length) % items.Length); }

        private void Show(int i)
        {
            index = i;
            if (current != null) Destroy(current);
            if (items.Length == 0) return;
            var it = items[i];

            if (it.prefab != null)
            {
                current = Instantiate(it.prefab, turntable);
                current.transform.localPosition = Vector3.zero;
                current.transform.localRotation = Quaternion.identity;
                // scale to target height and seat on the pedestal top
                var rends = current.GetComponentsInChildren<Renderer>(true);
                if (rends.Length > 0)
                {
                    var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
                    float dim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    float s = it.targetHeight / Mathf.Max(dim, 0.0001f);
                    current.transform.localScale *= s;
                    // re-measure and seat so the item sits on the turntable plane, centered
                    rends = current.GetComponentsInChildren<Renderer>(true);
                    b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
                    Vector3 worldDelta = new Vector3(
                        turntable.position.x - b.center.x,
                        turntable.position.y - b.min.y,
                        turntable.position.z - b.center.z);
                    current.transform.position += worldDelta;
                }
            }

            if (titleText != null) titleText.text = it.title;
            if (bodyText != null) bodyText.text = it.whatFor;
            if (counterText != null) counterText.text = (i + 1) + " / " + items.Length;
            if (tagText != null) tagText.gameObject.SetActive(it.placeholder);
        }

        // ---------- world ----------
        private void BuildWorld()
        {
            var key = new GameObject("BriefKey").AddComponent<Light>();
            key.type = LightType.Directional; key.intensity = 1.05f; key.color = new Color(1f, 0.97f, 0.9f);
            key.transform.rotation = Quaternion.Euler(42, -28, 0);
            var fill = new GameObject("BriefFill").AddComponent<Light>();
            fill.type = LightType.Directional; fill.intensity = 0.4f; fill.color = new Color(0.72f, 0.8f, 1f);
            fill.transform.rotation = Quaternion.Euler(-12, 150, 0);

            var pivotY = 0.62f;
            var litShader = Shader.Find("Universal Render Pipeline/Lit");
            // pedestal body (dark)
            var ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ped.name = "Pedestal";
            ped.transform.position = new Vector3(0f, pivotY - 0.09f, 0f);
            ped.transform.localScale = new Vector3(0.62f, 0.09f, 0.62f);
            var pm = new Material(litShader); pm.color = new Color(0.11f, 0.12f, 0.16f);
            ped.GetComponent<Renderer>().sharedMaterial = pm;
            // thin amber trim disc at the top edge
            var trim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trim.name = "PedestalTrim";
            trim.transform.position = new Vector3(0f, pivotY - 0.006f, 0f);
            trim.transform.localScale = new Vector3(0.6f, 0.006f, 0.6f);
            var tm = new Material(litShader); tm.color = Amber;
            tm.EnableKeyword("_EMISSION"); tm.SetColor("_EmissionColor", Amber * 0.3f);
            trim.GetComponent<Renderer>().sharedMaterial = tm;
            // dark top cap, leaving a thin amber rim around the edge
            var cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "PedestalCap";
            cap.transform.position = new Vector3(0f, pivotY + 0.002f, 0f);
            cap.transform.localScale = new Vector3(0.52f, 0.008f, 0.52f);
            var cm = new Material(litShader); cm.color = new Color(0.13f, 0.14f, 0.18f);
            cap.GetComponent<Renderer>().sharedMaterial = cm;

            var tt = new GameObject("Turntable");
            tt.transform.position = new Vector3(0f, pivotY + 0.01f, 0f);
            turntable = tt.transform;

            var camGO = new GameObject("BriefCam");
            var cam = camGO.AddComponent<Camera>(); camGO.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.05f, 0.06f, 0.09f);
            cam.fieldOfView = 40;
            camGO.transform.position = new Vector3(0f, pivotY + 0.33f, -1.55f);
            camGO.transform.LookAt(new Vector3(0f, pivotY + 0.18f, 0f));
        }

        private void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        // ---------- ui ----------
        private void BuildUI()
        {
            var root = new GameObject("PPEBriefingCanvas");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 500;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            root.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // header
            var header = MakeText(root.transform, "Header", font, 44, TextAnchor.UpperCenter, Amber);
            header.fontStyle = FontStyle.Bold; header.text = "SAFETY GEAR";
            Anchor(header.rectTransform, new Vector2(0.5f,1f), new Vector2(0,-40), new Vector2(1200,56));
            var sub = MakeText(root.transform, "Sub", font, 24, TextAnchor.UpperCenter, new Color(0.7f,0.72f,0.78f,1f));
            sub.text = "What every electrician wears, and why";
            Anchor(sub.rectTransform, new Vector2(0.5f,1f), new Vector2(0,-96), new Vector2(1200,36));

            // info card (right side)
            var card = MakeImage(root.transform, "Card", PanelBg);
            Anchor(card.rectTransform, new Vector2(1f,0.5f), new Vector2(-60,20), new Vector2(560,440));
            var rule = MakeImage(card.transform, "Rule", Amber);
            Anchor(rule.rectTransform, new Vector2(0f,1f), new Vector2(40,-34), new Vector2(90,5), new Vector2(0,1));

            counterText = MakeText(card.transform, "Counter", font, 22, TextAnchor.UpperRight, new Color(0.6f,0.62f,0.68f,1f));
            Anchor(counterText.rectTransform, new Vector2(1f,1f), new Vector2(-36,-30), new Vector2(160,32), new Vector2(1,1));

            titleText = MakeText(card.transform, "Title", font, 40, TextAnchor.UpperLeft, AmberDim);
            titleText.fontStyle = FontStyle.Bold;
            Anchor(titleText.rectTransform, new Vector2(0f,1f), new Vector2(40,-56), new Vector2(480,110), new Vector2(0,1));
            titleText.horizontalOverflow = HorizontalWrapMode.Wrap;

            var whatLbl = MakeText(card.transform, "WhatLbl", font, 20, TextAnchor.UpperLeft, Amber);
            whatLbl.fontStyle = FontStyle.Bold; whatLbl.text = "WHAT IT'S FOR";
            Anchor(whatLbl.rectTransform, new Vector2(0f,1f), new Vector2(40,-170), new Vector2(480,28), new Vector2(0,1));

            bodyText = MakeText(card.transform, "Body", font, 26, TextAnchor.UpperLeft, Ink);
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap; bodyText.verticalOverflow = VerticalWrapMode.Truncate;
            Anchor(bodyText.rectTransform, new Vector2(0f,1f), new Vector2(40,-204), new Vector2(480,220), new Vector2(0,1));

            tagText = MakeText(card.transform, "Tag", font, 18, TextAnchor.LowerLeft, new Color(0.62f,0.64f,0.7f,1f));
            tagText.text = "Placeholder model, final art coming";
            Anchor(tagText.rectTransform, new Vector2(0f,0f), new Vector2(40,26), new Vector2(480,26), new Vector2(0,0));

            // prev / next buttons (bottom center)
            MakeButton(root.transform, font, "◀  Prev", new Vector2(0.5f,0f), new Vector2(-150,50), Prev);
            MakeButton(root.transform, font, "Next  ▶", new Vector2(0.5f,0f), new Vector2(150,50), Next);
            var hint = MakeText(root.transform, "Hint", font, 20, TextAnchor.LowerCenter, new Color(0.55f,0.57f,0.63f,1f));
            hint.text = "Use the arrow keys or the buttons to look through the gear";
            Anchor(hint.rectTransform, new Vector2(0.5f,0f), new Vector2(0,120), new Vector2(1000,30), new Vector2(0.5f,0f));
        }

        private void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        { Anchor(rt, anchor, pos, size, anchor); }
        private void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2 pivot)
        {
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        private Image MakeImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>(); img.color = color; return img;
        }

        private Text MakeText(Transform parent, string name, Font font, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = anchor; t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false; return t;
        }

        private void MakeButton(Transform parent, Font font, string label, Vector2 anchor, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(label.Replace(" ","") + "Btn"); go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>(); img.color = Color.white;
            Anchor(img.rectTransform, anchor, pos, new Vector2(220,66));
            var btn = go.AddComponent<Button>(); btn.targetGraphic = img;
            var cb = btn.colors; cb.normalColor = BtnNormal; cb.highlightedColor = BtnHi; cb.pressedColor = BtnPress;
            cb.selectedColor = BtnNormal; cb.disabledColor = BtnNormal; cb.colorMultiplier = 1f; cb.fadeDuration = 0.08f;
            btn.colors = cb; btn.onClick.AddListener(onClick);
            var t = MakeText(go.transform, "Label", font, 26, TextAnchor.MiddleCenter, Amber);
            t.fontStyle = FontStyle.Bold; t.text = label;
            var lrt = t.rectTransform; lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
        }

        public void SetItems(Item[] value) { items = value; }
    }
}
