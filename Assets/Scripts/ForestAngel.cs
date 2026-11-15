using System.Collections.Generic;
using UnityEngine;

namespace PupsGame
{
    public sealed class ForestAngel : MonoBehaviour
    {
        private const float CatchDistance = .68f;
        private const float ContactTolerance = .05f;
        private const float ExitGraceSeconds = 2.5f;
        private const float ChaseMusicViewportMargin = .15f;

        [SerializeField] private ForestQuest quest;
        [SerializeField] private TopDownMovement player;
        [SerializeField] private SpriteRenderer forestFloor;
        [SerializeField] private SpriteRenderer appearance;
        [SerializeField] private Camera sceneCamera;
        [SerializeField] private BoxCollider2D footprint;
        [SerializeField] private Sprite chaseSouth, chaseWest, chaseEast, chaseNorth;
        [SerializeField, Min(0)] private float reactionDelay = 1f;
        [SerializeField, Min(1)] private float speedMultiplier = 1.25f;
        [SerializeField, Min(0)] private float entranceBlockWidth;

        private readonly List<Vector2> route = new();
        private readonly RaycastHit2D[] hits = new RaycastHit2D[16];
        private readonly Collider2D[] overlaps = new Collider2D[8];
        private ContactFilter2D solids;
        private Collider2D playerCollider;
        private ForestAngelPath navigation;
        private Sprite stillPose;
        private Vector3 stillScale;
        private Vector2 footprintOffset, footprintSize;
        private float unseenTime, nextSearch;
        private float resumeAfterExit;

        private void Awake()
        {
            stillPose = appearance.sprite;
            stillScale = appearance.transform.localScale;
            playerCollider = player.GetComponent<Collider2D>();
            solids = new ContactFilter2D { useTriggers = false };
            footprintOffset = (Vector2)(footprint.transform.position - transform.position) + footprint.offset;
            footprintSize = footprint.size + Vector2.one * .04f;
            navigation = new ForestAngelPath(forestFloor.bounds, CanRoute);
            if (entranceBlockWidth > footprint.size.x)
                footprint.size = new Vector2(entranceBlockWidth, footprint.size.y);
        }

        internal void RefreshObstacles()
        {
            navigation?.ClearObstacles();
            route.Clear();
            nextSearch = 0f;
        }

        internal void RelocateAfterRoomExit(Vector2 exit)
        {
            resumeAfterExit = Time.time + ExitGraceSeconds;
            unseenTime = 0f;
            SetPose(stillPose);
            RefreshObstacles();
            Physics2D.SyncTransforms();

            const int attempts = 20;
            float angle = Random.Range(0f, Mathf.PI * 2f);
            for (int i = 0; i < attempts; i++, angle += Mathf.PI * 2f / attempts)
            {
                Vector2 candidate = exit + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(12f, 20f);
                Bounds candidateBounds = appearance.bounds;
                candidateBounds.center += (Vector3)candidate - transform.position;
                Vector3 bottomLeft = sceneCamera.WorldToViewportPoint(candidateBounds.min);
                Vector3 topRight = sceneCamera.WorldToViewportPoint(candidateBounds.max);
                bool overlapsView = bottomLeft.x < 1.1f && topRight.x > -.1f &&
                    bottomLeft.y < 1.1f && topRight.y > -.1f;
                if (overlapsView || !forestFloor.bounds.Contains(candidate) || !CanTravel(candidate, candidate) ||
                    !navigation.Find(candidate, exit, route))
                    continue;

                footprint.size = footprintSize - Vector2.one * .04f;
                transform.position = candidate;
                Physics2D.SyncTransforms();
                break;
            }
            route.Clear();
        }

        private void FixedUpdate()
        {
            Vector2 origin = transform.position;
            Vector2 target = quest.AngelTarget;
            if (LocationTransition.IsActive || Time.time < resumeAfterExit)
                return;

            bool outdoors = quest.PlayerIsOutdoors;
            bool sheltered = outdoors && quest.IsLanternSafe(target);
            if (outdoors && !sheltered)
            {
                ColliderDistance2D contact = footprint.Distance(playerCollider);
                if (contact.isValid && contact.distance <= ContactTolerance)
                {
                    quest.RestartAfterAngelCatch();
                    return;
                }
            }

            if (!quest.AngelCanMove || IsWatched(origin, target))
            {
                unseenTime = 0f;
                SetPose(stillPose);
                return;
            }

            unseenTime += Time.fixedDeltaTime;
            if (unseenTime < reactionDelay)
                return;

            Vector2 separation = target - origin;
            float stopDistance = outdoors ? CatchDistance : .34f;
            if (separation.sqrMagnitude <= stopDistance * stopDistance && HasClearLine(origin, target))
            {
                if (outdoors && !sheltered)
                    quest.RestartAfterAngelCatch();
                return;
            }

            // Aim inside the catch radius so rounding at the stopping point cannot prevent a catch.
            float approachDistance = Mathf.Min(separation.magnitude, stopDistance - .02f);
            Vector2 destination = target - separation.normalized * approachDistance;
            if (!TryGetLeg(origin, destination, out Vector2 leg) &&
                !FindWaypoint(origin, target, out leg))
                return;

            Vector2 next = Vector2.MoveTowards(origin, leg, player.Speed * speedMultiplier * Time.fixedDeltaTime);
            if (sheltered &&
                separation.sqrMagnitude < 25f && quest.IsLanternSafe(next) &&
                (target - next).sqrMagnitude < separation.sqrMagnitude)
                return;

            if (next == origin)
                return;

            // Block the entrance on arrival, then use the normal footprint during pursuit.
            if (footprint.size.x == entranceBlockWidth)
                footprint.size = footprintSize - Vector2.one * .04f;
            transform.position = next;
            Vector2 heading = next - origin;
            SetPose(heading.x < 0f ? chaseWest : heading.x > 0f ? chaseEast :
                heading.y > 0f ? chaseNorth : chaseSouth);

            if (outdoors && !sheltered && (target - next).sqrMagnitude <= CatchDistance * CatchDistance &&
                HasClearLine(next, target))
                quest.RestartAfterAngelCatch();
        }

        private void LateUpdate()
        {
            Vector3 screen = sceneCamera.WorldToViewportPoint(appearance.bounds.center);
            bool inMusicRange = screen.z > 0f &&
                screen.x >= -ChaseMusicViewportMargin && screen.x <= 1f + ChaseMusicViewportMargin &&
                screen.y >= -ChaseMusicViewportMargin && screen.y <= 1f + ChaseMusicViewportMargin;
            quest.SetAngelChaseMusic(quest.PlayerIsOutdoors && inMusicRange);
        }

        private bool IsWatched(Vector2 origin, Vector2 target)
        {
            if (!quest.PlayerIsOutdoors)
                return false;

            Vector3 screen = sceneCamera.WorldToViewportPoint(appearance.bounds.center);
            if (screen.z <= 0f || screen.x < 0f || screen.x > 1f || screen.y < 0f || screen.y > 1f)
                return false;

            Vector2 toAngel = origin - target;
            if (Vector2.Dot(player.LookDirection, toAngel.normalized) < .5f)
                return false;

            return HasClearLine(origin, target);
        }

        private bool HasClearLine(Vector2 origin, Vector2 target)
        {
            int count = Physics2D.Linecast(target + Vector2.up * .17f, origin + footprintOffset, solids, hits);
            return !HasObstacle(count);
        }

        private bool FindWaypoint(Vector2 origin, Vector2 target, out Vector2 waypoint)
        {
            if (Time.fixedTime >= nextSearch)
            {
                nextSearch = Time.fixedTime + .35f;
                navigation.Find(origin, target, route);
            }

            for (int i = 0; i < route.Count; i++)
            {
                if ((route[i] - origin).sqrMagnitude < .000001f || !TryGetLeg(origin, route[i], out waypoint))
                    continue;
                return true;
            }

            waypoint = origin;
            return false;
        }

        private bool CanRoute(Vector2 from, Vector2 to) => TryGetLeg(from, to, out _);

        private bool TryGetLeg(Vector2 from, Vector2 to, out Vector2 leg)
        {
            leg = to;
            if (from.x == to.x || from.y == to.y)
                return CanTravel(from, to);

            Vector2 horizontal = new(to.x, from.y);
            Vector2 vertical = new(from.x, to.y);
            bool horizontalFirst = Mathf.Abs(to.x - from.x) >= Mathf.Abs(to.y - from.y);
            leg = horizontalFirst ? horizontal : vertical;
            if (CanTravel(from, leg) && CanTravel(leg, to))
                return true;

            leg = horizontalFirst ? vertical : horizontal;
            return CanTravel(from, leg) && CanTravel(leg, to);
        }

        private bool CanTravel(Vector2 from, Vector2 to)
        {
            if (from == to)
            {
                int count = Physics2D.OverlapBox(from + footprintOffset, footprintSize, 0f, solids, overlaps);
                for (int i = 0; i < count; i++)
                    if (IsObstacle(overlaps[i]))
                        return false;
                return true;
            }

            Vector2 delta = to - from;
            int hitCount = Physics2D.BoxCast(from + footprintOffset, footprintSize, 0f, delta.normalized, solids, hits, delta.magnitude);
            return !HasObstacle(hitCount);
        }

        private bool HasObstacle(int count)
        {
            for (int i = 0; i < count; i++)
                if (IsObstacle(hits[i].collider))
                    return true;
            return false;
        }

        private bool IsObstacle(Collider2D collider) => collider != footprint && collider != playerCollider;

        private void SetPose(Sprite sprite)
        {
            sprite ??= stillPose;
            if (appearance.sprite == sprite)
                return;

            appearance.sprite = sprite;
            float scale = stillPose.bounds.size.y / sprite.bounds.size.y;
            appearance.transform.localScale = new Vector3(stillScale.x * scale, stillScale.y * scale, stillScale.z);
        }
    }
}

