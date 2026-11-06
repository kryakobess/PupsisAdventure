using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace PupsGame
{
    [RequireComponent(typeof(Collider2D))]
    public class ApartmentInteractable : MonoBehaviour
    {
        internal static readonly HashSet<ApartmentInteractable> Active = new();

        [SerializeField] private string prompt;
        [SerializeField, TextArea] private string dialogue;
        [SerializeField] private UnityEvent action;

        public virtual string Prompt => prompt;
        public Collider2D Area { get; private set; }

        protected virtual void OnEnable()
        {
            Area = GetComponent<Collider2D>();
            Active.Add(this);
        }

        protected virtual void OnDisable()
        {
            Active.Remove(this);
        }

        public virtual void Interact(PlayerInteraction player)
        {
            if (!string.IsNullOrWhiteSpace(dialogue))
                player.ShowDialogue(dialogue);
            else
                action?.Invoke();
        }
    }
}
