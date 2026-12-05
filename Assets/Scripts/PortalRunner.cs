using UnityEngine;
using UnityEngine.InputSystem;

namespace PupsGame
{
    [System.Serializable]
    internal sealed class PortalAirFrames
    {
        [SerializeField] internal Sprite launch;
        [SerializeField] internal Sprite apex;
        [SerializeField] internal Sprite fall;
        [SerializeField] internal Sprite grip;
        [SerializeField] internal Sprite kick;
        [SerializeField] internal Sprite land;
    }

    internal sealed class PortalRunner : MonoBehaviour
    {
        internal const float RunSpeed = 6f;
        private const float JumpSpeed = 13.2f;
        private const float Gravity = 29f;
        private const float Grace = .12f;

        private readonly ContactPoint2D[] contacts = new ContactPoint2D[12];
        private Rigidbody2D body;
        private SpriteRenderer figure;
        private Sprite idle;
        private Sprite[] walk;
        private PortalAirFrames air;
        private float input;
        private float jumpBuffer;
        private float groundGrace;
        private float detachTime;
        private float wallGrace;
        private float wallNormal;
        private float wallKick;
        private float dashRemaining;
        private float stride;
        private float airborneTime;
        private float landingTime;
        private float grippingTime;
        private bool dashPressed;
        private bool dashEnding;
        private bool flipPressed;
        private bool dashed;
        private bool flipped;
        private bool grounded;
        private bool clinging;
        private int gravity = -1;
        private int facing = 1;

        internal bool Locked { get; set; }
        internal int GravityDirection => gravity;
        internal int Facing => facing;
        internal bool Grounded => grounded;
        internal bool Dashing => dashRemaining > 0;
        internal Vector2 Position => body.position;

        internal void SetUp(Sprite standing, Sprite[] walking, PortalAirFrames airFrames, PhysicsMaterial2D surface)
        {
            idle = standing;
            walk = walking;
            air = airFrames;
            body = gameObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = gameObject.AddComponent<CapsuleCollider2D>();
            collider.size = new Vector2(.52f, 1.46f);
            collider.sharedMaterial = surface;
            figure = new GameObject("Ksyusha sprite").AddComponent<SpriteRenderer>();
            figure.transform.SetParent(transform, false);
            figure.sortingOrder = 10;
            figure.sprite = idle;
        }

        internal void Respawn(Vector2 point)
        {
            body.position = point;
            transform.position = point;
            body.linearVelocity = Vector2.zero;
            gravity = -1;
            facing = 1;
            dashed = flipped = grounded = clinging = flipPressed = dashPressed = dashEnding = false;
            jumpBuffer = groundGrace = wallGrace = wallKick = dashRemaining = detachTime = 0f;
            airborneTime = landingTime = grippingTime = 0f;
        }

        private void Update()
        {
            if (GameMenu.BlocksGameplayInput)
                return;

            var keys = Keyboard.current;
            if (keys == null || Locked)
                return;

            bool left = keys.aKey.isPressed || keys.leftArrowKey.isPressed;
            bool right = keys.dKey.isPressed || keys.rightArrowKey.isPressed;
            input = (right ? 1f : 0f) - (left ? 1f : 0f);
            if (keys.spaceKey.wasPressedThisFrame)
                jumpBuffer = Grace;
            dashPressed |= keys.leftShiftKey.wasPressedThisFrame || keys.rightShiftKey.wasPressedThisFrame;
            flipPressed |= keys.fKey.wasPressedThisFrame;
        }

        private void FixedUpdate()
        {
            if (Locked)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            float dt = Time.fixedDeltaTime;
            detachTime -= dt;
            Rigidbody2D support = null;
            float bestSupport = .52f;
            bool touchingWall = false;
            grounded = false;
            int count = body.GetContacts(contacts);
            for (int i = 0; i < count; i++)
            {
                ContactPoint2D contact = contacts[i];
                float floorNormal = -gravity * contact.normal.y;
                if (floorNormal > bestSupport && detachTime <= 0f)
                {
                    bestSupport = floorNormal;
                    grounded = true;
                    support = contact.otherRigidbody == body ? contact.rigidbody : contact.otherRigidbody;
                }
                if (Mathf.Abs(contact.normal.x) > .88f && Mathf.Abs(contact.normal.y) < .35f)
                {
                    touchingWall = true;
                    wallNormal = Mathf.Sign(contact.normal.x);
                }
            }

            if (grounded)
            {
                groundGrace = Grace;
                dashed = flipped = false;
                dashRemaining = 0f;
            }
            else
                groundGrace -= dt;

            wallGrace = touchingWall ? Grace : wallGrace - dt;
            wallKick -= dt;
            if (input != 0f && wallKick <= 0f && dashRemaining <= 0f)
                facing = (int)input;

            Vector2 carry = support != null && support.TryGetComponent(out PortalPlatformMotion platform)
                ? platform.CarryVelocity(body.position + Vector2.up * gravity * .72f)
                : Vector2.zero;
            Vector2 velocity = body.linearVelocity;
            if (dashEnding)
            {
                velocity.x = Mathf.Clamp(velocity.x, -RunSpeed, RunSpeed);
                dashEnding = false;
            }

            if (flipPressed && !flipped)
            {
                gravity = -gravity;
                flipped = true;
                grounded = false;
                groundGrace = wallGrace = dashRemaining = 0f;
                detachTime = .08f;
                carry = Vector2.zero;
                velocity.y = gravity * 3f;
            }
            flipPressed = false;

            clinging = !grounded && touchingWall && wallKick <= 0f && input * wallNormal < 0f;
            float targetX = input * RunSpeed + carry.x;
            if (wallKick <= 0f)
                velocity.x = Mathf.MoveTowards(velocity.x, targetX, (grounded ? 68f : 54f) * dt);

            velocity.y = grounded ? carry.y + gravity * 2f
                : gravity * Mathf.Clamp(gravity * velocity.y + Gravity * dt, -18f, clinging ? 1.45f : 20f);

            bool jumped = jumpBuffer > 0f && (groundGrace > 0f || (wallGrace > 0f && wallKick <= 0f));
            if (jumped)
            {
                if (groundGrace <= 0f)
                {
                    facing = (int)wallNormal;
                    velocity = new Vector2(facing * 8.5f, -gravity * 14.8f);
                    wallKick = .21f;
                    wallGrace = 0f;
                }
                else
                    velocity.y = carry.y - gravity * JumpSpeed;

                jumpBuffer = groundGrace = dashRemaining = 0f;
                detachTime = .08f;
                grounded = clinging = false;
            }

            if (dashPressed && !grounded && !dashed && !jumped)
            {
                dashed = true;
                dashRemaining = .19f;
                clinging = false;
            }
            dashPressed &= jumped;
            if (dashRemaining > 0f)
            {
                velocity = new Vector2(facing * 22f, 0f);
                dashRemaining -= dt;
                dashEnding = dashRemaining <= 0f;
            }
            landingTime = Mathf.Max(0, landingTime - dt);
            if (grounded)
            {
                if (airborneTime > .16f)
                    landingTime = .11f;
                airborneTime = 0f;
            }
            else
            {
                landingTime = 0f;
                airborneTime += dt;
            }
            grippingTime = clinging ? grippingTime + dt : 0f;
            jumpBuffer -= dt;
            body.linearVelocity = velocity;
        }

        private void LateUpdate()
        {
            float speed = Mathf.Abs(body.linearVelocityX);
            float verticalSpeed = -gravity * body.linearVelocityY;
            stride += speed * Time.deltaTime * 1.9f;
            Sprite pose;
            int direction = facing;
            Vector3 offset = Vector3.zero;
            Vector3 scale = Vector3.one;
            if (clinging)
            {
                pose = air.grip;
                direction = -(int)wallNormal;
                // The grip sprite is anchored at the palms, flush with the side of the capsule.
                offset.x = direction * .26f;
                scale.y = Mathf.Lerp(.94f, 1f, Mathf.Clamp01(grippingTime / .10f));
            }
            else if (grounded)
            {
                pose = landingTime > 0f ? air.land : input != 0f && speed > .45f
                    ? walk[(int)stride % walk.Length] : idle;
                offset.y = gravity * .73f;
            }
            else if (Dashing || wallKick > .07f)
                pose = air.kick;
            else if (verticalSpeed > 5f)
                pose = air.launch;
            else if (verticalSpeed < -3f)
                pose = air.fall;
            else
                pose = air.apex;

            figure.sprite = pose;
            figure.flipX = direction < 0;
            figure.flipY = gravity > 0;
            figure.color = Dashing ? new Color(.86f, .78f, 1f) : Color.white;
            figure.transform.localPosition = offset;
            figure.transform.localScale = scale;
        }
    }
}
