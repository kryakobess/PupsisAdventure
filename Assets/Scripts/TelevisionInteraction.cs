using UnityEngine;

namespace PupsGame
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class TelevisionInteraction : ApartmentInteractable
    {
        [SerializeField] private Texture2D episodeFrames;
        [SerializeField, Min(0.1f)] private float frameSeconds = 0.9f;

        private readonly Vector2[] uv = new Vector2[4];
        private Mesh screen;
        private MeshRenderer screenRenderer;
        private float nextFrameAt;
        private int frame;
        private bool isOn;

        public override string Prompt => isOn ? "выключить" : base.Prompt;

        private void Awake()
        {
            if (episodeFrames == null)
                return;

            var television = GetComponent<SpriteRenderer>();
            Bounds bounds = television.sprite.bounds;
            screen = new Mesh { name = "Television display" };
            screen.MarkDynamic();
            // Corner positions are measured inside the TV sprite's bezel.
            screen.vertices = new[]
            {
                ScreenPoint(bounds, 0.09f, 0.20f),
                ScreenPoint(bounds, 0.87f, 0.34f),
                ScreenPoint(bounds, 0.89f, 0.88f),
                ScreenPoint(bounds, 0.09f, 0.71f)
            };
            screen.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            screen.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            screen.RecalculateBounds();
            var display = new GameObject("Series screen");
            display.transform.SetParent(transform, false);
            display.AddComponent<MeshFilter>().sharedMesh = screen;
            screenRenderer = display.AddComponent<MeshRenderer>();
            screenRenderer.sharedMaterial = television.sharedMaterial;
            screenRenderer.sortingLayerID = television.sortingLayerID;
            screenRenderer.sortingOrder = television.sortingOrder + 1;
            var properties = new MaterialPropertyBlock();
            properties.SetTexture("_MainTex", episodeFrames);
            screenRenderer.SetPropertyBlock(properties);
            screenRenderer.enabled = false;
        }

        public override void Interact(PlayerInteraction player)
        {
            if (screenRenderer == null)
                return;

            isOn = !isOn;
            screenRenderer.enabled = isOn;
            if (isOn)
            {
                ShowFrame(0);
                nextFrameAt = Time.time + frameSeconds;
            }
        }

        private void Update()
        {
            if (!isOn || Time.time < nextFrameAt)
                return;

            ShowFrame((frame + 1) % 4);
            nextFrameAt = Time.time + frameSeconds;
        }

        private void ShowFrame(int index)
        {
            frame = index;
            float left = (index % 2) * 0.5f;
            float bottom = index < 2 ? 0.5f : 0f;
            float insetX = 0.5f / episodeFrames.width;
            float insetY = 0.5f / episodeFrames.height;
            uv[0] = new Vector2(left + insetX, bottom + insetY);
            uv[1] = new Vector2(left + 0.5f - insetX, bottom + insetY);
            uv[2] = new Vector2(left + 0.5f - insetX, bottom + 0.5f - insetY);
            uv[3] = new Vector2(left + insetX, bottom + 0.5f - insetY);
            screen.uv = uv;
        }

        private static Vector3 ScreenPoint(Bounds bounds, float x, float y)
        {
            return new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, x),
                Mathf.Lerp(bounds.min.y, bounds.max.y, y), 0f);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            isOn = false;
            if (screenRenderer != null)
                screenRenderer.enabled = false;
        }

        private void OnDestroy()
        {
            if (screen != null)
                Destroy(screen);
        }
    }
}
