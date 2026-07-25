using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class GameMenuPartyStatItem : MonoBehaviour
    {
        [SerializeField] private Text labelText;
        [SerializeField] private Text valueText;

        public bool HasCoreReferences => labelText != null && valueText != null;

        public void Apply(string label, int value)
        {
            labelText.text = label ?? string.Empty;
            valueText.text = Mathf.Max(0, value).ToString();
        }
    }
}
