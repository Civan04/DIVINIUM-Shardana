using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEngine;

namespace DiviniumShardana.SaveSystem
{
    public enum GameSaveRestorePhase { Data, Placement, Presentation }

    [AttributeUsage(AttributeTargets.Class, Inherited = true)]
    public sealed class GameSaveRestoreOrderAttribute : Attribute
    {
        public GameSaveRestorePhase Phase { get; }
        public int Order { get; }
        public GameSaveRestoreOrderAttribute(GameSaveRestorePhase phase, int order = 0)
        {
            Phase = phase;
            Order = order;
        }
    }

    public sealed class GameSaveRestorePlan
    {
        private static readonly Type[] CoreServices =
        {
            typeof(GameSaveSession), typeof(PlayerSaveComponent), typeof(PlayerMotor),
            typeof(GameProgressSaveComponent), typeof(PartyRosterComponent),
            typeof(InventorySaveComponent), typeof(QuestLogSaveComponent),
            typeof(CheckpointService), typeof(DialogueSaveComponent),
            typeof(ExplorationStateSaveComponent)
        };
        private static readonly Type[] UniqueServices =
        {
            typeof(GameSaveSession), typeof(PlayerMotor), typeof(PlayerInputReader),
            typeof(MapSystemController), typeof(WorldEnvironmentController),
            typeof(StoryFlowController)
        };
        public IReadOnlyList<MonoBehaviour> Participants { get; }

        private GameSaveRestorePlan(List<MonoBehaviour> participants)
        {
            Participants = participants;
        }

        public static bool TryBuild(IEnumerable<MonoBehaviour> behaviours, bool requireCore,
            out GameSaveRestorePlan plan, out string error)
        {
            plan = null;
            error = null;
            MonoBehaviour[] all = behaviours.Where(item => item != null).ToArray();
            List<MonoBehaviour> participants = all.Where(item => item is IGameSaveParticipant).ToList();
            foreach (IGrouping<Type, MonoBehaviour> group in all.GroupBy(item => item.GetType()))
            {
                if ((typeof(IGameSaveParticipant).IsAssignableFrom(group.Key) ||
                    UniqueServices.Contains(group.Key)) && group.Count() > 1)
                {
                    error = "Duplicate save/service owner: " + group.Key.Name;
                    return false;
                }
            }
            foreach (MonoBehaviour participant in participants)
            {
                if (GetOrder(participant) == null)
                {
                    error = "Missing restore order: " + participant.GetType().Name;
                    return false;
                }
                if (!participant.isActiveAndEnabled)
                {
                    error = "Inactive save owner: " + participant.GetType().Name;
                    return false;
                }
            }
            if (all.Any(item => UniqueServices.Contains(item.GetType()) && !item.isActiveAndEnabled))
            {
                error = "An inactive scene service cannot complete initialization.";
                return false;
            }
            if (requireCore)
            {
                foreach (Type required in CoreServices)
                {
                    if (!all.Any(item => required.IsInstanceOfType(item) && item.isActiveAndEnabled))
                    {
                        error = "Missing active scene service: " + required.Name;
                        return false;
                    }
                }
                if (!HasPartner<StoryFlowController, StoryFlowStateSaveComponent>(all) ||
                    !HasPartner<WorldEnvironmentController, WorldEnvironmentSaveComponent>(all) ||
                    !HasPartner<MapSystemController, MapDiscoverySaveComponent>(all))
                {
                    error = "A scene controller has no active save owner.";
                    return false;
                }
            }
            participants.Sort((left, right) =>
            {
                GameSaveRestoreOrderAttribute a = GetOrder(left), b = GetOrder(right);
                int result = a.Phase.CompareTo(b.Phase);
                if (result == 0) result = a.Order.CompareTo(b.Order);
                return result != 0 ? result : string.CompareOrdinal(left.GetType().FullName, right.GetType().FullName);
            });
            plan = new GameSaveRestorePlan(participants);
            return true;
        }

        public static GameSaveRestoreOrderAttribute GetOrder(MonoBehaviour participant) =>
            (GameSaveRestoreOrderAttribute)Attribute.GetCustomAttribute(
                participant.GetType(), typeof(GameSaveRestoreOrderAttribute));

        private static bool HasPartner<TController, TOwner>(MonoBehaviour[] all)
            where TController : MonoBehaviour where TOwner : MonoBehaviour =>
            !all.Any(item => item is TController) ||
            all.Any(item => item is TOwner && item.isActiveAndEnabled);
    }
}
