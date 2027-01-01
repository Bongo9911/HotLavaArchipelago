using HotLavaArchipelagoPlugin.Factories;
using Klei.HotLava;
using Klei.HotLava.Inventory;
using Klei.HotLava.UI;
using UnityEngine;

namespace HotLavaArchipelagoPlugin.UI
{
    /// <summary>
    /// HUD popup showing progress towards the next DeathLink (e.g. "3/5").
    /// Built by cloning the in-game card collection panel, so it animates the same way.
    /// </summary>
    internal static class DeathCounterPanel
    {
        private static CardPanel? _panel;
        private static CharacterCanvas? _ownerCanvas;
        private static Sprite? _sprite;

        /// <summary>
        /// Shows the panel counting up from deathCount - 1 to deathCount. Must be called on the main thread.
        /// </summary>
        public static void Show(int deathCount, int deathsToSend)
        {
            CardPanel? panel = GetOrCreatePanel();
            if (panel == null) return;

            panel.gameObject.SetActive(true);

            // Same call the game makes when a card is collected (see FreeRunToken)
            panel.AddCards((ulong)(deathCount - 1), 1UL, (ulong)deathsToSend, eCardType.TARGET);

            // AddCards applies the card type's sprite, so swap in ours afterwards; TARGET's red colour is kept
            _sprite ??= SpriteFactory.FromImage(Properties.Resources.Tombstone);
            panel.m_AnimatedCard1.sprite = _sprite;
        }

        private static CardPanel? GetOrCreatePanel()
        {
            CharacterCanvas? canvas = Singleton<LevelSingleton>.Instance?.m_CharacterCanvas;
            if (canvas == null || canvas.m_CardsPanel == null) return null;

            // The character canvas is rebuilt per level, which destroys our clone with it
            if (_panel != null && _ownerCanvas == canvas)
            {
                return _panel;
            }

            CardPanel template = canvas.m_CardsPanel;
            CardPanel panel = Object.Instantiate(template, template.transform.parent, false);
            panel.name = "ArchipelagoDeathCounterPanel";

            // Sit directly below the card panel so both can show at once
            RectTransform rect = (RectTransform)panel.transform;
            RectTransform templateRect = (RectTransform)template.transform;
            rect.anchoredPosition = templateRect.anchoredPosition - new Vector2(0f, templateRect.rect.height + 10f);

            _panel = panel;
            _ownerCanvas = canvas;
            return panel;
        }
    }
}
