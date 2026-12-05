using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PupsGame
{
    public sealed class TardisArcadeEpilogue : MonoBehaviour
    {
        [SerializeField] private Font pixelFont;
        [SerializeField] private AudioClip impactSound;
        [SerializeField] private DialogueLine[] beforeAppearanceDialogue;
        [SerializeField] private DialogueLine[] dialogue;
        [SerializeField] private string nextScene = "Location04";

        private SpriteRenderer original;
        private SpriteRenderer visitor;
        private Sprite[] rotation;
        private float animationTime;
        private DialogueLine activeLine;
        private bool showingDialogue;
        private bool advanceLine;
        private GUIStyle label;

        internal bool IsPlaying { get; private set; }

        internal void Begin(SpriteRenderer playerShip, Sprite[] frames, Sprite pixel, float halfHeight)
        {
            if (IsPlaying || !isActiveAndEnabled)
                return;

            IsPlaying = true;
            original = playerShip;
            rotation = frames;
            animationTime = 0f;
            StartCoroutine(Play(pixel, halfHeight));
        }

        private IEnumerator Play(Sprite pixel, float halfHeight)
        {
            yield return null;
            yield return ShowDialogue(beforeAppearanceDialogue);

            visitor = Instantiate(original, transform);
            visitor.name = "Second TARDIS";
            visitor.transform.localRotation = Quaternion.identity;
            Vector3 visitorStart = new(0f, halfHeight + 0.8f, 0f);
            Vector3 visitorEnd = new(0f, 2.32f, 0f);
            Vector3 originalStart = original.transform.localPosition;
            Vector3 originalEnd = new(0f, -1.97f, 0f);
            original.transform.localRotation = Quaternion.identity;
            const float entranceTime = 1.55f;
            for (float elapsed = 0f; elapsed < entranceTime; elapsed += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0f, 1f, elapsed / entranceTime);
                original.transform.localPosition = Vector3.Lerp(originalStart, originalEnd, progress);
                visitor.transform.localPosition = Vector3.Lerp(visitorStart, visitorEnd, progress);
                yield return null;
            }
            original.transform.localPosition = originalEnd;
            visitor.transform.localPosition = visitorEnd;

            yield return ShowDialogue(dialogue);
            yield return FirePulse(pixel, visitorEnd, originalEnd);
            if (impactSound != null)
            {
                var audio = visitor.gameObject.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                audio.spatialBlend = 0f;
                audio.PlayOneShot(impactSound, 0.75f);
            }

            Vector3 fallEnd = new(0.45f, -halfHeight - 1f, 0f);
            const float fallTime = 2.65f;
            for (float elapsed = 0f; elapsed < fallTime; elapsed += Time.deltaTime)
            {
                float progress = elapsed / fallTime;
                original.transform.localPosition = Vector3.Lerp(originalEnd, fallEnd, progress * progress);
                original.transform.localRotation = Quaternion.Euler(0f, 0f, -34f * progress);
                original.color = Color.Lerp(new Color(1f, 0.50f, 0.49f), Color.white, Mathf.Clamp01(elapsed / 0.4f));
                yield return null;
            }
            original.transform.localPosition = fallEnd;
            original.color = Color.white;
            if (!LocationTransition.Advance(nextScene))
            {
                Destroy(visitor.gameObject);
                IsPlaying = false;
            }
        }

        private IEnumerator ShowDialogue(DialogueLine[] lines)
        {
            if (lines == null)
                yield break;

            foreach (DialogueLine line in lines)
            {
                if (string.IsNullOrWhiteSpace(line.Text))
                    continue;

                activeLine = line;
                advanceLine = false;
                showingDialogue = true;
                yield return new WaitUntil(() => advanceLine);
            }
            showingDialogue = false;
        }

        private IEnumerator FirePulse(Sprite pixel, Vector3 source, Vector3 target)
        {
            var pair = new GameObject("Double pulse").transform;
            pair.SetParent(transform, false);
            for (int side = -1; side <= 1; side += 2)
            {
                var beam = new GameObject("Pulse").AddComponent<SpriteRenderer>();
                beam.transform.SetParent(pair, false);
                beam.transform.localPosition = Vector3.right * (0.18f * side);
                beam.transform.localScale = new Vector3(0.105f, 0.36f, 1f);
                beam.sprite = pixel;
                beam.color = new Color(1f, 0.34f, 0.47f);
                beam.sortingOrder = 5;
            }

            Vector3 start = source + Vector3.down * 0.55f;
            Vector3 end = target + Vector3.up * 0.33f;
            const float travelTime = 0.54f;
            for (float elapsed = 0f; elapsed < travelTime; elapsed += Time.deltaTime)
            {
                pair.localPosition = Vector3.Lerp(start, end, elapsed / travelTime);
                yield return null;
            }
            Destroy(pair.gameObject);
        }

        private void Update()
        {
            if (GameMenu.BlocksGameplayInput)
                return;

            if (!IsPlaying)
                return;

            animationTime += Time.deltaTime;
            int frame = (int)(animationTime * 9f) % rotation.Length;
            original.sprite = rotation[frame];
            if (visitor != null)
                visitor.sprite = rotation[(frame + rotation.Length / 2) % rotation.Length];

            Keyboard keyboard = Keyboard.current;
            if (showingDialogue && keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                advanceLine = true;
        }

        private void OnGUI()
        {
            if (!showingDialogue || Event.current.type != EventType.Repaint)
                return;

            label ??= new GUIStyle(GUI.skin.label) { font = pixelFont, alignment = TextAnchor.MiddleLeft, wordWrap = true };
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            Vector2 origin = new((Screen.width - 1280f * scale) * 0.5f, (Screen.height - 720f * scale) * 0.5f);
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale, scale, 1f));
            GUI.color = new Color(0.047f, 0.029f, 0.079f, 0.95f);
            GUI.DrawTexture(new Rect(115f, 601f, 1050f, 104f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            label.fontSize = 15;
            label.normal.textColor = new Color(0.40f, 0.94f, 1f);
            GUI.Label(new Rect(137f, 610f, 1000f, 22f), activeLine.Speaker, label);
            label.normal.textColor = new Color(1f, 0.91f, 0.80f);
            GUI.Label(new Rect(137f, 633f, 1000f, 43f), activeLine.Text, label);
            label.fontSize = 11;
            GUI.Label(new Rect(137f, 681f, 1000f, 17f), "E / ПРОБЕЛ — ДАЛЬШЕ", label);
            GUI.color = previousColor;
            GUI.matrix = previousMatrix;
        }
    }
}
