using System.Collections;
using UnityEngine;

namespace PupsGame
{
    public sealed class AlternateTimelineArrival : MonoBehaviour
    {
        [SerializeField] private PlayerInteraction player;

        private static readonly DialogueLine[] Arrival =
        {
            new("Ксюша", "Курита, держись. Я вернусь за тобой.")
        };

        private IEnumerator Start()
        {
            player.BeginActivity();
            while (LocationTransition.IsActive)
                yield return null;

            if (!player.TryShowDialogue(Arrival, player.EndActivity))
                player.EndActivity();
        }
    }
}
