using System.Collections.Generic;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Party
{
    [DisallowMultipleComponent]
    public sealed class CompanionFollower : MonoBehaviour
    {
        [SerializeField] private string characterId = "jonah";
        [SerializeField] private PartyRosterComponent party;
        [SerializeField] private PlayerMotor leader;
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private GameProgressSaveComponent progress;
        [SerializeField] private string hideAfterFlag;
        [SerializeField, Min(.5f)] private float followingDistance = 1.25f;
        [SerializeField, Min(3f)] private float recoveryDistance = 8f;
        [SerializeField, Min(.1f)] private float radius = .24f;
        private readonly List<Vector3> trail = new List<Vector3>();
        private readonly Dictionary<Collider, bool> originalTriggers = new Dictionary<Collider, bool>();
        private readonly Dictionary<Collider, bool> originalEnabled = new Dictionary<Collider, bool>();
        private Vector3 previousLeader;
        private bool following;
        private bool restorePending;
        private Object actionOwner;
        private NpcDialogueInteractable dialogue;

        public string CharacterId => characterId;
        public bool IsFollowing => following;
        public bool IsPerformingAction => actionOwner != null;
        public bool IsAvailable => party != null && party.FindMember(characterId)?.isAvailable == true &&
            (progress == null || string.IsNullOrEmpty(hideAfterFlag) || !progress.HasFlag(hideAfterFlag));
        public PlayerSpritePresenter Presenter => GetComponentInChildren<PlayerSpritePresenter>(true);

        public void Configure(string id, PartyRosterComponent roster, PlayerMotor target, GameObject visual,
            GameProgressSaveComponent storyProgress = null, string hiddenAfter = null)
        {
            if (party != null) party.Changed -= OnRosterChanged;
            characterId = id; party = roster; leader = target; visualRoot = visual;
            progress = storyProgress; hideAfterFlag = hiddenAfter;
            if (isActiveAndEnabled && party != null) party.Changed += OnRosterChanged;
            restorePending = true;
        }

        private void OnEnable()
        {
            if (party != null) party.Changed += OnRosterChanged;
            dialogue = GetComponent<NpcDialogueInteractable>();
            foreach (var collider in GetComponentsInChildren<Collider>(true))
                if (!originalTriggers.ContainsKey(collider))
                { originalTriggers.Add(collider, collider.isTrigger); originalEnabled.Add(collider, collider.enabled); }
            restorePending = true;
        }

        private void OnDisable()
        {
            if (party != null) party.Changed -= OnRosterChanged;
            foreach (var pair in originalTriggers) if (pair.Key != null)
            { pair.Key.isTrigger = pair.Value; pair.Key.enabled = originalEnabled[pair.Key]; }
            actionOwner = null; trail.Clear(); following = false;
            Presenter?.ClearPose();
        }

        private void OnRosterChanged() { if (GameSaveSession.IsRestoring) restorePending = true; }

        private void Update()
        {
            if (!GameSaveSession.IsGameplayReady || GameSaveSession.IsRestoring || leader == null || party == null) return;
            var member = party.FindMember(characterId);
            bool retired = progress != null && !string.IsNullOrEmpty(hideAfterFlag) && progress.HasFlag(hideAfterFlag);
            bool available = member?.isAvailable == true && !retired;
            bool visible = (member == null || available) && !retired && !CombatController.IsCombatActive;
            if (visualRoot != null && visualRoot.activeSelf != visible) visualRoot.SetActive(visible);
            if (dialogue != null) dialogue.enabled = visible;
            foreach (var pair in originalTriggers)
                if (pair.Key != null)
                {
                    pair.Key.enabled = visible && originalEnabled[pair.Key];
                    pair.Key.isTrigger = available || pair.Value;
                }
            if (!available)
            { following = false; trail.Clear(); restorePending = false; previousLeader = leader.transform.position; return; }
            if (!following)
            {
                following = true;
                if (restorePending) PlaceNearLeader();
                ResetTrail();
            }
            else if (restorePending || Vector3.Distance(previousLeader, leader.transform.position) > 6f ||
                (actionOwner == null && Vector3.Distance(transform.position, leader.transform.position) > recoveryDistance))
            {
                PlaceNearLeader(); ResetTrail();
            }
            restorePending = false;
            previousLeader = leader.transform.position;
            if (actionOwner != null || !PlayerInputReader.CanReadGameplayInput || DialogueController.IsDialogueActive || CombatController.IsCombatActive) return;
            Vector3 end = trail[trail.Count - 1];
            if (TrailDistance(end, leader.transform.position) > .1f && trail.Count < 1024) trail.Add(leader.transform.position);
            float length = 0f;
            for (int i = 1; i < trail.Count; i++) length += TrailDistance(trail[i - 1], trail[i]);
            float speed = (leader.IsRunning ? leader.RunSpeed : leader.WalkSpeed) + 1f;
            float budget = Mathf.Min(speed * Time.deltaTime, Mathf.Max(0, length - followingDistance));
            while (budget > .0001f && trail.Count > 1)
            {
                Vector3 target = trail[1];
                float distance = TrailDistance(transform.position, target);
                if (distance < .06f) { trail.RemoveAt(0); trail[0] = transform.position; continue; }
                float step = Mathf.Min(budget, Mathf.Min(distance, .12f));
                target.y = transform.position.y;
                if (!MoveSafely(Vector3.MoveTowards(transform.position, target, step))) break;
                trail[0] = transform.position;
                budget -= step;
            }
        }

        // The motor steps up before moving forward. Ground() owns height; a vertical-only
        // trail sample must not trap the follower below an unreachable waypoint.
        private static float TrailDistance(Vector3 a, Vector3 b) =>
            Vector2.Distance(new Vector2(a.x,a.z), new Vector2(b.x,b.z));

        private void ResetTrail()
        {
            trail.Clear(); trail.Add(transform.position);
            if (leader != null) { trail.Add(leader.transform.position); previousLeader = leader.transform.position; }
        }

        private bool Ignore(Collider collider) => collider.transform.IsChildOf(transform) ||
            (leader != null && collider.transform.IsChildOf(leader.transform));

        private bool Ground(Vector3 point, out Vector3 grounded)
        {
            grounded = point;
            float closest = float.PositiveInfinity;
            bool found = false;
            foreach (var hit in Physics.RaycastAll(point + Vector3.up, Vector3.down, 2.5f, ~0, QueryTriggerInteraction.Ignore))
                if (!Ignore(hit.collider) && hit.normal.y > .65f && hit.distance < closest)
                {
                    closest = hit.distance; grounded.y = hit.point.y + .015f; found = true;
                }
            return found;
        }

        private bool Clear(Vector3 point)
        {
            foreach (var collider in Physics.OverlapCapsule(point + Vector3.up * .35f, point + Vector3.up * 1.25f,
                radius, ~0, QueryTriggerInteraction.Ignore)) if (!Ignore(collider)) return false;
            return true;
        }

        private bool MoveSafely(Vector3 point)
        {
            if (!Ground(point, out var grounded) || Mathf.Abs(grounded.y - transform.position.y) > .4f) return false;
            Vector3 offset = Vector3.ProjectOnPlane(grounded - transform.position, Vector3.up);
            if (offset.sqrMagnitude > .000001f)
                foreach (var hit in Physics.CapsuleCastAll(transform.position + Vector3.up * .35f,
                    transform.position + Vector3.up * 1.25f, radius, offset.normalized, offset.magnitude + .025f,
                    ~0, QueryTriggerInteraction.Ignore))
                    if (!Ignore(hit.collider) && hit.normal.y < .65f) return false;
            transform.position = grounded;
            return true;
        }

        private void PlaceNearLeader()
        {
            if (leader == null) return;
            foreach (var direction in new[] { -leader.transform.forward, leader.transform.right,
                -leader.transform.right, leader.transform.forward, Vector3.zero })
            {
                var point = leader.transform.position + direction * followingDistance;
                if (Ground(point, out var grounded) && Mathf.Abs(grounded.y - leader.transform.position.y) < .45f && Clear(grounded))
                { transform.position = grounded; return; }
            }
        }

        public bool TryBeginAction(Object owner)
        {
            if (owner == null || actionOwner != null || !IsAvailable || leader == null) return false;
            actionOwner = owner;
            return true;
        }

        public bool MoveForAction(Object owner, Vector3 target, float deltaTime)
        {
            if (owner != actionOwner || !IsAvailable) return false;
            MoveSafely(Vector3.MoveTowards(transform.position, target, 3.5f * deltaTime));
            return Vector3.ProjectOnPlane(transform.position - target, Vector3.up).sqrMagnitude < .01f;
        }

        public void EndAction(Object owner)
        {
            if (actionOwner != owner) return;
            actionOwner = null; Presenter?.ClearPose(); ResetTrail();
        }
    }
}
