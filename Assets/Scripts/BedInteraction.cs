using System.Collections;
using UnityEngine;

namespace PupsGame
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class BedInteraction : ApartmentInteractable
    {
        [SerializeField] private ApartmentCameraFollow cameraFollow;
        [SerializeField] private Sprite sleepingPose;
        [SerializeField] private SpriteRenderer blanket;

        private const float TransitionSeconds = 1.6f;
        private const float SleepFocusSeconds = 15f;
        private const float BedArrival = 0.43f;
        private const int DimOrder = 2000;
        private PlayerInteraction sleeper;
        private Rigidbody2D body;
        private SpriteRenderer heroine;
        private Sprite standingPose;
        private int standingOrder;
        private Vector3 entryPosition;
        private Vector3 pillowPosition;
        private SpriteRenderer dimmer;
        private int blanketOrder;
        private Coroutine sleepTransition;
        private float sleepFocus;

        private void Awake()
        {
            var bedRenderer = GetComponent<SpriteRenderer>();
            Bounds bed = bedRenderer.bounds;
            pillowPosition = new Vector3(Mathf.Lerp(bed.min.x, bed.max.x, 0.30f),
                bed.min.y + bed.size.y * 0.09f, bed.center.z);
            if (blanket != null)
                blanketOrder = blanket.sortingOrder;
        }

        public override void Interact(PlayerInteraction player)
        {
            if (PrepareSleep(player, player.transform.position))
                sleepTransition = StartCoroutine(FallAsleep());
        }

        internal bool StartAsleep(PlayerInteraction player, Vector3 wakePosition)
        {
            if (!PrepareSleep(player, wakePosition))
                return false;

            ApplyPose(1f, 1f);
            return true;
        }

        internal void AllowWake()
        {
            if (sleeper != null)
                sleeper.SetActivityExit("встать", Wake);
        }

        private bool PrepareSleep(PlayerInteraction player, Vector3 wakePosition)
        {
            if (sleeper != null || cameraFollow == null || sleepingPose == null)
                return false;

            sleeper = player;
            body = player.GetComponent<Rigidbody2D>();
            heroine = player.GetComponent<SpriteRenderer>();
            entryPosition = wakePosition;
            standingPose = heroine.sprite;
            standingOrder = heroine.sortingOrder;
            player.BeginActivity();
            body.simulated = false;
            CreateDimmer();
            heroine.sortingOrder = DimOrder + 1;
            return true;
        }

        private void Wake()
        {
            sleeper.SetActivityExit(null, null);
            if (sleepTransition != null)
            {
                StopCoroutine(sleepTransition);
                sleepTransition = null;
            }
            StartCoroutine(GetUp());
        }

        private IEnumerator FallAsleep()
        {
            bool canWake = false;
            for (float elapsed = 0f; elapsed < SleepFocusSeconds; elapsed += Time.deltaTime)
            {
                float pose = Mathf.Clamp01(elapsed / TransitionSeconds);
                float focus = Mathf.SmoothStep(0f, 1f, elapsed / SleepFocusSeconds);
                ApplyPose(pose, focus);
                if (!canWake && pose >= BedArrival)
                {
                    AllowWake();
                    canWake = true;
                }
                yield return null;
            }

            ApplyPose(1f, 1f);
            AllowWake();
            sleepTransition = null;
        }

        private IEnumerator GetUp()
        {
            float startingFocus = sleepFocus;
            for (float elapsed = 0f; elapsed < TransitionSeconds; elapsed += Time.deltaTime)
            {
                float progress = elapsed / TransitionSeconds;
                ApplyPose(1f - progress, Mathf.SmoothStep(startingFocus, 0f, progress));
                yield return null;
            }

            ApplyPose(0f, 0f);
            Restore();
        }

        private void ApplyPose(float progress, float focus)
        {
            float climb = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress / BedArrival));
            sleeper.transform.position = Vector3.Lerp(entryPosition, pillowPosition, climb);

            bool inBed = progress >= BedArrival;
            heroine.sprite = inBed ? sleepingPose : standingPose;

            sleepFocus = focus;
            cameraFollow.SetFocusZoom(focus);
            dimmer.color = new Color(0f, 0f, 0f, focus * 0.874f);
            if (blanket != null)
            {
                blanket.sortingOrder = inBed ? DimOrder + 2 : blanketOrder;
                blanket.color = inBed
                    ? Color.Lerp(Color.white, new Color(0.399f, 0.336f, 0.385f), focus)
                    : Color.white;
            }
        }

        private void CreateDimmer()
        {
            dimmer = new GameObject("Sleep dimmer").AddComponent<SpriteRenderer>();
            dimmer.transform.SetParent(transform, false);
            dimmer.transform.localScale = new Vector3(100f, 100f, 1f);
            var texture = Texture2D.whiteTexture;
            dimmer.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), texture.width);
            dimmer.sharedMaterial = heroine.sharedMaterial;
            dimmer.sortingLayerID = heroine.sortingLayerID;
            dimmer.sortingOrder = DimOrder;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            StopAllCoroutines();
            sleepTransition = null;
            Restore();
        }

        private void Restore()
        {
            if (blanket != null)
            {
                blanket.sortingOrder = blanketOrder;
                blanket.color = Color.white;
            }
            if (dimmer != null)
            {
                Destroy(dimmer.sprite);
                Destroy(dimmer.gameObject);
            }
            if (sleeper == null)
                return;

            sleeper.transform.position = entryPosition;
            body.position = entryPosition;
            body.simulated = true;
            heroine.sprite = standingPose;
            heroine.sortingOrder = standingOrder;
            if (cameraFollow != null)
                cameraFollow.SetFocusZoom(0f);
            sleeper.EndActivity();
            sleeper = null;
        }
    }
}
