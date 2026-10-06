using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Combat;
using UnityEngine;

namespace DiviniumShardana.SaveSystem
{
    // Owners roll back together. Normal commits publish after writing; staged narrative stays under the battle blocker.
    public static class GameSaveCommitCoordinator
    {
        internal const string CommitPrefix = "save.commit.";
        private static List<Action> notifications;
        public static bool IsCommitting => notifications != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => notifications = null;

        public static void Publish(Action notification)
        {
            if (notifications != null) notifications.Add(notification);
            else notification?.Invoke();
        }

        public static bool TryExecute(GameSaveSession session, string commitId,
            IEnumerable<IGameSaveParticipant> participants, Func<bool> apply,
            out string error, UnityEngine.Object savingOwner = null,
            bool recordReceipt = true, Action<GameSaveData> prepareSnapshot = null)
        {
            return Execute(session, commitId, participants, apply, out error, savingOwner,
                recordReceipt, prepareSnapshot, false);
        }

        // Mid-battle narrative stays in memory under the battle's save blocker until its outcome.
        internal static bool TryStageDuringCombat(GameSaveSession session, CombatController combat,
            IEnumerable<IGameSaveParticipant> participants, Func<bool> apply, out string error)
        {
            if (session == null || combat == null || combat.Session == null ||
                combat.Session.Phase == CombatPhase.Inactive || !session.IsSaveBlockedOnlyBy(combat))
            {
                error = "No active battle owns the suspended save.";
                return false;
            }
            return Execute(session, "combat_narrative", participants, apply, out error,
                combat, false, null, true);
        }

        private static bool Execute(GameSaveSession session, string commitId,
            IEnumerable<IGameSaveParticipant> participants, Func<bool> apply,
            out string error, UnityEngine.Object savingOwner, bool recordReceipt,
            Action<GameSaveData> prepareSnapshot, bool staged)
        {
            error = null;
            if (IsCommitting || GameSaveSession.IsRestoring || string.IsNullOrWhiteSpace(commitId))
            {
                error = "Another state operation is in progress or the commit identity is missing.";
                return false;
            }
            if (session != null && !session.CanCommit(savingOwner))
            {
                error = "The current context cannot persist this operation.";
                return false;
            }
            if (recordReceipt && session != null && session.HasCommittedEffect(commitId)) return true;

            IGameSaveParticipant[] owners = participants.Where(owner => owner != null).Distinct().ToArray();
            var before = new GameSaveData();
            try
            {
                foreach (IGameSaveParticipant owner in owners) owner.CaptureSave(before);
            }
            catch (Exception exception)
            {
                error = "Could not capture the state before commit: " + exception.Message;
                return false;
            }
            notifications = new List<Action>();
            bool succeeded = false;
            List<Action> published = null;
            try
            {
                if (!apply()) error = "The operation failed data validation.";
                else if (!staged && session != null &&
                    !session.PersistCommit(commitId, savingOwner, recordReceipt, prepareSnapshot))
                    error = "The operation could not be saved. No rewards were applied; retry is safe.";
                else succeeded = true;

                if (succeeded) published = notifications;
                else
                    foreach (IGameSaveParticipant owner in owners) owner.RestoreSave(before);
            }
            catch (Exception exception)
            {
                error = exception.Message;
                try
                {
                    foreach (IGameSaveParticipant owner in owners) owner.RestoreSave(before);
                }
                catch (Exception rollbackError)
                {
                    session?.RejectUnsafeState("Commit rollback failed: " + rollbackError.Message);
                    error += "; rollback failed: " + rollbackError.Message;
                }
            }
            finally { notifications = null; }

            // A view exception must never undo an already persisted grant or cause a second grant.
            if (published != null)
                foreach (Action notification in published)
                    try { notification?.Invoke(); }
                    catch (Exception exception) { Debug.LogException(exception); }
            return succeeded;
        }
    }
}
