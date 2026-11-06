using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace PupsGame
{
    [Serializable]
    public struct DialogueLine
    {
        [SerializeField] private string speaker;
        [SerializeField, TextArea(2, 5)] private string text;

        public string Speaker => speaker;
        public string Text => text;

        public DialogueLine(string speaker, string text)
        {
            this.speaker = speaker;
            this.text = text;
        }
    }

    [RequireComponent(typeof(Collider2D))]
    public class ApartmentInteractable : MonoBehaviour
    {
        internal static readonly HashSet<ApartmentInteractable> Active = new();

        [SerializeField] private string prompt;
        [SerializeField] private DialogueLine[] dialogueLines;
        [SerializeField, TextArea] private string dialogue;
        [SerializeField] private UnityEvent action;

        public virtual string Prompt => prompt;
        public Collider2D Area { get; private set; }
        internal event Action<PlayerInteraction> DialogueFinished;

        protected virtual void OnEnable()
        {
            Area = GetComponent<Collider2D>();
            Active.Add(this);
        }

        protected virtual void OnDisable()
        {
            Active.Remove(this);
        }

        internal void SetDialogueLines(DialogueLine[] lines)
        {
            dialogueLines = lines;
            dialogue = null;
        }

        public virtual void Interact(PlayerInteraction player)
        {
            Action onFinished = DialogueFinished != null ? () => DialogueFinished?.Invoke(player) : null;
            if (player.TryShowDialogue(dialogueLines, onFinished, completeOnSkip: false))
                return;

            if (!string.IsNullOrWhiteSpace(dialogue))
                player.TryShowDialogue(new[] { new DialogueLine(null, dialogue) }, onFinished, completeOnSkip: false);
            else
                action?.Invoke();
        }
    }
}
