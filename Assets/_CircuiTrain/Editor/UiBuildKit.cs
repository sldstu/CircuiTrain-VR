using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Shared uGUI construction helpers for the editor-side scene builders, plus the project's UI
    /// palette in one place.
    ///
    /// <para>
    /// Extracted so <see cref="MainSceneBuilder"/> can grow to six screens without each one
    /// re-declaring the same widget scaffolding.
    /// </para>
    /// </summary>
    public static class UiBuildKit
    {
        // -- Palette -------------------------------------------------------------------------------
        // Carried over from the original menu scenes, so the palette stayed consistent.

        /// <summary>Page ground — dark navy.</summary>
        public static readonly Color Background = new Color32(0x07, 0x08, 0x16, 0xFF);

        /// <summary>Brand violet, used for accents and button press states.</summary>
        public static readonly Color Accent = new Color32(0x7B, 0x2F, 0xBE, 0xFF);

        /// <summary>Primary text.</summary>
        public static readonly Color Title = Color.white;

        /// <summary>Secondary text.</summary>
        public static readonly Color Subtitle = new Color32(0xA3, 0xA6, 0xC2, 0xFF);

        /// <summary>Button resting fill. Named ButtonFill, not Button, so it does not shadow <see cref="UnityEngine.UI.Button"/> inside this class.</summary>
        public static readonly Color ButtonFill = new Color32(0x15, 0x17, 0x2B, 0xFF);

        /// <summary>Raised panel fill.</summary>
        public static readonly Color Panel = new Color32(0x10, 0x11, 0x26, 0xFF);

        /// <summary>Empty track behind a progress bar fill.</summary>
        public static readonly Color Track = new Color32(0x23, 0x25, 0x3F, 0xFF);

        /// <summary>Amber, used only to mark placeholder art so it reads as unfinished at a glance.</summary>
        public static readonly Color Placeholder = new Color32(0xF2, 0xC3, 0x3D, 0xFF);

        /// <summary>Competent / safe state.</summary>
        public static readonly Color Safe = new Color32(0x4E, 0xD8, 0x8A, 0xFF);

        /// <summary>Major-severity / caution state.</summary>
        public static readonly Color Caution = new Color32(0xF2, 0xC3, 0x3D, 0xFF);

        /// <summary>Critical / hazardous / failed state.</summary>
        public static readonly Color Critical = new Color32(0xFF, 0x6B, 0x76, 0xFF);

        /// <summary>Disabled or locked state.</summary>
        public static readonly Color Muted = new Color32(0x4A, 0x4C, 0x66, 0xFF);

        // -- Rect helpers --------------------------------------------------------------------------

        /// <summary>Stretches a rect to fill its parent with no inset.</summary>
        public static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>Applies a full anchor/pivot/position/size configuration to a rect.</summary>
        public static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
        }

        // -- Scene scaffolding ---------------------------------------------------------------------

        /// <summary>Creates the main camera, clearing to the project's background colour.</summary>
        public static Camera CreateMainCamera()
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };

            var camera = go.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Background;
            return camera;
        }

        /// <summary>
        /// Creates the EventSystem using <see cref="InputSystemUIInputModule"/> — not the legacy
        /// StandaloneInputModule, since this project's Active Input Handling is "Input System
        /// Package (New)" only.
        /// </summary>
        public static EventSystem CreateEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            return go.GetComponent<EventSystem>();
        }

        /// <summary>Creates a 1920x1080 screen-space overlay canvas that scales with screen size.</summary>
        public static Canvas CreateCanvasRoot()
        {
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            return canvas;
        }

        /// <summary>
        /// Creates a full-screen screen root with a <see cref="CanvasGroup"/>, hidden by default.
        /// ScreenFlowController shows the initial screen at runtime.
        /// </summary>
        public static GameObject CreateScreenRoot(Transform canvas, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(canvas, false);
            StretchFull(go.GetComponent<RectTransform>());

            var group = go.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            return go;
        }

        /// <summary>Creates the black cross-fade overlay. Must be the last child of the canvas so it draws on top.</summary>
        public static CanvasGroup CreateFadeOverlay(Transform canvas)
        {
            var go = new GameObject("Overlay_Fade", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            go.transform.SetParent(canvas, false);
            StretchFull(go.GetComponent<RectTransform>());

            go.GetComponent<Image>().color = Color.black;

            var group = go.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            return group;
        }

        // -- Graphics ------------------------------------------------------------------------------

        /// <summary>A solid-colour image stretched to fill its parent.</summary>
        public static Image CreateStretchedImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            StretchFull(go.GetComponent<RectTransform>());

            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        /// <summary>A solid-colour panel anchored to a single point.</summary>
        public static Image CreatePanel(Transform parent, string name, Color color, Vector2 anchor, Vector2 anchoredPosition, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            SetRect(go.GetComponent<RectTransform>(), anchor, anchor, anchor, anchoredPosition, size);

            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        /// <summary>A solid-colour image with full anchor control.</summary>
        public static Image CreateImage(Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta);

            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        /// <summary>A full-screen background from a sprite asset, falling back to a flat colour if it cannot be loaded.</summary>
        public static Image CreateBackgroundSprite(Transform parent, string name, string assetPath)
        {
            var image = CreateStretchedImage(parent, name, Color.white);

            var sprite = LoadSprite(assetPath);
            if (sprite == null)
            {
                image.color = Background;
                return image;
            }

            image.sprite = sprite;
            return image;
        }

        /// <summary>
        /// An anchored sprite image. If the sprite cannot be loaded, builds a marked placeholder box
        /// in its place and returns null.
        /// </summary>
        public static Image CreateSpriteAt(Transform parent, string name, string assetPath, Vector2 anchor, Vector2 anchoredPosition, Vector2 size)
        {
            var sprite = LoadSprite(assetPath);
            if (sprite == null)
            {
                CreatePlaceholderBox(parent, name + "_Placeholder", name, anchor, anchoredPosition, size);
                return null;
            }

            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            SetRect(go.GetComponent<RectTransform>(), anchor, anchor, anchor, anchoredPosition, size);

            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            return image;
        }

        /// <summary>Text using the project's legacy runtime font, matching the existing menus.</summary>
        public static Text CreateText(Transform parent, string name, string content, int fontSize, Color color, FontStyle style, TextAnchor alignment,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta);

            var text = go.GetComponent<Text>();
            text.text = content;
            text.font = GetDefaultFont();
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            return text;
        }

        /// <summary>Text filling its parent, for labels inside buttons and pills.</summary>
        public static Text CreateFilledText(Transform parent, string name, string content, int fontSize, Color color, FontStyle style)
        {
            return CreateText(parent, name, content, fontSize, color, style, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        }

        // -- Interactive ---------------------------------------------------------------------------

        /// <summary>
        /// A button whose visible colour comes entirely from its <see cref="ColorBlock"/> (the Image
        /// stays white) so the violet hover/press tints read correctly against the dark navy normal
        /// state — multiplying a near-black Image.color by an accent tint would just stay near-black.
        /// </summary>
        public static Button CreateButton(Transform parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta);

            ApplyButtonVisuals(go, label, 26);
            return go.GetComponent<Button>();
        }

        /// <summary>A button sized by a parent layout group rather than by anchors.</summary>
        public static Button CreateLayoutButton(Transform parent, string name, string label, float preferredWidth, float preferredHeight)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);

            var element = go.GetComponent<LayoutElement>();
            element.preferredWidth = preferredWidth;
            element.preferredHeight = preferredHeight;
            element.flexibleHeight = 0f;

            ApplyButtonVisuals(go, label, 26);
            return go.GetComponent<Button>();
        }

        /// <summary>Applies the project's button colour block and adds a centred label.</summary>
        public static void ApplyButtonVisuals(GameObject go, string label, int fontSize)
        {
            var image = go.GetComponent<Image>();
            image.color = Color.white;

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;

            var colors = button.colors;
            colors.normalColor = ButtonFill;
            colors.highlightedColor = Color.Lerp(ButtonFill, Accent, 0.85f);
            colors.pressedColor = Accent;
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = Color.Lerp(ButtonFill, Color.black, 0.5f);
            button.colors = colors;

            if (!string.IsNullOrEmpty(label))
            {
                CreateFilledText(go.transform, "Label", label, fontSize, Title, FontStyle.Bold);
            }
        }

        /// <summary>A non-interactive 0-1 fill bar built from a <see cref="Slider"/>.</summary>
        public static Slider CreateProgressBar(Transform parent, string name, Color fillColor,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta);

            CreateStretchedImage(go.transform, "Background", Track);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            StretchFull(fillArea.GetComponent<RectTransform>());

            var fill = CreateStretchedImage(fillArea.transform, "Fill", fillColor);

            var slider = go.GetComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.interactable = false;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;
            slider.fillRect = fill.rectTransform;
            slider.targetGraphic = fill;
            slider.value = 0f;

            return slider;
        }

        // -- Containers ----------------------------------------------------------------------------

        /// <summary>
        /// A vertically-scrolling view whose content grows with its children. Returns the
        /// <see cref="ScrollRect"/>; <paramref name="content"/> receives the transform that rows
        /// should be parented to.
        /// </summary>
        public static ScrollRect CreateScrollView(Transform parent, string name, float rowSpacing,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta,
            out RectTransform content)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(ScrollRect));
            go.transform.SetParent(parent, false);
            SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta);

            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewportGo.transform.SetParent(go.transform, false);
            StretchFull(viewportGo.GetComponent<RectTransform>());

            // The mask needs a graphic to define its area, but it should not be visible itself.
            viewportGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
            viewportGo.GetComponent<Mask>().showMaskGraphic = false;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(viewportGo.transform, false);

            content = contentGo.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 0f);

            var layout = contentGo.GetComponent<VerticalLayoutGroup>();
            layout.spacing = rowSpacing;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = go.GetComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewportGo.GetComponent<RectTransform>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            return scroll;
        }

        /// <summary>A plain vertical list container that grows with its children — no scrolling.</summary>
        public static RectTransform CreateVerticalList(Transform parent, string name, float spacing,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup));
            go.transform.SetParent(parent, false);
            SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta);

            var layout = go.GetComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            return go.GetComponent<RectTransform>();
        }

        // -- Placeholders --------------------------------------------------------------------------

        /// <summary>Outlines a graphic in amber so it reads as placeholder art at a glance.</summary>
        public static void AddPlaceholderOutline(Graphic graphic)
        {
            var outline = graphic.gameObject.AddComponent<Outline>();
            outline.effectColor = Placeholder;
            outline.effectDistance = new Vector2(2f, -2f);
        }

        /// <summary>A labelled placeholder box standing in for art that does not exist yet.</summary>
        public static Image CreatePlaceholderBox(Transform parent, string name, string label, Vector2 anchor, Vector2 anchoredPosition, Vector2 size)
        {
            var box = CreatePanel(parent, name, ButtonFill, anchor, anchoredPosition, size);
            AddPlaceholderOutline(box);

            CreateFilledText(box.transform, "PlaceholderLabel", $"PLACEHOLDER\n{label}", 16, Placeholder, FontStyle.Bold);
            return box;
        }

        /// <summary>A placeholder box with full anchor control, for cells inside layout groups.</summary>
        public static Image CreatePlaceholderRect(Transform parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            var box = CreateImage(parent, name, ButtonFill, anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta);
            AddPlaceholderOutline(box);

            CreateFilledText(box.transform, "PlaceholderLabel", label, 14, Placeholder, FontStyle.Bold);
            return box;
        }

        // -- Assets --------------------------------------------------------------------------------

        /// <summary>The legacy runtime font the existing menus use.</summary>
        public static Font GetDefaultFont()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font != null ? font : Font.CreateDynamicFontFromOSFont("Arial", 16);
        }

        /// <summary>
        /// Loads a sprite, first making sure the source texture is imported as one. Some of the art
        /// under Assets/Art was imported as a plain texture, which cannot be assigned to a UI
        /// <see cref="Image"/>. Conversion is non-destructive and reversible from the Inspector.
        /// </summary>
        public static Sprite LoadSprite(string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath) == null)
            {
                Debug.LogWarning($"[UiBuildKit] Art asset '{assetPath}' not found — a placeholder will be used instead.");
                return null;
            }

            EnsureSpriteImport(assetPath);

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite == null)
            {
                Debug.LogWarning($"[UiBuildKit] '{assetPath}' could not be loaded as a Sprite — a placeholder will be used instead.");
            }

            return sprite;
        }

        /// <summary>Converts a texture to Sprite/Single import mode if it is not already.</summary>
        public static void EnsureSpriteImport(string assetPath)
        {
            if (!(AssetImporter.GetAtPath(assetPath) is TextureImporter importer))
            {
                return;
            }

            if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            Debug.Log($"[UiBuildKit] Converted '{assetPath}' to a Sprite so it can be used on a UI Image.");
        }

        /// <summary>Creates a project folder if it does not already exist, including parents.</summary>
        public static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string[] parts = folderPath.Split('/');
            string current = parts[0];

            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }

        // -- Serialized-field wiring -----------------------------------------------------------------
        // Screen references are private [SerializeField] fields, so the builders assign them through
        // SerializedObject rather than widening their access purely for the builder's benefit.

        /// <summary>
        /// Every object reference written during the current <see cref="Configure"/> call, so the
        /// values can be read back afterwards and verified. A serialized write that silently fails
        /// to persist is otherwise invisible until something reports the field as unassigned much
        /// later, with no trace of where it was lost.
        /// </summary>
        private static List<KeyValuePair<string, Object>> pendingRefs;

        /// <summary>Opens a SerializedObject, applies the given edits, writes them back, and verifies they stuck.</summary>
        public static void Configure(Object target, Action<SerializedObject> configure)
        {
            var so = new SerializedObject(target);

            var previous = pendingRefs;
            pendingRefs = new List<KeyValuePair<string, Object>>();

            configure(so);
            so.ApplyModifiedPropertiesWithoutUndo();

            VerifyRefs(target, pendingRefs);
            pendingRefs = previous;
        }

        /// <summary>Re-reads the target and reports any reference that did not survive the write.</summary>
        private static void VerifyRefs(Object target, List<KeyValuePair<string, Object>> written)
        {
            if (written == null || written.Count == 0)
            {
                return;
            }

            var verify = new SerializedObject(target);

            foreach (var entry in written)
            {
                if (entry.Value == null)
                {
                    continue;
                }

                var property = verify.FindProperty(entry.Key);
                if (property == null || property.objectReferenceValue == entry.Value)
                {
                    continue;
                }

                string got = property.objectReferenceValue == null ? "null" : property.objectReferenceValue.name;
                bool isAsset = AssetDatabase.Contains(entry.Value);

                Debug.LogError(
                    $"[UiBuildKit] '{target.GetType().Name}.{entry.Key}' did not persist. " +
                    $"Expected '{entry.Value.name}' ({entry.Value.GetType().Name}, " +
                    $"{(isAsset ? "asset: " + AssetDatabase.GetAssetPath(entry.Value) : "scene object")}), got {got}.");
            }
        }

        /// <summary>Assigns an object reference field.</summary>
        public static void SetRef(SerializedObject so, string propertyName, Object value)
        {
            var property = Find(so, propertyName);
            if (property == null)
            {
                return;
            }

            if (value != null && !property.propertyType.Equals(SerializedPropertyType.ObjectReference))
            {
                Debug.LogError($"[UiBuildKit] '{so.targetObject.GetType().Name}.{propertyName}' is a " +
                               $"{property.propertyType}, not an object reference — cannot assign '{value.name}'.");
                return;
            }

            property.objectReferenceValue = value;
            pendingRefs?.Add(new KeyValuePair<string, Object>(propertyName, value));
        }

        /// <summary>Assigns an enum field by its index.</summary>
        public static void SetEnum(SerializedObject so, string propertyName, int value)
        {
            var property = Find(so, propertyName);
            if (property != null)
            {
                property.enumValueIndex = value;
            }
        }

        /// <summary>Assigns a float field.</summary>
        public static void SetFloat(SerializedObject so, string propertyName, float value)
        {
            var property = Find(so, propertyName);
            if (property != null)
            {
                property.floatValue = value;
            }
        }

        /// <summary>Assigns a bool field.</summary>
        public static void SetBool(SerializedObject so, string propertyName, bool value)
        {
            var property = Find(so, propertyName);
            if (property != null)
            {
                property.boolValue = value;
            }
        }

        /// <summary>Assigns a Color field.</summary>
        public static void SetColor(SerializedObject so, string propertyName, Color value)
        {
            var property = Find(so, propertyName);
            if (property != null)
            {
                property.colorValue = value;
            }
        }

        /// <summary>Assigns an int field.</summary>
        public static void SetInt(SerializedObject so, string propertyName, int value)
        {
            var property = Find(so, propertyName);
            if (property != null)
            {
                property.intValue = value;
            }
        }

        /// <summary>Fills an array or list field of object references.</summary>
        public static void SetObjectList<T>(SerializedObject so, string propertyName, IList<T> values) where T : Object
        {
            var property = Find(so, propertyName);
            if (property == null)
            {
                return;
            }

            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static SerializedProperty Find(SerializedObject so, string propertyName)
        {
            var property = so.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogError($"[UiBuildKit] '{so.targetObject.GetType().Name}' has no serialized field '{propertyName}'. " +
                               "The field was probably renamed — the builder needs updating.");
            }

            return property;
        }
    }
}
