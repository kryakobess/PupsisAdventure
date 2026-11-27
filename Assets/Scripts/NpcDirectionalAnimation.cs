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
        private const float StopDelay = .10f;
        private const float TurnRatio = 1.15f;
        private SpriteRenderer appearance;
        private Transform player;
        private int normalOrder;
        private Sprite[] facing;
        private Vector2 previousPosition;
        private float walkTime;
        private float stillTime;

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
            stillTime = StopDelay;
        }

        internal void FaceRight() => Face(east);
        internal void FaceLeft() => Face(west);

        internal void FaceDown() => Face(south);

        internal void ChangeCostume(Sprite[] frames)
        {
            south = CostumeRow(frames, 0);
            west = CostumeRow(frames, 4);
            east = CostumeRow(frames, 8);
            north = CostumeRow(frames, 12);
            FaceDown();
        }

        private static Sprite[] CostumeRow(Sprite[] frames, int row) => new[]
        {
            frames[row], frames[row + 1], frames[row + 2], frames[row + 3], frames[row + 2]
        };

        private void Face(Sprite[] direction)
        {
            facing = direction;
            previousPosition = transform.position;
            walkTime = 0f;
            stillTime = StopDelay;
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
                stillTime += Time.deltaTime;
                if (stillTime >= StopDelay)
                {
                    walkTime = 0f;
                    ShowFrame(0);
                }
                return;
            }

            float x = Mathf.Abs(displacement.x);
            float y = Mathf.Abs(displacement.y);
            bool horizontal = stillTime >= StopDelay
                ? x >= y
                : facing == west || facing == east ? x * TurnRatio >= y : x >= y * TurnRatio;
            facing = horizontal
                ? (displacement.x > 0f ? east : west)
                : (displacement.y > 0f ? north : south);
            stillTime = 0f;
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
