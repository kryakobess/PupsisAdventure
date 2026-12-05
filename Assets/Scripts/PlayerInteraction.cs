using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PupsGame
{
    [RequireComponent(typeof(TopDownMovement), typeof(Collider2D))]
    public sealed class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private Font pixelFont;
        [SerializeField, Min(0)] private float reach = 0.75f;
        [SerializeField, Min(1f)] private float dialogueCharactersPerSecond = 30f;

        private readonly List<RaycastHit2D> hits = new();
        private TopDownMovement movement;
        private Collider2D bodyCollider;
        private Interactable nearby;
        private bool busy;
        private DialogueLine[] dialogueLines;
        private int dialogueIndex;
        private float lineStartedAt;
        private bool showFullLine;
        private bool dialogueOwnsActivity;
        private Action dialogueClosed;
        private bool completeDialogueOnSkip;
        private string[] dialogueChoices;
        private Action<int> choicePicked;
        private int selectedChoice;
        private bool lastDialogueLine;
        private string activityPrompt;
        private Action finishActivity;
        private float activityScreenOpacity;
        private string activityScreenText;

        internal Font PixelFont => pixelFont;
        internal bool IsBusy => busy;
        internal bool HandlesActivityEscape => busy && dialogueLines == null && finishActivity != null;

        private void Awake()
        {
            movement = GetComponent<TopDownMovement>();
            bodyCollider = GetComponent<Collider2D>();
        }

        private void Update()
        {
            if (GameMenu.BlocksGameplayInput)
                return;

            var keyboard = Keyboard.current;
            if (busy)
            {
                if (keyboard == null)
                    return;
                if (ShowingChoices)
                {
                    int direction = (keyboard.downArrowKey.wasPressedThisFrame ? 1 : 0) -
                        (keyboard.upArrowKey.wasPressedThisFrame ? 1 : 0);
                    selectedChoice = (selectedChoice + direction + dialogueChoices.Length) % dialogueChoices.Length;
                }
                if (dialogueLines != null && keyboard.escapeKey.wasPressedThisFrame)
                    CloseDialogue(skipped: true);
                else if (dialogueLines != null && keyboard.eKey.wasPressedThisFrame &&
                         VisibleCharacterCount() < dialogueLines[dialogueIndex].Text.Length)
                    showFullLine = true;
                else if (ShowingChoices && keyboard.eKey.wasPressedThisFrame)
                    PickChoice(selectedChoice);
                else if (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                    finishActivity?.Invoke();
                return;
            }

            nearby = FindNearby();
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame && nearby != null)
                nearby.Interact(this);
        }

        private Interactable FindNearby()
        {
            Interactable closest = null;
            float bestDistance = reach * reach;
            Vector2 origin = bodyCollider.bounds.center;
            foreach (Interactable candidate in Interactable.Active)
            {
                if (candidate.Area == null || !candidate.Area.enabled || string.IsNullOrWhiteSpace(candidate.Prompt))
                    continue;

                Vector2 point = candidate.Area.ClosestPoint(origin);
                float distance = (point - origin).sqrMagnitude;
                if (distance > bestDistance || IsObstructed(origin, point, candidate.Area))
                    continue;

                closest = candidate;
                bestDistance = distance;
            }
            return closest;
        }

        private bool IsObstructed(Vector2 origin, Vector2 point, Collider2D target)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            Physics2D.Linecast(origin, point, filter, hits);
            foreach (RaycastHit2D hit in hits)
                if (hit.collider != bodyCollider && hit.collider != target)
                    return true;
            return false;
        }

        public void BeginActivity()
        {
            busy = true;
            nearby = null;
            SetActivityExit(null, null);
            movement.SetControlsLocked(true);
        }

        public void SetActivityExit(string prompt, Action finish)
        {
            activityPrompt = prompt;
            finishActivity = finish;
        }

        internal void SetActivityScreen(float opacity, string text = null)
        {
            activityScreenOpacity = opacity;
            activityScreenText = text;
        }

        public void EndActivity()
        {
            dialogueLines = null;
            dialogueIndex = 0;
            dialogueClosed = null;
            dialogueChoices = null;
            choicePicked = null;
            SetActivityScreen(0f);
            SetActivityExit(null, null);
            movement.SetControlsLocked(false);
            busy = false;
        }

        public void ShowDialogue(string text)
        {
            TryShowDialogue(new[] { new DialogueLine(null, text) });
        }

        public bool TryShowDialogue(DialogueLine[] lines, Action onClosed = null, bool completeOnSkip = true)
        {
            int first = FindNextLine(lines, 0);
            if (first < 0 || dialogueLines != null || (busy && onClosed == null))
                return false;

            dialogueOwnsActivity = !busy;
            if (dialogueOwnsActivity)
                BeginActivity();
            dialogueClosed = onClosed;
            completeDialogueOnSkip = completeOnSkip;
            dialogueLines = lines;
            ShowLine(first);
            return true;
        }

        internal bool TryShowDialogueWithChoices(DialogueLine[] lines, string[] choices, int initialSelection, Action<int> onChosen)
        {
            if (choices == null || choices.Length == 0 || !TryShowDialogue(lines))
                return false;

            dialogueChoices = choices;
            selectedChoice = Mathf.Clamp(initialSelection, 0, choices.Length - 1);
            choicePicked = onChosen;
            return true;
        }

        private bool ShowingChoices => dialogueChoices != null && lastDialogueLine &&
            VisibleCharacterCount() == dialogueLines[dialogueIndex].Text.Length;

        private void PickChoice(int index)
        {
            Action<int> chosen = choicePicked;
            CloseDialogue(skipped: false);
            chosen?.Invoke(index);
        }

        private void CloseDialogue(bool skipped)
        {
            Action closed = !skipped || completeDialogueOnSkip ? dialogueClosed : null;
            if (dialogueOwnsActivity)
                EndActivity();
            else
            {
                dialogueLines = null;
                dialogueIndex = 0;
                dialogueClosed = null;
                SetActivityExit(null, null);
            }
            closed?.Invoke();
        }

        private void ShowLine(int index)
        {
            dialogueIndex = index;
            lineStartedAt = Time.time;
            showFullLine = false;
            int next = FindNextLine(dialogueLines, index + 1);
            lastDialogueLine = next < 0;
            if (lastDialogueLine)
                SetActivityExit("закрыть", () => CloseDialogue(skipped: false));
            else
                SetActivityExit("дальше", () => ShowLine(next));
        }

        private int VisibleCharacterCount()
        {
            int length = dialogueLines[dialogueIndex].Text.Length;
            if (showFullLine)
                return length;

            return Mathf.Min(length, Mathf.FloorToInt((Time.time - lineStartedAt) * dialogueCharactersPerSecond));
        }

        private static int FindNextLine(DialogueLine[] lines, int start)
        {
            if (lines == null)
                return -1;

            for (int i = start; i < lines.Length; i++)
                if (!string.IsNullOrWhiteSpace(lines[i].Text))
                    return i;
            return -1;
        }

        private void OnGUI()
        {
            if (GameMenu.BlocksGameplayInput && Event.current.type != EventType.Repaint)
                return;

            string prompt = busy ? activityPrompt : nearby != null ? nearby.Prompt : null;
            bool showingChoices = ShowingChoices;
            if ((!showingChoices && Event.current.type != EventType.Repaint) ||
                (activityScreenOpacity <= 0f && string.IsNullOrEmpty(prompt)))
                return;

            float scale = Mathf.Max(1f, Mathf.Floor(Mathf.Min(Screen.width / 640f, Screen.height / 360f)));
            int fontSize = 8 * (int)scale;
            var style = new GUIStyle(GUI.skin.label)
            {
                font = pixelFont,
                fontSize = fontSize,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { textColor = new Color(1f, 0.94f, 0.84f) }
            };
            if (activityScreenOpacity > 0f)
            {
                var screen = new Rect(0f, 0f, Screen.width, Screen.height);
                Color previousColor = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, activityScreenOpacity);
                GUI.DrawTexture(screen, Texture2D.whiteTexture);
                if (!string.IsNullOrEmpty(activityScreenText))
                {
                    GUI.color = new Color(1f, 1f, 1f, activityScreenOpacity);
                    var timerStyle = new GUIStyle(style) { fontSize = 2 * fontSize };
                    GUI.Label(screen, activityScreenText, timerStyle);
                }
                GUI.color = previousColor;
            }
            if (string.IsNullOrEmpty(prompt))
                return;

            string text = showingChoices ? "↑ ↓ выбрать    E подтвердить" : "E " + prompt;
            DialogueLine line = dialogueLines != null ? dialogueLines[dialogueIndex] : default;
            float width = Mathf.Min(Screen.width - 24f, Mathf.Max(96f * scale, style.CalcSize(new GUIContent(text)).x + 24f * scale));
            if (dialogueLines != null)
                width = Mathf.Min(Screen.width - 24f, 480f * scale);
            float textWidth = width - 24f * scale;
            float speakerHeight = string.IsNullOrWhiteSpace(line.Speaker) ? 0f : 18f * scale;
            float dialogueHeight = dialogueLines == null ? 0f : style.CalcHeight(new GUIContent(line.Text), textWidth) + 16f * scale;
            float contentHeight = speakerHeight + dialogueHeight;
            float choiceHeight = 20f * scale;
            float choicesHeight = showingChoices ? dialogueChoices.Length * choiceHeight : 0f;
            float panelHeight = 24f * scale + contentHeight + choicesHeight;
            var panel = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.9f - panelHeight, width, panelHeight);
            Color previous = GUI.color;
            GUI.color = new Color(0.13f, 0.085f, 0.09f, 0.93f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = previous;
            if (speakerHeight > 0f)
            {
                var nameStyle = new GUIStyle(style) { normal = { textColor = new Color(1f, 0.73f, 0.78f) } };
                GUI.Label(new Rect(panel.x + 12f * scale, panel.y + 4f * scale, textWidth, speakerHeight), line.Speaker, nameStyle);
            }
            if (dialogueLines != null)
            {
                string visibleText = line.Text.Substring(0, VisibleCharacterCount());
                GUI.Label(new Rect(panel.x + 12f * scale, panel.y + speakerHeight, textWidth, dialogueHeight), visibleText, style);
            }
            if (showingChoices)
            {
                var selectedStyle = new GUIStyle(style) { normal = { textColor = new Color(1f, 0.73f, 0.78f) } };
                for (int i = 0; i < dialogueChoices.Length; i++)
                {
                    bool selected = i == selectedChoice;
                    var row = new Rect(panel.x + 12f * scale, panel.y + contentHeight + i * choiceHeight, textWidth, choiceHeight);
                    if (GUI.Button(row, selected ? "> " + dialogueChoices[i] : dialogueChoices[i], selected ? selectedStyle : style))
                    {
                        PickChoice(i);
                        return;
                    }
                }
            }
            GUI.Label(new Rect(panel.x, panel.y + contentHeight + choicesHeight, panel.width, 24f * scale), text, style);
        }
    }
}
