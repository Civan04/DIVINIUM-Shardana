using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class MainMenuLocalizedText : MonoBehaviour
    {
        [SerializeField] private Text targetText;
        [SerializeField] private string tableName;
        [SerializeField] private string entryKey;
        [SerializeField] private string english;
        [SerializeField] private string italian;

        public Text TargetText => targetText != null ? targetText : GetComponent<Text>();
        public string TableName => tableName;
        public string EntryKey => entryKey;
        public string English => english;
        public string Italian => italian;

        public void Configure(Text text, string englishText, string italianText, string localizationTable, string localizationEntry)
        {
            targetText = text;
            english = englishText;
            italian = italianText;
            tableName = localizationTable;
            entryKey = localizationEntry;
        }
    }
}
