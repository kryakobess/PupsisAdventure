using UnityEngine;

namespace PupsGame
{
    public sealed class BalconyWindowInteraction : ApartmentInteractable
    {
        [SerializeField] private TardisArrivalEvent arrivalEvent;
        [SerializeField] private DialogueLine[] windowDialogue;

        public override string Prompt => arrivalEvent != null && arrivalEvent.CanStart ? base.Prompt : null;

        public override void Interact(PlayerInteraction player)
        {
            if (arrivalEvent != null && arrivalEvent.CanStart)
                player.TryShowDialogue(windowDialogue, arrivalEvent.StartArrival, completeOnSkip: false);
        }
    }
}
