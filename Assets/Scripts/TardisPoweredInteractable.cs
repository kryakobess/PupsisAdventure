using UnityEngine;

namespace PupsGame
{
    public sealed class TardisPoweredInteractable : Interactable
    {
        [SerializeField] private TardisPowerPanel powerPanel;
        [SerializeField] private bool requiresControlCenterPower;

        private bool Powered => powerPanel != null
            && (requiresControlCenterPower ? powerPanel.ControlCenterPowered : powerPanel.DecoderPowered);
        public override string Prompt => Powered ? base.Prompt : null;

        public override void Interact(PlayerInteraction player)
        {
            if (Powered)
                base.Interact(player);
        }
    }
}
