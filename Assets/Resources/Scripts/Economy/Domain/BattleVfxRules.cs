using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.Economy.Domain
{
    /// <summary>Battle particle effects available under Resources/Prefabs/Effect.</summary>
    public enum BattleVfxKind
    {
        None = 0,
        Impact,
        Explosion,
        Bleeding,
        Burning,
        Electrified,
        Frozen,
        Poisoned,
        Radiated
    }

    public enum BattleVfxAnchor
    {
        /// <summary>Card edge facing the attacker (CardReadabilityRules.HitAnchor).</summary>
        HitEdge,
        /// <summary>Centred at the feet, just above the HP bar (CardReadabilityRules.FeetAnchor).</summary>
        Feet
    }

    /// <summary>
    /// Deterministic battle VFX mapping (replaces CardEffectManager's random prefab pick):
    /// hits play Impact (Explosion for crits / skill damage) on the hit edge; statuses play their own
    /// effect at the feet and persist while the status lasts. Status names are the Status.DamageType /
    /// Status.ControllType enum names so this stays engine- and gameplay-assembly-free.
    /// </summary>
    public static class BattleVfxRules
    {
        public const string PrefabFolder = "Prefabs/Effect/";

        /// <summary>Hit effect for one attack: none when every hit missed or nothing landed.</summary>
        public static BattleVfxKind ForHit(bool anyLanded, bool critical, bool special)
        {
            if (!anyLanded) return BattleVfxKind.None;
            return critical || special ? BattleVfxKind.Explosion : BattleVfxKind.Impact;
        }

        /// <summary>Status.DamageType name (Bleeding, Burning, Electrified, Radiated, Poisoned, None).</summary>
        public static BattleVfxKind ForDamageStatus(string damageType) => damageType switch
        {
            "Bleeding" => BattleVfxKind.Bleeding,
            "Burning" => BattleVfxKind.Burning,
            "Electrified" => BattleVfxKind.Electrified,
            "Radiated" => BattleVfxKind.Radiated,
            "Poisoned" => BattleVfxKind.Poisoned,
            _ => BattleVfxKind.None
        };

        /// <summary>Status.ControllType name (Frozen, Slowed, Stunned, Silenced, Blinded, None).</summary>
        public static BattleVfxKind ForControlStatus(string controlType) => controlType switch
        {
            "Frozen" => BattleVfxKind.Frozen,
            "Slowed" => BattleVfxKind.Frozen,
            "Stunned" => BattleVfxKind.Electrified,
            "Silenced" => BattleVfxKind.Radiated,
            _ => BattleVfxKind.None
        };

        /// <summary>
        /// One debuff, keyed by its Status.DebuffType name: "Damage" uses the damage type, "Controll" the
        /// control type, anything else (AttributeDown) has no effect. The other field is ignored because
        /// DebuffEntity leaves it at its enum default (DamageType 0 = Bleeding, ControllType 0 = Frozen).
        /// </summary>
        public static BattleVfxKind ForStatus(string debuffType, string damageType, string controlType) => debuffType switch
        {
            "Damage" => ForDamageStatus(damageType),
            "Controll" => ForControlStatus(controlType),
            _ => BattleVfxKind.None
        };

        public static bool IsStatus(BattleVfxKind kind) =>
            kind != BattleVfxKind.None && kind != BattleVfxKind.Impact && kind != BattleVfxKind.Explosion;

        public static BattleVfxAnchor AnchorFor(BattleVfxKind kind) =>
            IsStatus(kind) ? BattleVfxAnchor.Feet : BattleVfxAnchor.HitEdge;

        /// <summary>Status effects loop until the status ends; hit effects are one-shots.</summary>
        public static bool Persists(BattleVfxKind kind) => IsStatus(kind);

        /// <summary>Seconds a one-shot hit effect lives before it is destroyed.</summary>
        public const float HitEffectLifetime = 1.5f;
        /// <summary>Seconds an ended status effect keeps fading (emission stopped) before it is destroyed.</summary>
        public const float StatusFadeOutSeconds = 0.6f;

        public static string PrefabPath(BattleVfxKind kind) =>
            kind == BattleVfxKind.None ? null : PrefabFolder + kind;

        /// <summary>
        /// Distinct status effects for a card's live debuffs (damageType, controlType names), first-applied
        /// first, capped so a heavily debuffed card does not stack a wall of particles.
        /// </summary>
        public static List<BattleVfxKind> StatusSet(
            IEnumerable<(string debuffType, string damageType, string controlType)> debuffs)
        {
            var result = new List<BattleVfxKind>();
            if (debuffs == null) return result;
            foreach (var d in debuffs)
            {
                var kind = ForStatus(d.debuffType, d.damageType, d.controlType);
                if (kind == BattleVfxKind.None || result.Contains(kind)) continue;
                result.Add(kind);
                if (result.Count >= MaxStatusEffects) break;
            }
            return result;
        }

        public const int MaxStatusEffects = 2;

        // Ground feel: soft elliptical glow under the feet, tinted per status.
        public const float GroundGlowWidthFraction = 0.72f;
        public const float GroundGlowAspect = 0.26f;
        public const float GroundGlowAlpha = 0.8f;
        /// <summary>Status effects read stronger than one-shot hits (CardReadabilityRules.WorldHitEffect*).</summary>
        public const float StatusEffectScale = 0.3f;
        public const float StatusEffectAlpha = 0.8f;
        /// <summary>Glow sits this far behind the particles (away from the camera) at the same sorting order.</summary>
        public const float GroundGlowDepthOffset = 0.05f;

        public static string GroundGlowHex(BattleVfxKind kind) => kind switch
        {
            BattleVfxKind.Burning => "#FB923C",
            BattleVfxKind.Electrified => "#FACC15",
            BattleVfxKind.Frozen => "#7DD3FC",
            BattleVfxKind.Poisoned => "#4ADE80",
            BattleVfxKind.Radiated => "#A78BFA",
            BattleVfxKind.Bleeding => "#F87171",
            _ => "#E2E8F0"
        };

        /// <summary>
        /// Procedural soft-ellipse alpha at normalised texel (u, v) in 0..1: 1 at the centre, smooth falloff
        /// to 0 at the ellipse edge (the texture is stretched into the ellipse by the renderer scale).
        /// </summary>
        public static float GroundGlowAlphaAt(float u, float v)
        {
            float dx = (u - 0.5f) * 2f, dy = (v - 0.5f) * 2f;
            float r = (float)Math.Sqrt(dx * dx + dy * dy);
            if (r >= 1f) return 0f;
            float t = 1f - r;
            return t * t * (3f - 2f * t);
        }
    }
}
