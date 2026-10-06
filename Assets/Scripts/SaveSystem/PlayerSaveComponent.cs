using UnityEngine;
using DiviniumShardana.Story;

namespace DiviniumShardana.SaveSystem
{
    [GameSaveRestoreOrder(GameSaveRestorePhase.Placement, 0)]
    public sealed class PlayerSaveComponent : MonoBehaviour, IGameSaveParticipant
    {
        [SerializeField] private string playerId = "player";
        [SerializeField] private string displayName = "Player";
        [SerializeField] private int level = 1;
        [SerializeField] private int experience;
        [SerializeField] private int currentHealth = 100;
        [SerializeField] private int maxHealth = 100;
        [SerializeField] private int currentMana = 50;
        [SerializeField] private int maxMana = 50;
        [SerializeField] private string checkpointId = "";

        public void CaptureSave(GameSaveData saveData)
        {
            if (saveData.player == null)
            {
                saveData.player = new PlayerSaveData();
            }

            saveData.player.playerId = playerId;
            saveData.player.displayName = displayName;
            saveData.player.level = Mathf.Max(1, level);
            saveData.player.experience = Mathf.Max(0, experience);
            saveData.player.currentHealth = Mathf.Clamp(currentHealth, 0, Mathf.Max(1, maxHealth));
            saveData.player.maxHealth = Mathf.Max(1, maxHealth);
            saveData.player.currentMana = Mathf.Clamp(currentMana, 0, Mathf.Max(0, maxMana));
            saveData.player.maxMana = Mathf.Max(0, maxMana);
            saveData.player.position = new SerializableVector3(transform.position);
            saveData.player.rotationY = transform.eulerAngles.y;
            checkpointId =
                saveData.checkpoint != null &&
                saveData.checkpoint.IsValid
                    ? saveData.checkpoint.checkpointId
                    : checkpointId;
            saveData.player.checkpointId = checkpointId;
        }

        public void RestoreSave(GameSaveData saveData)
        {
            if (saveData.player == null)
            {
                return;
            }

            playerId = string.IsNullOrEmpty(saveData.player.playerId) ? playerId : saveData.player.playerId;
            displayName = string.IsNullOrEmpty(saveData.player.displayName) ? displayName : saveData.player.displayName;
            level = Mathf.Max(1, saveData.player.level);
            experience = Mathf.Max(0, saveData.player.experience);
            maxHealth = Mathf.Max(1, saveData.player.maxHealth);
            currentHealth = Mathf.Clamp(saveData.player.currentHealth, 0, maxHealth);
            maxMana = Mathf.Max(0, saveData.player.maxMana);
            currentMana = Mathf.Clamp(saveData.player.currentMana, 0, maxMana);
            checkpointId =
                saveData.checkpoint != null &&
                saveData.checkpoint.IsValid
                    ? saveData.checkpoint.checkpointId
                    : saveData.player.checkpointId;
            if (!string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(saveData))) return;
            CharacterController characterController = GetComponent<CharacterController>();
            bool controllerWasEnabled = characterController != null && characterController.enabled;
            if (controllerWasEnabled)
            {
                characterController.enabled = false;
            }

            transform.SetPositionAndRotation(
                saveData.player.position.ToVector3(),
                Quaternion.Euler(0f, saveData.player.rotationY, 0f));

            if (controllerWasEnabled)
            {
                characterController.enabled = true;
            }

            Physics.SyncTransforms();
        }
    }
}
