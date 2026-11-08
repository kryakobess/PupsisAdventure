using UnityEngine;

namespace PupsGame
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class NpcDirectionalAnimation : MonoBehaviour
    {
        [SerializeField] private Sprite[] south;
        [SerializeField] private Sprite[] west;
        [SerializeField] private Sprite[] east;
        [SerializeField] private Sprite[] north;
        [SerializeField] private int foregroundOrder = 1002;
        [SerializeField, Min(0.1f)] private float framesPerSecond = 8f;

        private const int WalkFrameCount = 4;
        private SpriteRenderer appearance;
        private Transform player;
        private int normalOrder;
        private Sprite[] facing;
        private Vector2 previousPosition;
        private float walkTime;

        private void Awake()
        {
            appearance = GetComponent<SpriteRenderer>();
            normalOrder = appearance.sortingOrder;
            facing = south;
        }

        private void Start()
        {
            var movement = FindAnyObjectByType<TopDownMovement>();
            if (movement != null)
                player = movement.transform;
        }

        private void OnEnable()
        {
            previousPosition = transform.position;
            walkTime = 0f;
        }

        internal void FaceRight() => Face(east);
        internal void FaceLeft() => Face(west);

        internal void FaceDown() => Face(south);

        private void Face(Sprite[] direction)
        {
            facing = direction;
            previousPosition = transform.position;
            walkTime = 0f;
            ShowFrame(0);
        }

        private void LateUpdate()
        {
            Vector2 position = transform.position;
            if (player != null)
                appearance.sortingOrder = player.position.y > position.y ? foregroundOrder : normalOrder;

            Vector2 displacement = position - previousPosition;
            previousPosition = position;

            if (displacement.sqrMagnitude <= 0.000001f)
            {
                walkTime = 0f;
                ShowFrame(0);
                return;
            }

            Sprite[] nextFacing = Mathf.Abs(displacement.x) >= Mathf.Abs(displacement.y)
                ? (displacement.x > 0f ? east : west)
                : (displacement.y > 0f ? north : south);
            if (nextFacing != facing)
                walkTime = 0f;

            facing = nextFacing;
            ShowFrame(1 + (int)(walkTime * framesPerSecond) % WalkFrameCount);
            walkTime = Mathf.Repeat(walkTime + Time.deltaTime, WalkFrameCount / framesPerSecond);
        }

        private void ShowFrame(int frame)
        {
            if (facing != null && frame < facing.Length && facing[frame] != null)
                appearance.sprite = facing[frame];
        }
    }
}
