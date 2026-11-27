using System.Collections;
using UnityEngine;

namespace PupsGame
{
    public sealed class AlternateTimelineArrival : MonoBehaviour
    {
        [SerializeField] private PlayerInteraction player;

        private static readonly DialogueLine[] Arrival =
        {
            new("Фея", "Держись, Ксюша… Всё, мы на месте. Это другая ветка времени."),
            new("Ксюша", "Курита! Ты меня слышишь?"),
            new("Фея", "Здесь тихо. Но снег впереди примят. Посмотри, куда ведут следы.")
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
