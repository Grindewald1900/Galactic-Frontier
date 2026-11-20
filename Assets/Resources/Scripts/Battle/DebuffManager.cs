using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using Assets.Resources.Scripts.Entity;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.Props;
using Assets.Resources.Scripts.UI.Nexus;
using Assets.Resources.Scripts.Economy.Domain;

namespace Assets.Resources.Scripts.Battle
{
    public class DebuffManager : MonoBehaviour
    {
        public Image[] debuffImages;
        public Image background;
        public List<DebuffEntity> currentDebuffs = new List<DebuffEntity>();

        void Start()
        {
            HideAllSlots();
        }

        public void AddDebuff(DebuffEntity newDebuff, Card card)
        {
            if (newDebuff == null || card == null) return;

            Debug.Log("AddDebuff: " + newDebuff.name);
            DebuffEntity debuffEntity = currentDebuffs.Find(d => d.name == newDebuff.name);
            bool isNew = debuffEntity == null;
            if (isNew)
                BattleLog.StatusApplied(card, newDebuff);
            if (debuffEntity != null)
            {
                debuffEntity.roundsRemaining += newDebuff.roundsRemaining;
            }
            else
            {
                debuffEntity = newDebuff;
                currentDebuffs.Add(debuffEntity);
            }

            // e.g. damageType = Bleeding, damage = 20 + 10 = 30, for each round, reduce card's health by 30
            if (debuffEntity.damageType != Status.DamageType.None)
            {
                debuffEntity.damage += newDebuff.damage;
            }
            // e.g. attributeType = health, attribute = 0.1, change card's health by 10%
            if (debuffEntity.attributeType != Status.AttributeType.None && card.cardEntity != null)
            {
                debuffEntity.attribute += newDebuff.attribute;
                card.cardEntity.ChangeBattleAttribute(debuffEntity.attributeType, debuffEntity.attribute);
            }
            UpdateDebuffUI();
            if (isNew)
                PulseNewestIcon();
            owner = card;
            SyncStatusVfx();
        }

        Card owner;

        /// <summary>Persistent feet VFX mirror the live debuff list (added, expired or cleared).</summary>
        void SyncStatusVfx()
        {
            if (owner == null)
                owner = GetComponentInParent<Card>();
            if (owner == null)
                return;
            CardStatusVfx.For(owner).Sync(currentDebuffs);
        }

        void PulseNewestIcon()
        {
            if (debuffImages == null || currentDebuffs == null) return;
            int idx = Mathf.Min(currentDebuffs.Count - 1, debuffImages.Length - 1);
            if (idx < 0) return;
            var slot = debuffImages[idx];
            if (slot == null || !slot.gameObject.activeInHierarchy) return;
            var t = slot.transform;
            var rest = t.localScale.sqrMagnitude > 0.001f ? t.localScale : Vector3.one;
            GfUiFeedback.PulseScale(t, UiFeedbackRules.Kind.DebuffApply, rest);
            GfUiFeedback.FlashGraphic(slot, UiFeedbackRules.Kind.DebuffApply);
        }

        public void UpdateDebuffs()
        {
            if (currentDebuffs == null) return;
            for (int i = currentDebuffs.Count - 1; i >= 0; i--)
            {
                currentDebuffs[i].roundsRemaining--;
                if (currentDebuffs[i].roundsRemaining <= 0)
                {
                    currentDebuffs.RemoveAt(i);
                }
            }
            UpdateDebuffUI();
            SyncStatusVfx();
        }

        /// <summary>Drop every status on battle start or card-view reuse. Mirrors the list into CardStatusVfx.</summary>
        public void ClearAll()
        {
            if (currentDebuffs != null)
                currentDebuffs.Clear();
            UpdateDebuffUI();
            SyncStatusVfx();
        }

        private void UpdateDebuffUI()
        {
            Debug.Log("currentDebuffs.Count: " + currentDebuffs.Count);
            if (background != null)
                background.gameObject.SetActive(currentDebuffs.Count > 0);

            HideAllSlots();

            if (debuffImages == null || debuffImages.Length == 0) return;

            for (int i = 0; i < currentDebuffs.Count && i < debuffImages.Length; i++)
            {
                var slot = debuffImages[i];
                if (slot == null) continue;

                slot.gameObject.SetActive(true);
                slot.sprite = StatusIconResolver.ResolveDebuffSprite(currentDebuffs[i]);
            }
        }

        private void HideAllSlots()
        {
            if (debuffImages == null) return;
            for (int i = 0; i < debuffImages.Length; i++)
            {
                var slot = debuffImages[i];
                if (slot == null) continue;
                slot.sprite = null;
                slot.gameObject.SetActive(false);
            }

            if (background != null && (currentDebuffs == null || currentDebuffs.Count == 0))
                background.gameObject.SetActive(false);
        }
    }
}
