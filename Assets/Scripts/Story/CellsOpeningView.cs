using System.Collections.Generic;
using DiviniumShardana.Gameplay;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;

namespace DiviniumShardana.Story
{
    public sealed class CellsOpeningView : MonoBehaviour
    {
        public RectTransform panel;
        public Canvas canvas;
        [FormerlySerializedAs("objectiveTitle")] public Text titleText;
        public Text tutorialText;
        public GameObject glyphRow;
        public InputGlyphDisplay[] glyphs;
        public Text[] directionLabels;
        public RectTransform noticePanel;
        public Text noticeCaption;
        public Text noticeTitle;
        [Min(12f)] public float minimumTextPixels = 14f;
        private readonly List<string> paths = new List<string>();
        private readonly List<string> labels = new List<string>();

        public bool HasCoreReferences => panel != null && canvas != null && titleText != null && noticePanel != null &&
            noticeCaption != null && noticeTitle != null && tutorialText != null && glyphRow != null && glyphs?.Length == 4;

        public void Hide()
        {
            if (panel != null) panel.gameObject.SetActive(false);
            if (noticePanel != null) noticePanel.gameObject.SetActive(false);
        }

        public void ShowTutorial(string tutorial, bool movement, PlayerInputReader input)
        {
            if (!HasCoreReferences || input == null) return;
            bool help = !string.IsNullOrEmpty(tutorial);
            panel.gameObject.SetActive(help);
            if (!help) return;
            bool compact = canvas.pixelRect.width < 960 || canvas.pixelRect.height < 600;
            panel.anchorMin = new Vector2(.04f, compact ? .40f : .58f);
            panel.anchorMax = new Vector2(compact ? .70f : .44f, .94f);
            panel.offsetMin = panel.offsetMax = Vector2.zero;
            float scale = Mathf.Max(.01f, canvas.scaleFactor);
            titleText.fontSize = Mathf.Max(24, Mathf.CeilToInt(minimumTextPixels / scale));
            tutorialText.fontSize = Mathf.Max(26, Mathf.CeilToInt(minimumTextPixels / scale));
            titleText.text = movement
                ? StoryLocalization.Get("cells.tutorial.welcome", "Benvenuto in DIVINIUM: SHARDANA", "Benvenuto in DIVINIUM: SHARDANA")
                : StoryLocalization.Get("cells.tutorial.utilities", "Useful controls", "Comandi utili");
            if (movement) input.GetMoveBindingHints(paths, labels);
            else
            {
                input.GetUtilityBindingHints(paths, labels);
            }
            tutorialText.text = movement
                ? StoryLocalization.Get("cells.tutorial.use", "Use:", "Usa:")
                : StoryLocalization.Get("cells.tutorial.use", "Use:", "Usa:");
            string[] keys = { "forward", "left", "back", "right" };
            string[] italian = { "per andare avanti", "per andare a sinistra", "per andare indietro", "per andare a destra" };
            string[] english = { "to move forward", "to move left", "to move backward", "to move right" };
            string[] utilityKeys = { "collect", "sprint", "journal", "pause" };
            string[] utilityItalian = { "per interagire e raccogliere", "per correre", "per aprire il Diario", "per mettere in pausa" };
            string[] utilityEnglish = { "to interact and collect", "to run", "to open the Journal", "to pause" };
            for (int i = 0; i < glyphs.Length; i++)
            {
                bool available = i < paths.Count && !string.IsNullOrEmpty(paths[i]);
                glyphs[i].gameObject.SetActive(available);
                if (available) glyphs[i].SetControlPath(paths[i], labels[i]);
                if (directionLabels != null && i < directionLabels.Length && directionLabels[i] != null)
                {
                    directionLabels[i].transform.parent.gameObject.SetActive(available);
                    directionLabels[i].fontSize = Mathf.Max(26, Mathf.CeilToInt(minimumTextPixels / scale));
                    directionLabels[i].text = !movement
                        ? StoryLocalization.Get("cells.tutorial." + utilityKeys[i], utilityEnglish[i], utilityItalian[i])
                        : input.LastInputWasGamepad
                            ? StoryLocalization.Get("cells.tutorial.stick", "to move in any direction", "per muoverti in ogni direzione")
                            : StoryLocalization.Get("cells.tutorial." + keys[i], english[i], italian[i]);
                    var row = directionLabels[i].transform.parent.GetComponent<LayoutElement>();
                    if (row != null) row.minHeight = row.preferredHeight = Mathf.Max(46, directionLabels[i].fontSize * 1.5f + 4);
                }
            }
        }

        public void ShowMissionNotice(string caption, string title)
        {
            if (!HasCoreReferences) return;
            bool visible = !string.IsNullOrEmpty(caption);
            noticePanel.gameObject.SetActive(visible);
            if (!visible) return;
            bool compact = canvas.pixelRect.width < 960 || canvas.pixelRect.height < 600;
            noticePanel.anchorMin = new Vector2(compact ? .26f : .28f, .78f);
            noticePanel.anchorMax = new Vector2(compact ? .70f : .72f, .96f);
            noticePanel.offsetMin = noticePanel.offsetMax = Vector2.zero;
            int minimum = Mathf.CeilToInt(minimumTextPixels / Mathf.Max(.01f, canvas.scaleFactor));
            noticeCaption.fontSize = Mathf.Max(24, minimum);
            noticeTitle.fontSize = Mathf.Max(28, minimum);
            noticeCaption.text = caption; noticeTitle.text = title;
        }
    }
}
