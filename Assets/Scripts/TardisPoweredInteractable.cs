using UnityEngine;

namespace PupsGame
{
    public class TardisPoweredInteractable : Interactable
    {
        [SerializeField] private TardisPowerPanel powerPanel;
        [SerializeField] private bool requiresControlCenterPower;

        protected TardisPowerPanel PowerPanel => powerPanel;
        protected bool Powered => powerPanel != null && powerPanel.isActiveAndEnabled
            && (requiresControlCenterPower ? powerPanel.ControlCenterPowered : powerPanel.DecoderPowered);
        public override string Prompt => Powered ? base.Prompt : null;

        public override void Interact(PlayerInteraction player)
        {
            if (Powered)
                base.Interact(player);
        }
    }
}
