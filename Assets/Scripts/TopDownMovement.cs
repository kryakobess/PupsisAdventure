using UnityEngine;
using UnityEngine.InputSystem;

namespace PupsGame
{
    [RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
    public sealed class TopDownMovement : MonoBehaviour
    {
        [SerializeField, Min(0)] private float speed = 3f;
        [SerializeField] private Sprite[] walkFrames;
        [SerializeField] private Sprite[] idleFrames;

        private const int FramesPerDirection = 4;
        private const float WalkFramesPerSecond = 8f;

        private enum Facing { South, West, East, North }

        private Rigidbody2D body;
        private SpriteRenderer appearance;
        private Vector2 direction;
        private Facing facing;
        private float walkTime;
        private bool hasWalkFrames;
        private bool controlsLocked;

        internal float Speed => speed;

        internal Vector2 LookDirection => (direction == Vector2.zero ? facing : GetFacing(direction)) switch
        {
            Facing.West => Vector2.left,
            Facing.East => Vector2.right,
            Facing.North => Vector2.up,
            _ => Vector2.down
        };

        public void SetControlsLocked(bool locked)
        {
            controlsLocked = locked;
            direction = Vector2.zero;
            body.linearVelocity = Vector2.zero;
            walkTime = 0f;
        }

        internal Sprite GetWalkPose(Vector2 heading, float elapsed)
        {
            return hasWalkFrames ? WalkPose(GetFacing(heading), elapsed) : appearance.sprite;
        }

        internal void SetFacing(Vector2 heading)
        {
            facing = GetFacing(heading);
            if (hasWalkFrames)
                appearance.sprite = IdlePose();
        }

        private Sprite IdlePose()
        {
            int index = (int)facing;
            Sprite idle = idleFrames != null && index < idleFrames.Length ? idleFrames[index] : null;
            return idle != null ? idle : walkFrames[index * FramesPerDirection + 1];
        }

        private Sprite WalkPose(Facing directionFacing, float elapsed)
        {
            int frame = (int)(elapsed * WalkFramesPerSecond) % FramesPerDirection;
            return walkFrames[(int)directionFacing * FramesPerDirection + frame];
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            appearance = GetComponent<SpriteRenderer>();
            hasWalkFrames = walkFrames != null && walkFrames.Length == 4 * FramesPerDirection
                && System.Array.TrueForAll(walkFrames, frame => frame != null);
        }

        private void Update()
        {
            if (GameMenu.BlocksGameplayInput)
                return;

            if (controlsLocked)
                return;

            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                direction = Vector2.zero;
                return;
            }

            bool east = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
            bool west = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
            bool north = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed;
            bool south = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
            var input = new Vector2((east ? 1 : 0) - (west ? 1 : 0), (north ? 1 : 0) - (south ? 1 : 0));
            direction = Vector2.ClampMagnitude(input, 1f);
        }

        private void FixedUpdate()
        {
            body.linearVelocity = direction * speed;
        }

        private void LateUpdate()
        {
            if (controlsLocked || !hasWalkFrames)
                return;

            if (direction != Vector2.zero)
            {
                Facing nextFacing = GetFacing(direction);
                if (facing != nextFacing)
                    walkTime = 0f;
                facing = nextFacing;
            }

            bool walking = direction != Vector2.zero && body.linearVelocity.sqrMagnitude > 0.01f;
            if (walking)
            {
                appearance.sprite = WalkPose(facing, walkTime);
                float cycleLength = FramesPerDirection / WalkFramesPerSecond;
                walkTime = Mathf.Repeat(walkTime + Time.deltaTime, cycleLength);
            }
            else
            {
                walkTime = 0f;
                appearance.sprite = IdlePose();
            }
        }

        private Facing GetFacing(Vector2 input)
        {
            if (input.x == 0f)
                return input.y > 0f ? Facing.North : Facing.South;
            if (input.y == 0f)
                return input.x > 0f ? Facing.East : Facing.West;

            Facing horizontal = input.x > 0f ? Facing.East : Facing.West;
            Facing vertical = input.y > 0f ? Facing.North : Facing.South;
            return facing == vertical ? vertical : horizontal;
        }
    }
}
