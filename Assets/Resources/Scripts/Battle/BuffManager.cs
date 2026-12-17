using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using Assets.Resources.Scripts.Entity;
using Assets.Resources.Scripts.Props;

namespace Assets.Resources.Scripts.Battle
{
    public class BuffManager : MonoBehaviour
    {
        public Image[] buffImages;
        public Image background;
        public List<BuffEntity> currentBuffs = new List<BuffEntity>();

        void Start()
        {
            HideAllSlots();
        }

        public void AddBuff(BuffEntity newBuff)
        {
            if (newBuff == null) return;

            BuffEntity existing = currentBuffs.Find(b => b.name == newBuff.name);
            if (existing != null)
            {
                existing.roundsRemaining += newBuff.roundsRemaining;
            }
            else
            {
                existing = newBuff;
                currentBuffs.Add(existing);
            }
            if (existing.healType != Status.HealType.None)
            {
                existing.heal += newBuff.heal;
            }
            if (existing.attributeType != Status.AttributeType.None)
            {
                existing.attribute += newBuff.attribute;
            }
            UpdateBuffUI();
        }

        public void UpdateBuffs()
        {
            for (int i = currentBuffs.Count - 1; i >= 0; i--)
            {
                currentBuffs[i].roundsRemaining--;
                if (currentBuffs[i].roundsRemaining <= 0)
                {
                    currentBuffs.RemoveAt(i);
                }
            }
            UpdateBuffUI();
        }

        private void UpdateBuffUI()
        {
            Debug.Log("UpdateBuffUI");
            Debug.Log("currentBuffs.Count: " + currentBuffs.Count);
            if (background != null)
                background.gameObject.SetActive(currentBuffs.Count > 0);

            HideAllSlots();

            if (buffImages == null || buffImages.Length == 0) return;

            for (int i = 0; i < currentBuffs.Count && i < buffImages.Length; i++)
            {
                var slot = buffImages[i];
                if (slot == null) continue;

                slot.gameObject.SetActive(true);
                slot.sprite = StatusIconResolver.ResolveBuffSprite(currentBuffs[i]);
            }
        }

        private void HideAllSlots()
        {
            if (buffImages == null) return;
            for (int i = 0; i < buffImages.Length; i++)
            {
                var slot = buffImages[i];
                if (slot == null) continue;
                slot.sprite = null;
                slot.gameObject.SetActive(false);
            }

            if (background != null && (currentBuffs == null || currentBuffs.Count == 0))
                background.gameObject.SetActive(false);
        }
    }
}
