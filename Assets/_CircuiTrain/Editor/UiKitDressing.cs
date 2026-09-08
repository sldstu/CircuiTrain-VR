using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Puts kit art onto widgets the existing builders already produce.
    ///
    /// <para>
    /// Deliberately a <i>dressing</i> layer rather than a second set of builders: the screens, their
    /// serialized references, and their layout stay exactly where <see cref="MainSceneBuilder"/> put
    /// them, and these methods only change what a graphic looks like. That is what lets the kit be
    /// applied to a scene that has already been hand-edited, without rebuilding it.
    /// </para>
    /// </summary>
    public static class UiKitDressing
    {
        /// <summary>
        /// Points an <see cref="Image"/> at a kit sprite, choosing Sliced or Simple to match how the
        /// sprite was imported. Does nothing if the sprite failed to load, leaving the flat-colour
        /// graphic the builder made — a missing sprite should degrade, not blank the screen.
        /// </summary>
        public static void Dress(Image image, Sprite sprite, bool sliced, Color? tint = null)
        {
            if (image == null || sprite == null)
            {
                return;
            }

            image.sprite = sprite;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = !sliced;

            if (tint.HasValue)
            {
                image.color = tint.Value;
            }
        }

        /// <summary>Dresses an image with a HUD-kit element, resolving its slice mode from the import table.</summary>
        public static void DressHud(Image image, string element, Color? tint = null)
        {
            Dress(image, UiKitSprites.Hud(element), UiKitSprites.IsSliced("hud", element), tint);
        }

        /// <summary>Dresses an image with a menu-kit element, resolving its slice mode from the import table.</summary>
        public static void DressMenu(Image image, string element, Color? tint = null)
        {
            Dress(image, UiKitSprites.Menu(element), UiKitSprites.IsSliced("menu", element), tint);
        }

        /// <summary>
        /// Dresses a panel built by <c>UiComponentFactory.PanelBase</c>, which draws its own flat
        /// border ring as a "Border" child.
        ///
        /// <para>
        /// Kit panel art already carries a frame, so that ring is switched off rather than left to
        /// double up along the sprite's edge. It is deactivated, not destroyed, so undressing a
        /// panel is a matter of re-enabling one child.
        /// </para>
        /// </summary>
        public static void DressPanelBase(RectTransform panel, Sprite sprite, bool sliced)
        {
            if (panel == null || sprite == null)
            {
                return;
            }

            Dress(panel.GetComponent<Image>(), sprite, sliced, Color.white);

            var border = panel.Find("Border");
            if (border != null)
            {
                border.gameObject.SetActive(false);
            }
        }

        /// <summary>Dresses a PanelBase panel with a menu-kit element.</summary>
        public static void DressMenuPanel(RectTransform panel, string element)
        {
            DressPanelBase(panel, UiKitSprites.Menu(element), UiKitSprites.IsSliced("menu", element));
        }

        /// <summary>Dresses a PanelBase panel with a HUD-kit element.</summary>
        public static void DressHudPanel(RectTransform panel, string element)
        {
            DressPanelBase(panel, UiKitSprites.Hud(element), UiKitSprites.IsSliced("hud", element));
        }

        /// <summary>
        /// Switches a button from colour-tint transitions to sprite swapping and assigns the four
        /// state sprites.
        ///
        /// <para>
        /// The kit's button art already bakes in its own state colours, so leaving the button on
        /// <see cref="Selectable.Transition.ColorTint"/> would multiply a second tint over art that
        /// is already gold or purple and muddy it.
        /// </para>
        /// </summary>
        public static void DressButton(Button button, Sprite normal, Sprite highlighted, Sprite pressed, Sprite disabled)
        {
            if (button == null || normal == null)
            {
                return;
            }

            var image = button.targetGraphic as Image;
            if (image == null)
            {
                image = button.GetComponent<Image>();
                button.targetGraphic = image;
            }

            if (image == null)
            {
                return;
            }

            image.sprite = normal;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = Color.white;

            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = highlighted != null ? highlighted : normal,
                pressedSprite = pressed != null ? pressed : normal,
                selectedSprite = highlighted != null ? highlighted : normal,
                disabledSprite = disabled != null ? disabled : normal
            };
        }

        /// <summary>
        /// The kit's square energy buttons, mapped onto Unity's four button states: idle gold,
        /// hover/pressed purple-lit, disabled greyed. <c>energy_button_inactive</c> is left for
        /// buttons that are meant to read as secondary.
        /// </summary>
        public static void DressEnergyButton(Button button)
        {
            DressButton(button,
                UiKitSprites.Hud("energy_button_primary"),
                UiKitSprites.Hud("energy_button_active"),
                UiKitSprites.Hud("energy_button_active"),
                UiKitSprites.Hud("energy_button_disabled"));
        }

        /// <summary>The same square button in its quiet state, for secondary actions.</summary>
        public static void DressEnergyButtonSecondary(Button button)
        {
            DressButton(button,
                UiKitSprites.Hud("energy_button_inactive"),
                UiKitSprites.Hud("energy_button_primary"),
                UiKitSprites.Hud("energy_button_active"),
                UiKitSprites.Hud("energy_button_disabled"));
        }

        /// <summary>
        /// Adds the kit's four corner frames to a panel, matching the locked chamfered-corner style.
        /// Purely decorative: the pieces are non-raycasting so they never eat a click meant for the
        /// panel's contents.
        /// </summary>
        public static void AddCornerFrame(RectTransform panel, float size = 34f, Color? tint = null)
        {
            if (panel == null)
            {
                return;
            }

            AddCorner(panel, "Corner_TL", "corner_frame_a", new Vector2(0f, 1f), size, tint);
            AddCorner(panel, "Corner_TR", "corner_frame_b", new Vector2(1f, 1f), size, tint);
            AddCorner(panel, "Corner_BR", "corner_frame_c", new Vector2(1f, 0f), size, tint);
            AddCorner(panel, "Corner_BL", "corner_frame_d", new Vector2(0f, 0f), size, tint);
        }

        /// <summary>A lighter corner treatment using the small markers, for cards and list rows.</summary>
        public static void AddCornerMarkers(RectTransform panel, string marker = "corner_marker_gold", float size = 18f)
        {
            if (panel == null)
            {
                return;
            }

            AddCorner(panel, "Marker_TL", marker, new Vector2(0f, 1f), size, null, 0f);
            AddCorner(panel, "Marker_TR", marker, new Vector2(1f, 1f), size, null, -90f);
            AddCorner(panel, "Marker_BR", marker, new Vector2(1f, 0f), size, null, 180f);
            AddCorner(panel, "Marker_BL", marker, new Vector2(0f, 0f), size, null, 90f);
        }

        private static void AddCorner(RectTransform panel, string name, string element, Vector2 anchor,
            float size, Color? tint, float zRotation = float.NaN)
        {
            Sprite sprite = UiKitSprites.Hud(element);
            if (sprite == null)
            {
                return;
            }

            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(panel, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(size, size);

            if (!float.IsNaN(zRotation))
            {
                rect.localRotation = Quaternion.Euler(0f, 0f, zRotation);
            }

            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;

            if (tint.HasValue)
            {
                image.color = tint.Value;
            }
        }
    }
}
