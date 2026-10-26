using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CircuiTrain.UI.Map
{
    /// <summary>
    /// Owns the mission map: the painted background, the location nodes laid over it, and the
    /// focus/activate interaction. The UI screen above it resolves state from the data providers
    /// and pushes it in — nothing in this layer touches
    /// <see cref="CircuiTrain.UI.Data.IMissionDataProvider"/>.
    ///
    /// <para>
    /// The map is a canvas layer, so pointer input arrives through uGUI: each
    /// <see cref="MapLocationNode"/> reports its own hover and click via the EventSystem and this
    /// controller decides what they mean. That routing is device-agnostic — an XR ray interactor
    /// drives it through the same GraphicRaycaster with no change here.
    /// </para>
    /// </summary>
    public class MapWorldController : MonoBehaviour
    {
        /// <summary>What the screen pushes down for one location.</summary>
        public struct NodeBinding
        {
            /// <summary>Identifier matching a node on the map.</summary>
            public string LocationId;

            /// <summary>Name shown when the node is focused.</summary>
            public string DisplayName;

            /// <summary>Lock / available / completed.</summary>
            public MapLocationNode.NodeState State;

            /// <summary>True for the location holding the learner's next module.</summary>
            public bool Recommended;

            /// <summary>The location's number on the route, shown on its plate.</summary>
            public int Number;

            /// <summary>Progress shown on the plate, such as "Start here" or "2 of 4 cleared".</summary>
            public string Status;

            /// <summary>Open, but none of its missions are built yet.</summary>
            public bool ComingSoon;
        }

        [Header("Scene")]
        [SerializeField]
        [Tooltip("The layer holding the background and the nodes. Scaled and offset to zoom the map.")]
        private RectTransform mapRoot;

        [SerializeField]
        [Tooltip("Location nodes, in route order from first to last.")]
        private MapLocationNode[] nodes;

        [Header("Focus Zoom")]
        [SerializeField]
        [Tooltip("Map scale when no location is selected.")]
        private float overviewZoom = 1f;

        [SerializeField]
        [Tooltip("Map scale at the end of a push-in toward a location.")]
        private float focusZoom = 1.35f;

        /// <summary>The part of the map the locations were laid out on: a 16:9 screen at 100% text, in map units.</summary>
        private static readonly Vector2 DesignedView = new Vector2(1920f, 1080f);

        /// <summary>
        /// The overview's scale: <see cref="overviewZoom"/>, pulled back on a screen that shows less of the map
        /// than that layout (a wide phone, bigger text), so every location stays in view as it was placed.
        /// </summary>
        private float OverviewScale
        {
            get
            {
                var view = mapRoot != null ? mapRoot.parent as RectTransform : null;
                if (view == null || view.rect.width <= 0f || view.rect.height <= 0f) return overviewZoom;
                return overviewZoom * Mathf.Min(1f, view.rect.width / DesignedView.x, view.rect.height / DesignedView.y);
            }
        }

        [SerializeField]
        [Tooltip("Seconds the zoom takes.")]
        private float zoomSeconds = 0.55f;

        [SerializeField]
        [Tooltip("Eased so it settles rather than stopping dead.")]
        private AnimationCurve zoomEase = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        /// <summary>Raised when the pointer moves onto or off an interactive node. Null means nothing focused.</summary>
        public event Action<MapLocationNode> FocusChanged;

        /// <summary>Raised after the zoom finishes on an activated location.</summary>
        public event Action<string> LocationActivated;

        /// <summary>Raised immediately when a locked location is tapped.</summary>
        public event Action<string> LockedLocationTapped;

        /// <summary>Raised when the controller's highlight moves to another location, locked ones included.</summary>
        public event Action<MapLocationNode> PadFocusChanged;

        /// <summary>The location under the controller's highlight, or null.</summary>
        public MapLocationNode PadFocused => padFocused;

        /// <summary>False while the map is zooming, a popup is open or a reveal plays.</summary>
        public bool InteractionEnabled => interactionEnabled;

        private MapLocationNode focused;
        private MapLocationNode padFocused;
        private Coroutine zoom;
        private bool interactionEnabled = true;
        private bool isSubscribed;

        private void Awake()
        {
            SubscribeToNodes();
            ResetZoom(true);
        }

        private void OnDestroy()
        {
            UnsubscribeFromNodes();
        }

        /// <summary>Applies state to every node.</summary>
        public void Bind(IReadOnlyList<NodeBinding> bindings)
        {
            if (nodes == null || bindings == null)
            {
                return;
            }

            foreach (var binding in bindings)
            {
                MapLocationNode node = FindNode(binding.LocationId);
                if (node == null)
                {
                    Debug.LogWarning($"[MapWorldController] No map node for location '{binding.LocationId}'.");
                    continue;
                }

                node.SetPlate(binding.Number, binding.Status, binding.ComingSoon);
                node.Bind(binding.LocationId, binding.DisplayName, binding.State, binding.Recommended);
            }

            // A node can lock between binds, which would strand the focus readout on it.
            if (focused != null && !focused.IsInteractive)
            {
                SetFocused(null);
            }
        }

        /// <summary>Enables map interaction and frames the whole map. Called when the map screen is shown.</summary>
        public void Activate()
        {
            gameObject.SetActive(true);

            // Nodes are wired in Awake, but Activate can arrive first if the screen is shown from
            // another component's Awake.
            SubscribeToNodes();

            interactionEnabled = true;
            ResetZoom(true);
        }

        /// <summary>Disables interaction and clears focus.</summary>
        public void Deactivate()
        {
            SetFocused(null);
            SetPadFocus(null);
            ClearHover();
            interactionEnabled = false;

            if (zoom != null)
            {
                StopCoroutine(zoom);
                zoom = null;
            }
        }

        /// <summary>Suspends hover and tap without hiding the map — used while a popup is open.</summary>
        public void SetInteractionEnabled(bool enabled)
        {
            interactionEnabled = enabled;

            if (!enabled)
            {
                SetFocused(null);
                SetPadFocus(null);
                ClearHover();
            }
        }

        // -- Controller ------------------------------------------------------------------------------

        /// <summary>
        /// Moves the controller's highlight to the nearest location in that direction, locked
        /// locations included so their names and requirements can be read. The first move starts
        /// on the location to play next.
        /// </summary>
        public void MovePadFocus(Vector2Int direction)
        {
            if (!interactionEnabled || nodes == null) return;
            if (padFocused == null)
            {
                SetPadFocus(DefaultNode());
                return;
            }

            Vector2 from = padFocused.transform.position;
            Vector2 wanted = new Vector2(direction.x, direction.y);
            MapLocationNode best = null;
            float bestScore = float.MaxValue;
            foreach (var node in nodes)
            {
                if (node == null || node == padFocused || !node.isActiveAndEnabled) continue;
                Vector2 offset = (Vector2)node.transform.position - from;
                float distance = offset.magnitude;
                if (distance < .001f) continue;
                float alignment = Vector2.Dot(offset / distance, wanted);
                if (alignment < .2f) continue;
                float score = distance * (2f - alignment);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = node;
                }
            }

            if (best == null)
            {
                // Nothing that way: step along the route instead, so every location is reachable.
                int index = Array.IndexOf(nodes, padFocused);
                int step = direction.x + direction.y > 0 ? 1 : -1;
                for (int i = index + step; i >= 0 && i < nodes.Length; i += step)
                {
                    if (nodes[i] != null && nodes[i].isActiveAndEnabled)
                    {
                        best = nodes[i];
                        break;
                    }
                }
            }

            if (best != null) SetPadFocus(best);
        }

        /// <summary>Opens the highlighted location, exactly as clicking it would.</summary>
        public void ActivatePadFocus()
        {
            if (padFocused == null)
            {
                SetPadFocus(DefaultNode());
                return;
            }

            HandleNodeClicked(padFocused);
        }

        /// <summary>Moves the highlight to a location, or clears it with null.</summary>
        public void SetPadFocus(MapLocationNode node)
        {
            if (padFocused == node) return;
            if (padFocused != null) padFocused.SetPadFocused(false);
            padFocused = node;
            if (padFocused != null) padFocused.SetPadFocused(true);
            PadFocusChanged?.Invoke(padFocused);
        }

        /// <summary>The location to play next, else the first open one, else the first.</summary>
        public MapLocationNode DefaultNode()
        {
            if (nodes == null) return null;
            foreach (var node in nodes) if (node != null && node.IsRecommended) return node;
            foreach (var node in nodes) if (node != null && node.IsInteractive) return node;
            foreach (var node in nodes) if (node != null) return node;
            return null;
        }

        /// <summary>The node for a location id, or null.</summary>
        public MapLocationNode NodeFor(string locationId) => FindNode(locationId);

        /// <summary>
        /// Pushes the camera in on a location without opening it, for reveals. Calls
        /// <paramref name="arrived"/> when the move ends.
        /// </summary>
        public void FrameNode(MapLocationNode node, float scale, float seconds, Action arrived, float clearTop = .30f, float clearBottom = .12f)
        {
            if (mapRoot == null || node == null)
            {
                arrived?.Invoke();
                return;
            }

            if (zoom != null) StopCoroutine(zoom);
            // The reveal's bars and banner take the top and bottom: the whole building fits between them.
            var offset = Framing(node, ref scale, clearTop, clearBottom);
            float previous = zoomSeconds;
            zoomSeconds = seconds;
            zoom = StartCoroutine(ZoomTo(offset, scale, () => { zoomSeconds = previous; arrived?.Invoke(); }));
        }

        /// <summary>
        /// Drops the hover look on every node. A node covered by a popup or hidden with the screen
        /// never receives its own pointer-exit, so it would otherwise stay lit.
        /// </summary>
        private void ClearHover()
        {
            if (nodes == null)
            {
                return;
            }

            foreach (var node in nodes)
            {
                if (node != null)
                {
                    node.SetHovered(false);
                }
            }
        }

        /// <summary>Pulls the map back out to the overview framing.</summary>
        public void ReturnToOverview()
        {
            if (mapRoot == null)
            {
                return;
            }

            if (zoom != null)
            {
                StopCoroutine(zoom);
            }

            zoom = StartCoroutine(ZoomTo(Vector2.zero, OverviewScale, null));
        }

        /// <summary>Assigns ids up front so <see cref="FindNode"/> can match before the first bind.</summary>
        public void SeedIds(IReadOnlyList<string> orderedLocationIds)
        {
            if (nodes == null || orderedLocationIds == null)
            {
                return;
            }

            for (int i = 0; i < nodes.Length && i < orderedLocationIds.Count; i++)
            {
                if (nodes[i] != null)
                {
                    nodes[i].SetIdentity(orderedLocationIds[i], nodes[i].DisplayName);
                }
            }
        }

        // -- Pointer routing -------------------------------------------------------------------------

        private void HandleNodeEntered(MapLocationNode node)
        {
            if (!interactionEnabled)
            {
                return;
            }

            SetFocused(node != null && node.IsInteractive ? node : null);

            // The pointer took over: the controller's highlight follows it.
            if (node != null && padFocused != null && padFocused != node) SetPadFocus(null);
        }

        private void HandleNodeExited(MapLocationNode node)
        {
            if (!interactionEnabled)
            {
                return;
            }

            if (focused == node)
            {
                SetFocused(null);
            }
        }

        private void HandleNodeClicked(MapLocationNode node)
        {
            if (!interactionEnabled || node == null)
            {
                return;
            }

            if (!node.IsInteractive)
            {
                // Refused, not ignored: shake the location and let the screen explain why. The one
                // thing that must not happen is navigating into the mission.
                node.PlayLockedFeedback();
                LockedLocationTapped?.Invoke(node.LocationId);
                return;
            }

            Activate(node);
        }

        /// <summary>Zooms toward the node, then reports the activation so the screen can open its panel.</summary>
        private void Activate(MapLocationNode node)
        {
            if (zoom != null)
            {
                StopCoroutine(zoom);
            }

            interactionEnabled = false;
            string id = node.LocationId;

            // Clear of the title bar at the top; a tall building gets less zoom rather than losing its roof.
            float scale = focusZoom;
            var offset = Framing(node, ref scale, .13f, .05f);
            zoom = StartCoroutine(ZoomTo(offset, scale, () => LocationActivated?.Invoke(id)));
        }

        /// <summary>
        /// The map offset and zoom that show <paramref name="node"/>'s whole building, with its pin above and
        /// its name plate below, inside the part of the screen left between <paramref name="clearTop"/> and
        /// <paramref name="clearBottom"/> (fractions of the view's height kept free), zoomed in no further
        /// than <paramref name="scale"/>. A building too tall for that zoom gets less of it instead.
        /// </summary>
        private Vector2 Framing(MapLocationNode node, ref float scale, float clearTop, float clearBottom)
        {
            var view = mapRoot != null ? mapRoot.parent as RectTransform : null;
            if (node == null || node.Marker == null || view == null) return OffsetThatCentres(node) / focusZoom * scale;
            // In the map's own (unzoomed) units: the pin and plate are on the map, so they zoom with it.
            var art = node.Marker.VisibleRectIn(mapRoot);
            float above = MapNodeMarker.PinRoom, below = MapNodeMarker.PlateRoom;
            float height = view.rect.height * (1f - clearTop - clearBottom);
            float fit = Mathf.Min(height / Mathf.Max(1f, art.height + above + below), view.rect.width * .8f / Mathf.Max(1f, art.width));
            scale = Mathf.Max(OverviewScale, Mathf.Min(scale, fit));
            // The middle of the free band, from the view's centre, and the middle of building, pin and plate together.
            float middle = (clearBottom - clearTop) * .5f * view.rect.height;
            float stack = art.center.y + (above - below) * .5f;
            return new Vector2(-art.center.x * scale, middle - stack * scale);
        }

        /// <summary>
        /// The map offset that brings <paramref name="node"/> to the centre of the screen at
        /// <see cref="focusZoom"/>. Derived from the node's live position rather than its authored
        /// anchor, so it stays correct whatever the canvas scaler resolves to.
        /// </summary>
        private Vector2 OffsetThatCentres(MapLocationNode node)
        {
            if (mapRoot == null || node == null)
            {
                return Vector2.zero;
            }

            // InverseTransformPoint divides out mapRoot's current scale, so this is the node's
            // position on an unzoomed map. Scaling that by the target zoom gives where it would
            // land, and negating it is what cancels the node back to centre.
            Vector3 local = mapRoot.InverseTransformPoint(node.transform.position);
            return new Vector2(-local.x, -local.y) * focusZoom;
        }

        private IEnumerator ZoomTo(Vector2 offset, float scale, Action onArrived)
        {
            if (mapRoot == null)
            {
                onArrived?.Invoke();
                yield break;
            }

            Vector2 fromOffset = mapRoot.anchoredPosition;
            float fromScale = mapRoot.localScale.x;
            float elapsed = 0f;

            while (elapsed < zoomSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = zoomEase.Evaluate(Mathf.Clamp01(elapsed / zoomSeconds));

                mapRoot.anchoredPosition = Vector2.Lerp(fromOffset, offset, t);
                mapRoot.localScale = Vector3.one * Mathf.Lerp(fromScale, scale, t);

                yield return null;
            }

            mapRoot.anchoredPosition = offset;
            mapRoot.localScale = Vector3.one * scale;

            zoom = null;
            onArrived?.Invoke();
        }

        private void ResetZoom(bool immediate)
        {
            if (mapRoot == null)
            {
                return;
            }

            if (immediate)
            {
                if (zoom != null)
                {
                    StopCoroutine(zoom);
                    zoom = null;
                }

                mapRoot.anchoredPosition = Vector2.zero;
                mapRoot.localScale = Vector3.one * OverviewScale;
                return;
            }

            ReturnToOverview();
        }

        private void SetFocused(MapLocationNode node)
        {
            if (focused == node)
            {
                return;
            }

            // Only the readout is tracked here. The hover look is the node's own business, so that
            // locked locations can light up without being reported as focusable.
            focused = node;

            FocusChanged?.Invoke(focused);
        }

        private MapLocationNode FindNode(string locationId)
        {
            foreach (var node in nodes)
            {
                if (node != null && node.LocationId == locationId)
                {
                    return node;
                }
            }

            return null;
        }

        private void SubscribeToNodes()
        {
            if (isSubscribed || nodes == null)
            {
                return;
            }

            foreach (var node in nodes)
            {
                if (node == null)
                {
                    continue;
                }

                node.PointerEntered += HandleNodeEntered;
                node.PointerExited += HandleNodeExited;
                node.Clicked += HandleNodeClicked;
            }

            isSubscribed = true;
        }

        private void UnsubscribeFromNodes()
        {
            if (!isSubscribed || nodes == null)
            {
                return;
            }

            foreach (var node in nodes)
            {
                if (node == null)
                {
                    continue;
                }

                node.PointerEntered -= HandleNodeEntered;
                node.PointerExited -= HandleNodeExited;
                node.Clicked -= HandleNodeClicked;
            }

            isSubscribed = false;
        }
    }
}
