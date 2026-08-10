using UnityEngine;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class DiviniumUiThemeContext : MonoBehaviour
    {
        [SerializeField] private DiviniumUiTheme theme;

        public DiviniumUiTheme Theme => theme;

        public void Configure(DiviniumUiTheme visualTheme)
        {
            theme = visualTheme;
        }

        public static DiviniumUiTheme Resolve(Component source)
        {
            if (source == null)
            {
                return null;
            }

            DiviniumUiThemeContext context =
                source.GetComponentInParent<DiviniumUiThemeContext>(true);
            return context != null ? context.theme : null;
        }
    }
}
