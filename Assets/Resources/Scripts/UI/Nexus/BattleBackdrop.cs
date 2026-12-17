using System.Collections.Generic;
using Assets.Resources.Scripts.Battle;
using Assets.Resources.Scripts.World;
using Assets.Resources.Scripts.World.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>Resolved battle background: art, tint, dim override, and whether the region overlay shows.</summary>
    public sealed class BattleBackdropChoice
    {
        public Sprite Art;
        public BattleBackdropResult Rule;
        /// <summary>Faint Images/Placeholder/bg_* overlay (18%) — boss encounters only.</summary>
        public Sprite BossOverlay;
        public bool IsBoss;
    }

    /// <summary>Loads <see cref="BattleBackdropCatalog"/> and resolves the current battle's background.</summary>
    public static class BattleBackdrop
    {
        static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

        public static BattleBackdropChoice ResolveCurrent()
        {
            var encounterId = BattleController.PendingEncounterId;
            if (string.IsNullOrEmpty(encounterId))
                encounterId = LiveBattleSession.EncounterId;
            var regionId = BattleController.PendingBattleTargetId;
            if (string.IsNullOrEmpty(regionId))
                regionId = LiveBattleSession.RegionId;
            return Resolve(encounterId, regionId, IsBossEncounter(encounterId));
        }

        public static BattleBackdropChoice Resolve(string encounterId, string regionId, bool isBoss)
        {
            var catalog = BattleBackdropCatalog.Load();
            var rule = BattleBackdropRules.Resolve(
                catalog.RegionRules(),
                catalog.OverrideRules(),
                encounterId,
                regionId,
                isBoss,
                path => Load(path) != null,
                catalog.defaultResourcePath);
            var choice = new BattleBackdropChoice
            {
                Rule = rule,
                Art = Load(rule.ResourcePath) ?? Load(BattleBackdropRules.DefaultResourcePath),
                IsBoss = isBoss
            };
            if (isBoss)
            {
                var key = !string.IsNullOrEmpty(encounterId)
                    ? RegionBackgroundRules.KeyForEncounter(encounterId)
                    : RegionBackgroundRules.KeyForRegion(regionId);
                choice.BossOverlay = Load(RegionBackgroundRules.ResourceFolder + key);
            }
            return choice;
        }

        public static bool IsBossEncounter(string encounterId) =>
            BattleBackdropRules.IsBossEncounter(EncounterCatalog.Get(encounterId));

        static Sprite Load(string path)
        {
            if (string.IsNullOrEmpty(path))
                return null;
            if (spriteCache.TryGetValue(path, out var s) && s != null)
                return s;
            s = UnityEngine.Resources.Load<Sprite>(path);
            if (s != null)
                spriteCache[path] = s;
            return s;
        }
    }
}
