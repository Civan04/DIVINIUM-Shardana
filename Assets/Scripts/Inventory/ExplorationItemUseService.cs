using System;
using DiviniumShardana.Combat;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Inventory
{
    public enum ExplorationItemUseResult
    {
        Success,
        ItemUnavailable,
        NotUsableInExploration,
        InvalidTarget,
        TargetAtFullHealth,
        TargetDefeated,
        NoRemovableStatus,
        MaximumLevel,
        RestrictedTarget,
        UnsupportedEffect
    }

    public static class ExplorationItemUseService
    {
        public static ExplorationItemUseResult Evaluate(
            ConsumableItemDefinition item,
            string targetCharacterId,
            InventorySaveComponent inventory,
            PartyRosterComponent party)
        {
            if (item == null || inventory == null || !inventory.HasItem(item.ItemId))
            {
                return ExplorationItemUseResult.ItemUnavailable;
            }
            if (!item.CanUseIn(ItemUsageContext.Exploration))
            {
                return ExplorationItemUseResult.NotUsableInExploration;
            }
            if (party == null)
            {
                return ExplorationItemUseResult.InvalidTarget;
            }

            if (item.Target == ItemTarget.AllPartyMembers)
            {
                return EvaluateAllPartyMembers(item, party);
            }

            PartyMemberSaveData member = party.FindMember(targetCharacterId);
            if (item.Target != ItemTarget.SinglePartyMember ||
                member == null ||
                !member.isAvailable)
            {
                return ExplorationItemUseResult.InvalidTarget;
            }

            return EvaluateForMember(item, member, party);
        }

        public static ExplorationItemUseResult TryUse(
            ConsumableItemDefinition item,
            string targetCharacterId,
            InventorySaveComponent inventory,
            PartyRosterComponent party)
        {
            ExplorationItemUseResult result = Evaluate(
                item,
                targetCharacterId,
                inventory,
                party);
            if (result != ExplorationItemUseResult.Success)
            {
                return result;
            }

            bool applied = item.Target == ItemTarget.AllPartyMembers
                ? ApplyToAllPartyMembers(item, party)
                : ApplyToMember(item, targetCharacterId, party);
            if (!applied)
            {
                return ExplorationItemUseResult.InvalidTarget;
            }

            return inventory.RemoveItem(item.ItemId, 1)
                ? ExplorationItemUseResult.Success
                : ExplorationItemUseResult.ItemUnavailable;
        }

        private static ExplorationItemUseResult EvaluateAllPartyMembers(
            ConsumableItemDefinition item,
            PartyRosterComponent party)
        {
            ExplorationItemUseResult fallback = ExplorationItemUseResult.InvalidTarget;
            for (int i = 0; i < party.ActiveCharacterIds.Count; i++)
            {
                PartyMemberSaveData member = party.FindMember(party.ActiveCharacterIds[i]);
                if (member == null)
                {
                    continue;
                }

                ExplorationItemUseResult result = EvaluateForMember(item, member, party);
                if (result == ExplorationItemUseResult.Success)
                {
                    return result;
                }
                fallback = result;
            }
            return fallback;
        }

        private static ExplorationItemUseResult EvaluateForMember(
            ConsumableItemDefinition item,
            PartyMemberSaveData member,
            PartyRosterComponent party)
        {
            switch (item.EffectKind)
            {
                case ConsumableEffectKind.HealHealthPercent:
                    if (member.currentHealth <= 0)
                    {
                        return ExplorationItemUseResult.TargetDefeated;
                    }
                    return member.currentHealth >= party.GetMaximumHealth(member)
                        ? ExplorationItemUseResult.TargetAtFullHealth
                        : ExplorationItemUseResult.Success;

                case ConsumableEffectKind.GainLevel:
                    if (string.Equals(
                        member.characterId,
                        "jonah",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return ExplorationItemUseResult.RestrictedTarget;
                    }
                    return member.level >= party.MaximumLevel
                        ? ExplorationItemUseResult.MaximumLevel
                        : ExplorationItemUseResult.Success;

                case ConsumableEffectKind.RemoveOneCommonStatus:
                case ConsumableEffectKind.RemoveAllCommonStatuses:
                    return party.CountPersistentStatuses(
                            member.characterId,
                            StatusDispelGroup.Common, true) > 0
                        ? ExplorationItemUseResult.Success
                        : ExplorationItemUseResult.NoRemovableStatus;

                default:
                    return ExplorationItemUseResult.UnsupportedEffect;
            }
        }

        private static bool ApplyToAllPartyMembers(
            ConsumableItemDefinition item,
            PartyRosterComponent party)
        {
            bool applied = false;
            for (int i = 0; i < party.ActiveCharacterIds.Count; i++)
            {
                string characterId = party.ActiveCharacterIds[i];
                PartyMemberSaveData member = party.FindMember(characterId);
                if (member == null ||
                    EvaluateForMember(item, member, party) != ExplorationItemUseResult.Success)
                {
                    continue;
                }
                applied |= ApplyToMember(item, characterId, party);
            }
            return applied;
        }

        private static bool ApplyToMember(
            ConsumableItemDefinition item,
            string targetCharacterId,
            PartyRosterComponent party)
        {
            PartyMemberSaveData member = party.FindMember(targetCharacterId);
            if (member == null)
            {
                return false;
            }

            switch (item.EffectKind)
            {
                case ConsumableEffectKind.HealHealthPercent:
                    int healing = Mathf.CeilToInt(
                        party.GetMaximumHealth(member) * Mathf.Clamp01(item.EffectValue));
                    return party.Heal(member.characterId, Mathf.Max(1, healing)) > 0;

                case ConsumableEffectKind.GainLevel:
                    return party.TryGainLevels(
                        member.characterId,
                        Mathf.Max(1, Mathf.RoundToInt(item.EffectValue)));

                case ConsumableEffectKind.RemoveOneCommonStatus:
                    return party.RemovePersistentStatuses(
                            member.characterId,
                            StatusDispelGroup.Common,
                            false, true) > 0;

                case ConsumableEffectKind.RemoveAllCommonStatuses:
                    return party.RemovePersistentStatuses(
                            member.characterId,
                            StatusDispelGroup.Common,
                            true, true) > 0;

                default:
                    return false;
            }
        }
    }
}
