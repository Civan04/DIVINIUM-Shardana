using UnityEngine;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class SettingsMenuView : MonoBehaviour
    {
        [SerializeField] private SettingsMenuReferences references = new SettingsMenuReferences();

        internal SettingsMenuReferences References => references;
        public bool HasCoreReferences => references != null && references.IsValid;

        public void Capture(MainMenuView source)
        {
            references = SettingsMenuReferences.From(source);
        }
    }
}
