using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Combat
{
    [RequireComponent(typeof(LayoutElement))]
    public sealed class CombatRewardRowView : MonoBehaviour
    {
        public Image icon;
        public Text nameText;
        public Text detailText;
        public Text amountText;
        public bool HasCoreReferences => icon != null && nameText != null && detailText != null && amountText != null;

        public void Bind(string title, string detail, string amount, Sprite sprite)
        {
            GetComponent<LayoutElement>().ignoreLayout = false;
            nameText.text = title;
            detailText.text = detail;
            detailText.gameObject.SetActive(!string.IsNullOrWhiteSpace(detail));
            amountText.text = amount;
            amountText.gameObject.SetActive(!string.IsNullOrWhiteSpace(amount));
            icon.sprite = sprite;
            icon.gameObject.SetActive(sprite != null);
            gameObject.SetActive(true);
        }
    }
}
