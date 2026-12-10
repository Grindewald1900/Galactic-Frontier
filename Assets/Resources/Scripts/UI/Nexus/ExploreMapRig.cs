using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Assets.Resources.Scripts.Economy.Domain;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// Google Maps-style smooth zoom/pan. Zooming out of a sector crosses into the universe map;
    /// returning to a sector requires Enter Sector, not zoom-in.
    /// </summary>
    internal sealed class ExploreMapRig : MonoBehaviour,
        IScrollHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public const float MinZoom = 0.35f;
        public const float MaxZoom = 3.4f;
        public const float LodUniverse = 0.82f;
        public const float SectorEnterZoom = 1.35f;
        public const float ZoomStep = 1.22f;
        public const string HostName = "ExploreMapHost";

        public ExploreScreen Screen;
        public RectTransform Viewport;
        public RectTransform Content;
        public TextMeshProUGUI ZoomLabel;

        public float Zoom = 1.15f;
        public float TargetZoom = 1.15f;
        public Vector2 Pan;
        public Vector2 TargetPan;

        /// <summary>Once the universe layer is shown, stay there until <see cref="OpenSectorView"/>.</summary>
        public bool UniverseLocked { get; private set; }

        private bool lastUniverse;
        private bool lodReady;
        // Pan bounds + flick inertia (Page a3e0a58f item 5, P0). Bounds come from StarMapViewRules.
        private Vector2 panVelocity;
        private bool dragging;
        private float lastDragTime;

        public bool IsUniverseLod => UniverseLocked || Zoom <= LodUniverse;

        public void Snap(float zoom, Vector2 pan)
        {
            Zoom = TargetZoom = Mathf.Clamp(zoom, MinZoom, MaxZoom);
            Pan = TargetPan = pan;
            Apply();
        }

        public void OpenSectorView(float zoom, Vector2 pan)
        {
            UniverseLocked = false;
            lastUniverse = false;
            lodReady = true;
            Snap(Mathf.Max(zoom, LodUniverse + 0.08f), pan);
        }

        public void NudgeZoom(float factor, Vector2 cursorInViewport)
        {
            float old = Mathf.Max(0.01f, TargetZoom);
            float next = Mathf.Clamp(old * factor, MinZoom, MaxZoom);
            TargetPan = cursorInViewport - (cursorInViewport - TargetPan) * (next / old);
            TargetZoom = next;
        }

        public void NudgeZoomCentered(float factor)
        {
            Vector2 center = Viewport == null
                ? Vector2.zero
                : new Vector2(Viewport.rect.width * 0.5f, Viewport.rect.height * 0.5f);
            NudgeZoom(factor, center);
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (eventData == null || Viewport == null) return;
            float wheel = eventData.scrollDelta.y;
            if (Mathf.Abs(wheel) < 0.01f) return;
            if (!ScreenToViewport(eventData, out var cursor))
                cursor = new Vector2(Viewport.rect.width * 0.5f, Viewport.rect.height * 0.5f);
            NudgeZoom(wheel > 0f ? ZoomStep : 1f / ZoomStep, cursor);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            dragging = true;
            panVelocity = Vector2.zero;
            lastDragTime = Time.unscaledTime;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData == null) return;
            float scale = Mathf.Max(0.01f, transform.lossyScale.x);
            var delta = new Vector2(eventData.delta.x, -eventData.delta.y) / scale;
            TargetPan += delta;
            float now = Time.unscaledTime;
            float dragDt = Mathf.Max(0.004f, now - lastDragTime);
            lastDragTime = now;
            panVelocity = Vector2.Lerp(panVelocity, delta / dragDt, 0.5f);
            ClampTarget(allowOverscroll: true);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            dragging = false;
            if (panVelocity.magnitude < StarMapViewRules.MinInertiaSpeed)
                panVelocity = Vector2.zero;
        }

        /// <summary>Reset to the default sector view (zoom 1.15, content origin).</summary>
        public void ResetView()
        {
            panVelocity = Vector2.zero;
            UniverseLocked = false;
            lastUniverse = false;
            TargetZoom = 1.15f;
            TargetPan = Vector2.zero;
            ClampTarget(allowOverscroll: false);
        }

        // TODO(star map P2): per-sector content roots + animated sector switcher (multi-sector data hooks live in
        // UniverseMapCatalog / GridService today; the universe-layer entry below is the P1 switcher entry point).
        // TODO(star map P3): route preview, fog reveal animation, minimap.
        /// <summary>Universe-layer entry point: zoom out below the LOD threshold.</summary>
        public void ShowUniverseView()
        {
            panVelocity = Vector2.zero;
            TargetZoom = Mathf.Min(TargetZoom, LodUniverse - 0.1f);
            TargetPan = Vector2.zero;
        }

        private void ClampTarget(bool allowOverscroll)
        {
            if (Viewport == null || Content == null) return;
            var vp = Viewport.rect.size;
            var size = Content.sizeDelta * TargetZoom;
            TargetPan = new Vector2(
                StarMapViewRules.ClampPan(TargetPan.x, vp.x, size.x, allowOverscroll),
                StarMapViewRules.ClampPan(TargetPan.y, vp.y, size.y, allowOverscroll));
        }

        private Vector2 RestingPan()
        {
            if (Viewport == null || Content == null) return TargetPan;
            var vp = Viewport.rect.size;
            var size = Content.sizeDelta * TargetZoom;
            return new Vector2(
                StarMapViewRules.RestingPan(TargetPan.x, vp.x, size.x),
                StarMapViewRules.RestingPan(TargetPan.y, vp.y, size.y));
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            float k = 1f - Mathf.Exp(-13f * dt);
            if (!dragging)
            {
                if (panVelocity.sqrMagnitude > 1f)
                {
                    TargetPan += panVelocity * dt;
                    panVelocity = new Vector2(
                        StarMapViewRules.DecayVelocity(panVelocity.x, dt),
                        StarMapViewRules.DecayVelocity(panVelocity.y, dt));
                }
                else
                {
                    panVelocity = Vector2.zero;
                }
                ClampTarget(allowOverscroll: true);
                var rest = RestingPan();
                if (panVelocity == Vector2.zero && (rest - TargetPan).sqrMagnitude > 0.01f)
                {
                    TargetPan = new Vector2(
                        StarMapViewRules.SnapBack(TargetPan.x, rest.x, dt),
                        StarMapViewRules.SnapBack(TargetPan.y, rest.y, dt));
                }
            }
            bool wasUniverse = IsUniverseLod;
            Zoom = Mathf.Lerp(Zoom, TargetZoom, k);
            Pan = Vector2.Lerp(Pan, TargetPan, k);
            if (Mathf.Abs(Zoom - TargetZoom) < 0.001f)
                Zoom = TargetZoom;
            Apply();

            if (!UniverseLocked && Zoom <= LodUniverse)
                UniverseLocked = true;

            bool universe = IsUniverseLod;
            if (!lodReady)
            {
                lastUniverse = universe;
                lodReady = true;
            }
            else if (universe != lastUniverse)
            {
                lastUniverse = universe;
                Screen?.OnMapLodChanged(universe);
            }

            if (ZoomLabel != null)
                ZoomLabel.text = UiText.ExploreZoomScale(Zoom, universe);
        }

        private void Apply()
        {
            if (Content == null) return;
            Content.localScale = new Vector3(Zoom, Zoom, 1f);
            Content.anchoredPosition = new Vector2(Pan.x, -Pan.y);
        }

        private bool ScreenToViewport(PointerEventData eventData, out Vector2 cursor)
        {
            cursor = Vector2.zero;
            if (Viewport == null) return false;
            Camera cam = eventData.pressEventCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    Viewport, eventData.position, cam, out var local))
                return false;
            // Viewport uses top-left pivot: local.y is negative downward.
            cursor = new Vector2(local.x, -local.y);
            return true;
        }
    }
}
