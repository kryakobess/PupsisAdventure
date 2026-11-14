using UnityEngine;

namespace PupsGame
{
    public sealed class ForestInteraction : Interactable
    {
        [SerializeField] private ForestQuest quest;
        [SerializeField] private ForestQuest.ActionId actionId;

        public override string Prompt => quest != null ? quest.PromptFor(actionId, base.Prompt) : null;

        public override void Interact(PlayerInteraction player)
        {
            quest.Perform(actionId, gameObject);
        }
    }
}

