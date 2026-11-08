using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace PupsGame
{
    [DefaultExecutionOrder(110)]
    public sealed class TardisEpilogue : MonoBehaviour
    {
        [SerializeField] private TardisTemporalConsole console;
        [FormerlySerializedAs("opening")]
        [SerializeField] private TardisCutscenes cutscenes;
        [SerializeField] private PlayerInteraction player;
        [SerializeField] private TopDownCameraFollow cameraFollow;
        [SerializeField] private SpriteRenderer core;
        [SerializeField] private Sprite strangerSprite;
        [SerializeField] private Shader alarmShader;
        [SerializeField] private SceneBackgroundMusic backgroundMusic;
        [SerializeField] private AudioClip impactMusic;
        [SerializeField] private Vector2 projectionCenter = new(0f, 2.01f);
        [SerializeField] private Vector2 projectionSize = new(0.82f, 1.58f);
        [SerializeField] private DialogueLine[] projectionDialogue;
        [SerializeField] private DialogueLine[] finalDialogue;
        [SerializeField] private DialogueLine[] controlDialogue;
        [SerializeField] private string nextScene = "TardisArcade";

        private static readonly int AlarmPulse = Shader.PropertyToID("_AlarmPulse");
        private static readonly Color Hologram = new(0.76f, 0.98f, 1f, 0.82f);
        private static readonly string[] ControlChoices = { "Взять управление", "Подождать" };
        private SpriteRenderer projection;
        private Material originalMaterial;
        private Material alarmMaterial;
        private bool started;
        private bool controlsLocked;
        private bool alarmActive;
        private float impactTime;

        private void OnEnable()
        {
            if (console != null)
                console.SignalRestored += OnSignalRestored;
        }

        private void OnDisable()
        {
            if (console != null)
                console.SignalRestored -= OnSignalRestored;
            StopAllCoroutines();
            if (cameraFollow != null)
                cameraFollow.SetShakeOffset(Vector2.zero);
            if (alarmMaterial != null)
            {
                if (core != null)
                    core.sharedMaterial = originalMaterial;
                Destroy(alarmMaterial);
                alarmMaterial = null;
            }
            if (projection != null)
            {
                projection.enabled = false;
                Destroy(projection.gameObject);
                projection = null;
            }
            alarmActive = false;
            Finish();
        }

        private void OnSignalRestored(int restoredCount)
        {
            if (started || restoredCount != TardisPowerCircuit.SignalCount || player == null ||
                cameraFollow == null || core == null || strangerSprite == null)
                return;

            started = true;
            controlsLocked = true;
            player.BeginActivity();
            StartCoroutine(ShowProjection());
        }

        private IEnumerator ShowProjection()
        {
            projection = new GameObject("Stranger Projection").AddComponent<SpriteRenderer>();
            projection.transform.SetParent(core.transform, false);
            projection.sprite = strangerSprite;
            projection.sharedMaterial = core.sharedMaterial;
            Bounds bounds = strangerSprite.bounds;
            float scale = Mathf.Min(projectionSize.x / bounds.size.x, projectionSize.y / bounds.size.y);
            projection.transform.localScale = Vector3.one * scale;
            projection.transform.localPosition = (Vector3)projectionCenter - bounds.center * scale;
            projection.sortingLayerID = core.sortingLayerID;
            projection.sortingOrder = core.sortingOrder + 1;

            const float fadeTime = 0.65f;
            for (float elapsed = 0f; elapsed < fadeTime; elapsed += Time.unscaledDeltaTime)
            {
                projection.color = new Color(Hologram.r, Hologram.g, Hologram.b, Hologram.a * Mathf.SmoothStep(0f, 1f, elapsed / fadeTime));
                yield return null;
            }
            projection.color = Hologram;

            if (!player.TryShowDialogue(projectionDialogue, StartImpact))
                StartImpact();
        }

        private void StartImpact() => StartCoroutine(Impact());

        private IEnumerator Impact()
        {
            if (backgroundMusic != null)
                backgroundMusic.PlayTrack(impactMusic);

            if (alarmShader != null)
            {
                originalMaterial = core.sharedMaterial;
                alarmMaterial = new Material(alarmShader);
                core.sharedMaterial = alarmMaterial;
            }
            impactTime = Time.unscaledTime;
            alarmActive = true;

            const float shakeTime = 0.58f;
            for (float elapsed = 0f; elapsed < shakeTime; elapsed += Time.unscaledDeltaTime)
            {
                float strength = 0.26f * (1f - elapsed / shakeTime);
                Vector2 direction = new(Mathf.Cos(elapsed * 61f), 0.5f * Mathf.Sin(elapsed * 83f));
                cameraFollow.SetShakeOffset(direction * strength);
                yield return null;
            }
            cameraFollow.SetShakeOffset(Vector2.zero);
            yield return new WaitForSecondsRealtime(0.4f);
            if (!player.TryShowDialogue(finalDialogue, StartHandOff))
                StartHandOff();
        }

        private void StartHandOff() => StartCoroutine(HandOff());

        private IEnumerator HandOff()
        {
            if (cutscenes != null)
                yield return cutscenes.SendCrewToConsoles();
            console.EnableControlMenu(this);
            Finish();
        }

        internal void OpenControlMenu(PlayerInteraction interactor)
        {
            interactor.TryShowDialogueWithChoices(controlDialogue, ControlChoices, 1, choice =>
            {
                if (choice != 0)
                    return;
                if (LocationTransition.Load(nextScene))
                    interactor.BeginActivity();
                else if (!LocationTransition.IsActive)
                    interactor.ShowDialogue("Следующая локация недоступна.");
            });
        }

        private void LateUpdate()
        {
            if (projection == null)
                return;

            projection.sortingOrder = core.sortingOrder + 1;
            if (!alarmActive)
                return;

            float pulse = 0.5f + 0.5f * Mathf.Cos((Time.unscaledTime - impactTime) * 2f * Mathf.PI * 1.5f);
            if (alarmMaterial != null)
                alarmMaterial.SetFloat(AlarmPulse, Mathf.Lerp(0.3f, 1f, pulse));
            projection.color = Color.Lerp(new Color(0.52f, 0.11f, 0.09f, 0.64f), new Color(1f, 0.41f, 0.35f, 0.84f), pulse);
        }

        private void Finish()
        {
            if (!controlsLocked)
                return;

            controlsLocked = false;
            if (player != null)
                player.EndActivity();
        }
    }
}
