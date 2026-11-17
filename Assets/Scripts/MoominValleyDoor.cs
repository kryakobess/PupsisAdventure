namespace PupsGame
{
    public sealed class MoominValleyDoor : Interactable
    {
        [UnityEngine.SerializeField] private MoominValley valley;
        [UnityEngine.SerializeField] private bool entersHouse;

        public override void Interact(PlayerInteraction player) => valley.ChangeRoom(entersHouse);
    }
}
