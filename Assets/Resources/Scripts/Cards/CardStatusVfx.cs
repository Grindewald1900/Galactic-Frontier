using System.Collections.Generic;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Entity;
using UnityEngine;

namespace Assets.Resources.Scripts.Cards
{
    /// <summary>
    /// Owns a card's persistent status VFX (one per distinct status, BattleVfxRules.StatusSet) at the feet.
    /// Synced from the card's DebuffManager whenever its list changes, so an effect ends with its status;
    /// cleared when the card dies / hides (OnDisable), is destroyed, or is reused for another unit (InitCard).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CardStatusVfx : MonoBehaviour
    {
        readonly Dictionary<BattleVfxKind, GameObject> live = new Dictionary<BattleVfxKind, GameObject>();
        Card card;

        public int Count
        {
            get
            {
                int n = 0;
                foreach (var kv in live)
                    if (kv.Value != null) n++;
                return n;
            }
        }

        public bool Has(BattleVfxKind kind) => live.TryGetValue(kind, out var go) && go != null;

        public static CardStatusVfx For(Card card)
        {
            if (card == null) return null;
            var vfx = card.GetComponent<CardStatusVfx>();
            if (vfx == null)
                vfx = card.gameObject.AddComponent<CardStatusVfx>();
            vfx.card = card;
            return vfx;
        }

        public void Sync(IList<DebuffEntity> debuffs)
        {
            if (card == null) card = GetComponent<Card>();
            var pairs = new List<(string, string, string)>();
            if (debuffs != null)
                foreach (var d in debuffs)
                    if (d != null && d.roundsRemaining > 0)
                        pairs.Add((d.type.ToString(), d.damageType.ToString(), d.controllType.ToString()));
            var wanted = isActiveAndEnabled ? BattleVfxRules.StatusSet(pairs) : new List<BattleVfxKind>();

            var stale = new List<BattleVfxKind>();
            foreach (var kv in live)
                if (kv.Value == null || !wanted.Contains(kv.Key))
                    stale.Add(kv.Key);
            foreach (var k in stale)
            {
                CardEffectManager.EndStatusEffect(live[k], immediate: false);
                live.Remove(k);
            }

            var manager = CardEffectManager.Instance;
            if (manager == null) return;
            foreach (var k in wanted)
            {
                if (Has(k)) continue;
                var go = manager.SpawnStatusEffect(card, k);
                if (go != null) live[k] = go;
            }
        }

        public void ClearAll()
        {
            foreach (var kv in live)
                CardEffectManager.EndStatusEffect(kv.Value, immediate: true);
            live.Clear();
        }

        void OnDisable() => ClearAll();
        void OnDestroy() => ClearAll();
    }
}
