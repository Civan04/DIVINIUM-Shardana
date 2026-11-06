using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Inventory;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    public enum CombatFeedbackKind { Neutral, Damage, Healing, Support, Energy }

    [DisallowMultipleComponent, DefaultExecutionOrder(250)]
    public sealed class CombatSelectionFeedback : MonoBehaviour
    {
        [SerializeField] private CombatView view;
        [SerializeField] private CombatTargetArrow arrow;
        [SerializeField] private Color neutral = new Color(.95f, .9f, .75f);
        [SerializeField] private Color damage = new Color(1, .5f, .22f);
        [SerializeField] private Color healing = new Color(.35f, .95f, .58f);
        [SerializeField] private Color support = new Color(.45f, .8f, 1);
        [SerializeField] private Color energy = new Color(.65f, .85f, 1);
        [SerializeField, Range(.1f, 1)] private float actorIntensity = .65f;
        [SerializeField, Range(1, 3)] private float actorOutlineWidth = 1;
        [SerializeField, Range(1, 3)] private float recipientOutlineWidth = 1;
        private readonly Dictionary<string, CombatFeedbackKind> recipients = new Dictionary<string, CombatFeedbackKind>();
        private string actorId, arrowTargetId;
        private CombatFeedbackKind actorKind;
        public string ActorId => actorId;
        public string ArrowTargetId => arrowTargetId;
        public IReadOnlyDictionary<string, CombatFeedbackKind> Recipients => recipients;
        public CombatTargetArrow Arrow => arrow;
        public bool HasCoreReferences => view != null && arrow != null;

        public void Configure(CombatView owner, CombatTargetArrow pointer) { view = owner; arrow = pointer; }

        public void Preview(CombatSession session, CombatantState actor, CombatCommandType? command = null,
            TechniqueDefinition technique = null, ConsumableItemDefinition item = null, CombatantState target = null)
        {
            ClearState();
            if (session == null || actor == null || actor.IsDefeated) { Refresh(); return; }
            actorId = actor.RuntimeId; actorKind = Classify(command, technique, item);
            var allies = actor.Side == CombatSide.Party ? session.Party : session.Enemies;
            var enemies = actor.Side == CombatSide.Party ? session.Enemies : session.Party;
            var targets = new List<CombatantState>();
            if (target != null && (technique == null || technique.AllowSelfTarget || target != actor)) targets.Add(target);
            if (technique != null)
            {
                switch (technique.Target)
                {
                    case TechniqueTarget.Self: targets.Add(actor); break;
                    case TechniqueTarget.AllAllies: targets.AddRange(allies.Where(a => !a.IsDefeated)); break;
                    case TechniqueTarget.AllEnemies: targets.AddRange(enemies.Where(a => !a.IsDefeated)); break;
                    case TechniqueTarget.AllCombatants: targets.AddRange(allies.Concat(enemies).Where(a => !a.IsDefeated)); break;
                }
                if (technique.HasDirectDamage) AddRecipients(targets, CombatFeedbackKind.Damage);
                foreach (var effect in technique.Effects)
                {
                    IEnumerable<CombatantState> affected = targets;
                    switch (effect.Recipient)
                    {
                        case TechniqueEffectRecipient.Actor: affected = new[] { actor }; break;
                        case TechniqueEffectRecipient.AllAllies: affected = allies.Where(a => !a.IsDefeated); break;
                        case TechniqueEffectRecipient.AllEnemies: affected = enemies.Where(a => !a.IsDefeated); break;
                        case TechniqueEffectRecipient.AllAlliesIncludingDefeated: affected = allies; break;
                    }
                    if (effect.EffectKind == TechniqueEffectKind.AnalyzeFormation) affected = enemies.Where(a => !a.IsDefeated);
                    AddRecipients(affected.Where(a => !effect.ExcludeActor || a != actor), ClassifyEffect(effect.EffectKind));
                }
            }
            else if (item != null)
            {
                if (item.Target == ItemTarget.AllPartyMembers)
                    targets.AddRange(allies.Where(a => item.EffectKind == ConsumableEffectKind.ReviveHealthPercent ? a.IsDefeated : !a.IsDefeated));
                AddRecipients(targets, actorKind);
            }
            else if (command == CombatCommandType.Attack || command == CombatCommandType.Heal)
                AddRecipients(targets, actorKind);
            if (target != null && target != actor && recipients.ContainsKey(target.RuntimeId) &&
                !IsArea(technique, item)) arrowTargetId = target.RuntimeId;
            Refresh();
        }

        public void Executing(CombatActionSelection action, IReadOnlyList<CombatEvent> events)
        {
            ClearState();
            if (action == null || !events.Any(e => e.Kind == CombatEventKind.Action)) { Refresh(); return; }
            actorId = action.ActorRuntimeId; actorKind = Classify(action.Command, action.Technique, action.Item);
            var primary = new HashSet<string>();
            foreach (var e in events)
            {
                if (string.IsNullOrEmpty(e.TargetRuntimeId)) continue;
                CombatFeedbackKind kind;
                switch (e.Kind)
                {
                    case CombatEventKind.Damage:
                    case CombatEventKind.Miss: kind = CombatFeedbackKind.Damage; break;
                    case CombatEventKind.Healing: kind = CombatFeedbackKind.Healing; break;
                    case CombatEventKind.Energy:
                        if (e.Amount <= 0 || action.Command != CombatCommandType.Item && action.Command != CombatCommandType.Technique) continue;
                        kind = CombatFeedbackKind.Energy; break;
                    case CombatEventKind.Modifier:
                    case CombatEventKind.Barrier:
                    case CombatEventKind.StatusApplied:
                    case CombatEventKind.StatusRemoved: kind = actorKind == CombatFeedbackKind.Healing ? actorKind : CombatFeedbackKind.Support; break;
                    default: continue;
                }
                AddRecipient(e.TargetRuntimeId, kind);
                if (e.TargetRuntimeId != actorId && (e.Kind == CombatEventKind.Damage || e.Kind == CombatEventKind.Healing ||
                    e.Kind == CombatEventKind.Miss || action.TargetRuntimeIds.Contains(e.TargetRuntimeId)))
                    primary.Add(e.TargetRuntimeId);
            }
            if (primary.Count == 1 && !IsArea(action.Technique, action.Item)) arrowTargetId = primary.First();
            Refresh();
        }

        public static CombatFeedbackKind Classify(CombatCommandType? command, TechniqueDefinition technique = null, ConsumableItemDefinition item = null)
        {
            if (technique != null)
            {
                if (technique.HasDirectDamage) return CombatFeedbackKind.Damage;
                if (technique.Effects.Any(e => ClassifyEffect(e.EffectKind) == CombatFeedbackKind.Healing)) return CombatFeedbackKind.Healing;
                if (technique.Effects.Any(e => e.EffectKind == TechniqueEffectKind.RestoreEnergy)) return CombatFeedbackKind.Energy;
                return CombatFeedbackKind.Support;
            }
            if (item != null)
                return item.EffectKind == ConsumableEffectKind.RestoreEnergy ? CombatFeedbackKind.Energy :
                    item.EffectKind == ConsumableEffectKind.ApplyStatus ? CombatFeedbackKind.Support : CombatFeedbackKind.Healing;
            return command == CombatCommandType.Attack ? CombatFeedbackKind.Damage : command == CombatCommandType.Heal ? CombatFeedbackKind.Healing :
                command == CombatCommandType.Defend || command == CombatCommandType.Dodge || command == CombatCommandType.Technique
                    ? CombatFeedbackKind.Support : CombatFeedbackKind.Neutral;
        }

        private static CombatFeedbackKind ClassifyEffect(TechniqueEffectKind effect) =>
            effect == TechniqueEffectKind.Heal || effect == TechniqueEffectKind.Revive ||
            effect == TechniqueEffectKind.RemoveOneCommonStatus || effect == TechniqueEffectKind.RemoveAllCommonStatuses ||
            effect == TechniqueEffectKind.RemoveOneControlStatus || effect == TechniqueEffectKind.RemoveAllControlStatuses
            || effect == TechniqueEffectKind.RemoveCommonNegativeModifier
                ? CombatFeedbackKind.Healing : effect == TechniqueEffectKind.RestoreEnergy ? CombatFeedbackKind.Energy : CombatFeedbackKind.Support;

        private static bool IsArea(TechniqueDefinition technique, ConsumableItemDefinition item) =>
            item != null && item.Target == ItemTarget.AllPartyMembers || technique != null &&
            (technique.Target == TechniqueTarget.AllAllies || technique.Target == TechniqueTarget.AllEnemies || technique.Target == TechniqueTarget.AllCombatants);

        private void AddRecipients(IEnumerable<CombatantState> values, CombatFeedbackKind kind)
        { foreach (var actor in values) AddRecipient(actor.RuntimeId, kind); }
        private void AddRecipient(string id, CombatFeedbackKind kind)
        {
            if (!recipients.TryGetValue(id, out var previous) || previous != CombatFeedbackKind.Damage &&
                (previous != CombatFeedbackKind.Healing || kind == CombatFeedbackKind.Damage)) recipients[id] = kind;
        }

        public Color ColorFor(CombatFeedbackKind kind) => kind == CombatFeedbackKind.Damage ? damage : kind == CombatFeedbackKind.Healing ? healing :
            kind == CombatFeedbackKind.Support ? support : kind == CombatFeedbackKind.Energy ? energy : neutral;

        public void Clear() { ClearState(); Refresh(); }
        private void ClearState() { actorId = arrowTargetId = null; recipients.Clear(); arrow?.Hide(); }
        private void OnDisable() { Clear(); }
        private void LateUpdate() { if (HasCoreReferences) Refresh(); }

        public void Refresh()
        {
            if (!HasCoreReferences) return;
            CombatStageActorView source = null, target = null;
            bool visible = view.root.activeInHierarchy;
            foreach (var slot in view.ActiveStageSlots)
            {
                bool active = visible && slot.gameObject.activeInHierarchy;
                bool receiver = active && recipients.TryGetValue(slot.RuntimeId ?? string.Empty, out _);
                bool caster = active && !string.IsNullOrEmpty(actorId) && slot.RuntimeId == actorId;
                Color tint = receiver ? ColorFor(recipients[slot.RuntimeId]) : ColorFor(actorKind);
                tint.a = receiver ? 1 : actorIntensity;
                slot.SetOutline(caster || receiver, tint, receiver ? recipientOutlineWidth : actorOutlineWidth);
                if (caster) source = slot;
                if (active && slot.RuntimeId == arrowTargetId) target = slot;
            }
            if (source == null || target == null || source == target) { arrow.Hide(); return; }
            var canvas = view.GetComponent<Canvas>();
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 from = source.ScreenTop(uiCamera), to = target.ScreenTop(uiCamera);
            from += Vector2.up * 8; to += Vector2.up * 8;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(arrow.rectTransform, from, uiCamera, out var localFrom) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(arrow.rectTransform, to, uiCamera, out var localTo)) { arrow.Hide(); return; }
            Color color = ColorFor(recipients[arrowTargetId]);
            arrow.Show(localFrom, localTo, color);
        }
    }
}
