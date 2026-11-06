using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PupsGame
{
    [RequireComponent(typeof(ApartmentMovement), typeof(Collider2D))]
    public sealed class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private Font pixelFont;
        [SerializeField, Min(0)] private float reach = 0.75f;

        private readonly List<RaycastHit2D> hits = new();
        private ApartmentMovement movement;
        private Collider2D bodyCollider;
        private ApartmentInteractable nearby;
        private bool busy;
        private string dialogue;
        private string activityPrompt;
        private Action finishActivity;

        private void Awake()
        {
            movement = GetComponent<ApartmentMovement>();
            bodyCollider = GetComponent<Collider2D>();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (busy)
            {
                if (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
                    finishActivity?.Invoke();
                return;
            }

            nearby = FindNearby();
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame && nearby != null)
                nearby.Interact(this);
        }

        private ApartmentInteractable FindNearby()
        {
            ApartmentInteractable closest = null;
            float bestDistance = reach * reach;
            Vector2 origin = bodyCollider.bounds.center;
            foreach (ApartmentInteractable candidate in ApartmentInteractable.Active)
            {
                if (!candidate.Area.enabled || string.IsNullOrWhiteSpace(candidate.Prompt))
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

        public void EndActivity()
        {
            dialogue = null;
            SetActivityExit(null, null);
            movement.SetControlsLocked(false);
            busy = false;
        }

        public void ShowDialogue(string text)
        {
            BeginActivity();
            dialogue = text;
            SetActivityExit("закрыть", EndActivity);
        }

        private void OnGUI()
        {
            string prompt = busy ? activityPrompt : nearby != null ? nearby.Prompt : null;
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(prompt))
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
            string text = "E " + prompt;
            float width = Mathf.Min(Screen.width - 24f, Mathf.Max(96f * scale, style.CalcSize(new GUIContent(text)).x + 24f * scale));
            if (dialogue != null)
                width = Mathf.Min(Screen.width - 24f, 480f * scale);
            float dialogueHeight = dialogue == null ? 0f : style.CalcHeight(new GUIContent(dialogue), width - 24f * scale) + 16f * scale;
            var panel = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.9f - 24f * scale - dialogueHeight,
                width, 24f * scale + dialogueHeight);
            Color previous = GUI.color;
            GUI.color = new Color(0.13f, 0.085f, 0.09f, 0.93f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = previous;
            if (dialogue != null)
                GUI.Label(new Rect(panel.x + 12f * scale, panel.y, panel.width - 24f * scale, dialogueHeight), dialogue, style);
            GUI.Label(new Rect(panel.x, panel.y + dialogueHeight, panel.width, 24f * scale), text, style);
        }
    }
}
