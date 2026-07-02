using UnityEngine;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class MainMenuHelpTarget : MonoBehaviour
    {
        [SerializeField] private string english;
        [SerializeField] private string italian;

        public string English => english;
        public string Italian => italian;

        public void Configure(string englishText, string italianText)
        {
            english = englishText;
            italian = italianText;
        }
    }
}
