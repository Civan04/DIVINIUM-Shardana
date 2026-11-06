using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Combat
{
    public sealed class CombatInspectionView : MonoBehaviour
    {
        public Text title;
        public Text vitals;
        public Text identity;
        public DiviniumShardana.UI.CombatIdentityIconView identityIcons;
        public Text analysis;
        public Text emptyEffects;
        public ScrollRect scroll;
        public CombatRewardRowView rowTemplate;
        public Button closeButton;
        public Button switchButton;
        private readonly List<CombatRewardRowView> rows = new List<CombatRewardRowView>();
        public bool HasCoreReferences => title != null && vitals != null && identity != null && analysis != null &&
            emptyEffects != null && scroll != null && scroll.content != null && scroll.viewport != null &&
            rowTemplate != null && rowTemplate.HasCoreReferences && closeButton != null;
        public IReadOnlyList<CombatRewardRowView> Rows => rows;

        public void Begin(string name, string health, string type, string affinities, string noEffects)
        {
            foreach (var row in rows)
            {
                row.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(row.gameObject); else DestroyImmediate(row.gameObject);
            }
            rows.Clear(); title.text = name; vitals.text = health; identity.text = type;
            vitals.gameObject.SetActive(!string.IsNullOrWhiteSpace(health));
            scroll.gameObject.SetActive(true);
            analysis.text = affinities; analysis.gameObject.SetActive(!string.IsNullOrWhiteSpace(affinities));
            emptyEffects.text = noEffects; emptyEffects.gameObject.SetActive(true);
            scroll.verticalNormalizedPosition = 1;
        }

        public void AddEffect(Sprite icon, string name, string description, string duration)
        {
            var row = Instantiate(rowTemplate, scroll.content);
            row.Bind(name, description, duration, icon); rows.Add(row); emptyEffects.gameObject.SetActive(false);
        }
    }
}
