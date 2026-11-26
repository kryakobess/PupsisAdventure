using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Serialization;

namespace PupsGame
{
    [RequireComponent(typeof(PixelPerfectCamera))]
    public sealed class TopDownCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [FormerlySerializedAs("apartment")]
        [SerializeField] private SpriteRenderer playArea;
        [SerializeField] private BoxCollider2D apartmentNorthWall;
        [SerializeField] private BoxCollider2D balconyNorthWall;
        [SerializeField] private SpriteRenderer balconyStreet;
        [SerializeField] private float verticalOffset = 0.65f;

        private PixelPerfectCamera pixelCamera;
        private int normalPixelsPerUnit;
        private Vector2 shakeOffset;
        private Vector3 panOrigin;
        private float panWeight = 1f;

        private void Awake()
        {
            pixelCamera = GetComponent<PixelPerfectCamera>();
            normalPixelsPerUnit = pixelCamera.assetsPPU;
            Follow();
        }

        public void SetFocusZoom(float progress)
        {
            pixelCamera.assetsPPU = Mathf.RoundToInt(Mathf.Lerp(normalPixelsPerUnit, normalPixelsPerUnit * 1.8f, progress));
        }

        internal void SetTarget(Transform newTarget)
        {
            target = newTarget;
            panWeight = 1f;
        }

        internal IEnumerator PanTo(Transform from, Transform to, float seconds)
        {
            panOrigin = from.position;
            target = to;
            for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
            {
                panWeight = Mathf.SmoothStep(0f, 1f, elapsed / seconds);
                yield return null;
            }
            panWeight = 1f;
        }

        internal void SetShakeOffset(Vector2 offset) => shakeOffset = offset;

        internal void SetPlayArea(SpriteRenderer area)
        {
            playArea = area;
            Follow();
        }

        private void LateUpdate()
        {
            Follow();
        }

        private void Follow()
        {
            if (target == null || playArea == null)
                return;

            Bounds bounds = playArea.bounds;
            // The Windowbox crop uses the reference resolution as the visible frame.
            float halfWidth = pixelCamera.refResolutionX / (2f * pixelCamera.assetsPPU);
            float halfHeight = pixelCamera.refResolutionY / (2f * pixelCamera.assetsPPU);
            float indoorNorthEdge = apartmentNorthWall != null ? apartmentNorthWall.bounds.max.y : bounds.max.y;
            float northEdge = GetNorthEdge(indoorNorthEdge);
            if (balconyStreet != null)
                balconyStreet.enabled = northEdge > indoorNorthEdge;

            Vector3 focus = Vector3.Lerp(panOrigin, target.position, panWeight);
            transform.position = new Vector3(
                ClampAxis(focus.x, bounds.min.x, bounds.max.x, halfWidth) + shakeOffset.x,
                ClampAxis(focus.y + verticalOffset, bounds.min.y, northEdge, halfHeight) + shakeOffset.y,
                transform.position.z);
        }

        private float GetNorthEdge(float indoorNorthEdge)
        {
            if (balconyNorthWall == null)
                return indoorNorthEdge;

            Bounds wall = balconyNorthWall.bounds;
            if (target.position.x < wall.min.x || target.position.x > wall.max.x)
                return indoorNorthEdge;

            float scale = Mathf.Abs(balconyNorthWall.transform.lossyScale.y);
            float entranceY = wall.max.y - 1.5f * scale;
            float progress = Mathf.InverseLerp(entranceY, entranceY + 0.5f * scale, target.position.y);
            return Mathf.SmoothStep(indoorNorthEdge, wall.max.y + 2f * scale, progress);
        }

        private static float ClampAxis(float position, float min, float max, float halfExtent)
        {
            if (max - min <= 2f * halfExtent)
                return (min + max) * 0.5f;

            return Mathf.Clamp(position, min + halfExtent, max - halfExtent);
        }
    }
}
