using System.IO;
using Assets.Resources.Scripts.Economy.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.Entity;
using Assets.Resources.Scripts.Planet;
using Assets.Resources.Scripts.Main;
using Assets.Resources.Scripts.Scene;

namespace Assets.Resources.Scripts.UI
{
    public class GameLoadSlot : MonoBehaviour, IPointerClickHandler
    {
        public Image portraitImage;
        public Image tierImage;
        public TextMeshProUGUI levelText;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI dateText;
        public PlayerEntity playerEntity;
        public bool isFocused = false;
        private Vector3 defaultScale = Vector3.one;
        private Vector3 focusedScale = new(1.05f, 1.05f, 1f);

        public void SetPlayer(PlayerEntity player)
        {
            if (player == null) return;
            playerEntity = player;
            Debug.Log("Set player: " + player.playerName + " Level: " + player.level + " Tier: " + player.tier + " Date: " + player.saveDate);
            SetPlayerText(player.level.ToString(), player.playerName, player.saveDate);
            if (portraitImage != null)
                portraitImage.sprite = LoadAvatar(player);
            tierImage.sprite = ImageUtil.GetSpriteByName(ImageUtil.badgeImagePath, player.tier.ToString());
        }

        private static bool warnedAvatarFallback;

        /// <summary>Save's avatar.png when usable, else the default portrait (bust if one exists).</summary>
        private static Sprite LoadAvatar(PlayerEntity player)
        {
            string saved = DataUtil.Instance != null ? DataUtil.Instance.GetPlayerAvatarPath(player.playerID) : null;
            string key = SaveSlotDisplayRules.ResolveAvatarKey(saved, SaveSlotDisplayRules.DefaultAvatarKey, File.Exists);
            Sprite sprite = SaveSlotDisplayRules.IsFileAvatar(key)
                ? ImageUtil.LoadSpriteFromFile(key)
                : UnityEngine.Resources.Load<Sprite>(ImageUtil.characterImagePath + key);
            if (sprite != null)
                return SaveSlotDisplayRules.IsFileAvatar(key) ? sprite : Nexus.GfPortraitCrop.DedicatedBust(sprite) ?? sprite;

            if (!warnedAvatarFallback)
            {
                warnedAvatarFallback = true;
                Debug.LogWarning($"[SAVE] Slot avatar '{key}' could not be loaded; using the default portrait.");
            }
            var fallback = ImageUtil.GetSpriteByName(ImageUtil.characterImagePath, SaveSlotDisplayRules.DefaultAvatarKey);
            return Nexus.GfPortraitCrop.DedicatedBust(fallback) ?? fallback;
        }

        public void SetPlayerText(string level, string name, string date)
        {
            TextUtil.SetText(levelText, level);
            TextUtil.SetText(nameText, name);
            TextUtil.SetText(dateText, date);
        }

        public void SetFocus(bool focus)
        {
            isFocused = focus;
            Nexus.GfLoadSlotSkin.SetSelected(this, focus);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!isFocused)
            {
                GameLoadManager.Instance.SetCurrentFocus(this);
            }
            else
            {
                LoadingOverlay.LoadScene(nameof(SceneLoader.SceneName.MainScene));
            }
        }
    }
}