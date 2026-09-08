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

        private MapLocationNode focused;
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
                ClearHover();
            }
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

            zoom = StartCoroutine(ZoomTo(Vector2.zero, overviewZoom, null));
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

            zoom = StartCoroutine(ZoomTo(OffsetThatCentres(node), focusZoom, () => LocationActivated?.Invoke(id)));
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
                mapRoot.localScale = Vector3.one * overviewZoom;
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
