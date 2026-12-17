using System;

namespace Assets.Resources.Scripts.World.Domain
{
    /// <summary>
    /// Mechanical (not just numeric) differences between Normal / Elite / Boss encounters.
    /// Applied when resolving curve enemies and documented for authored profiles.
    /// </summary>
    public static class EnemyTierRules
    {
        public const string MechNone = "";
        public const string MechHoldPierce = "hold_pierce";
        public const string MechRearStrike = "rear_strike";
        public const string MechFogAccuracy = "fog_accuracy";
        public const string MechCommandAura = "command_aura";
        public const string MechPhaseShift = "phase_shift";
        public const string MechShieldPack = "shield_pack";
        public const string MechMarkTarget = "mark_target";
        public const string MechLeech = "leech";
        public const string MechEntropyVeil = "entropy_veil";
        /// <summary>Midgame industrial static: slows board, raises DEF (Ch5 elite).</summary>
        public const string MechStaticField = "static_field";
        /// <summary>Late-content industrial overload: ATK up, DEF down (Ch6 elite).</summary>
        public const string MechOvercharge = "overcharge";
        /// <summary>Late-content signal scout: synced SPD pressure (Ch6 normal).</summary>
        public const string MechEchoPulse = "echo_pulse";
        /// <summary>Midgame signal intercept: accuracy tug + SPD (Ch6 foreshadow).</summary>
        public const string MechSignalJam = "signal_jam";
        public const string MechBossPhases = "boss_phases";

        public sealed class MechMods
        {
            public string MechanismKey = MechNone;
            public float HpMul = 1f;
            public float AtkAdd;
            public float DefAdd;
            public float SpdAdd;
            public float AccAdd;
            public float DodgeAdd;
            public float CritAdd;
            public string RoleOverride = "";
            public string SkillOverride = "";
            public string NoteEn = "";
            public string NoteZh = "";
        }

        public static BattleStageType InferStageType(EncounterConfig encounter)
        {
            if (encounter == null) return BattleStageType.Normal;
            if (encounter.stageType != BattleStageType.Normal)
                return encounter.stageType;
            if (encounter.isBoss) return BattleStageType.Boss;
            var id = encounter.encounterId ?? "";
            if (id.EndsWith("_s5", StringComparison.Ordinal) &&
                (id.Contains("outer") || id.Contains("mining")))
                return BattleStageType.Elite;
            if (id.EndsWith("_s6", StringComparison.Ordinal) && id.Contains("convoy"))
                return BattleStageType.Elite;
            if (id.EndsWith("_s7", StringComparison.Ordinal) &&
                (id.Contains("rift") || id.Contains("abyss") || id.Contains("frontier")))
                return BattleStageType.Elite;
            return BattleStageType.Normal;
        }

        public static string InferMechanism(EncounterConfig encounter, string role)
        {
            if (encounter == null) return MechNone;
            if (!string.IsNullOrEmpty(encounter.mechanismKey))
                return encounter.mechanismKey;

            var id = encounter.encounterId ?? "";
            var stage = InferStageType(encounter);
            if (stage == BattleStageType.Boss)
                return MechBossPhases;

            if (stage == BattleStageType.Elite)
            {
                if (id.Contains("outer")) return MechCommandAura;
                if (id.Contains("mining")) return MechShieldPack;
                if (id.Contains("convoy")) return MechMarkTarget;
                if (id.Contains("rift")) return MechPhaseShift;
                if (id.Contains("abyss")) return MechLeech;
                if (id.Contains("frontier")) return MechEntropyVeil;
                if (id.Contains("mid_static")) return MechStaticField;
                if (id.Contains("mid_overcharge")) return MechOvercharge;
                if (id.Contains("mid_signal")) return MechSignalJam;
                return MechCommandAura;
            }

            // Normal stage flavour by region / role
            if (id.Contains("outer") && (role == "Raider" || role == "Hunter"))
                return MechRearStrike;
            if (id.Contains("outer") && id.Contains("s4"))
                return MechFogAccuracy;
            if (id.Contains("outer") && id.Contains("s2"))
                return MechHoldPierce;
            if (id.Contains("mid_echo")) return MechEchoPulse;
            if (id.Contains("rift")) return MechPhaseShift;
            if (id.Contains("abyss")) return MechLeech;
            return MechNone;
        }

        public static MechMods For(EncounterConfig encounter, string role, bool isBossFlag)
        {
            var stage = InferStageType(encounter);
            if (isBossFlag || stage == BattleStageType.Boss)
                stage = BattleStageType.Boss;
            var key = InferMechanism(encounter, role);
            var mods = new MechMods { MechanismKey = key };

            switch (stage)
            {
                case BattleStageType.Normal:
                    ApplyNormal(mods, key);
                    break;
                case BattleStageType.Elite:
                    ApplyElite(mods, key);
                    break;
                case BattleStageType.Boss:
                    ApplyBoss(mods, key);
                    break;
            }

            return mods;
        }

        private static void ApplyNormal(MechMods m, string key)
        {
            switch (key)
            {
                case MechRearStrike:
                    m.SpdAdd = 4f;
                    m.AtkAdd = 1f;
                    m.DefAdd = -1f;
                    m.RoleOverride = "Raider";
                    m.SkillOverride = "Sernia";
                    m.NoteEn = "Bypasses front row preference";
                    m.NoteZh = "绕过前排倾向";
                    break;
                case MechHoldPierce:
                    m.AtkAdd = 2f;
                    m.AccAdd = 0.05f;
                    m.NoteEn = "Cargo-hold piercer: higher accuracy";
                    m.NoteZh = "货舱穿刺：更高命中";
                    break;
                case MechFogAccuracy:
                    m.AccAdd = -0.12f;
                    m.CritAdd = 0.05f;
                    m.NoteEn = "Entropy fog: lower accuracy, surprise crits";
                    m.NoteZh = "熵雾：命中下降但暴击上升";
                    break;
                case MechPhaseShift:
                    m.SpdAdd = 3f;
                    m.DodgeAdd = 0.04f;
                    m.NoteEn = "Phase jitter: harder to hit";
                    m.NoteZh = "相位抖动：更难命中";
                    break;
                case MechLeech:
                    m.HpMul = 1.08f;
                    m.AtkAdd = 1f;
                    m.NoteEn = "Leech tide: slightly tankier strikers";
                    m.NoteZh = "噬能潮：稍厚血量";
                    break;
                case MechEchoPulse:
                    m.SpdAdd = 5f;
                    m.AtkAdd = 1f;
                    m.AccAdd = 0.03f;
                    m.NoteEn = "Echo pulse: synced speed pressure";
                    m.NoteZh = "回声脉冲：同步速度压迫";
                    break;
            }
        }

        private static void ApplyElite(MechMods m, string key)
        {
            // Elites are not "×1.3 everything" — each key tilts a different axis.
            switch (key)
            {
                case MechCommandAura:
                    m.HpMul = 1.20f;
                    m.DefAdd = 6f;
                    m.AtkAdd = 1f;
                    m.RoleOverride = "Guard";
                    m.SkillOverride = "Magki";
                    m.NoteEn = "Command aura: shields the pack";
                    m.NoteZh = "指挥光环：为友军抬防";
                    break;
                case MechShieldPack:
                    m.HpMul = 1.25f;
                    m.DefAdd = 8f;
                    m.AtkAdd = -1f;
                    m.RoleOverride = "Guard";
                    m.NoteEn = "Drill barge shield: soak damage";
                    m.NoteZh = "钻艇护盾：承伤核心";
                    break;
                case MechMarkTarget:
                    m.AtkAdd = 4f;
                    m.AccAdd = 0.12f;
                    m.CritAdd = 0.08f;
                    m.HpMul = 1.10f;
                    m.RoleOverride = "Hunter";
                    m.SkillOverride = "Cole";
                    m.NoteEn = "Marks one ally: focus fire";
                    m.NoteZh = "锁定一名友军：集火";
                    break;
                case MechPhaseShift:
                    m.SpdAdd = 8f;
                    m.DodgeAdd = 0.10f;
                    m.AtkAdd = 2f;
                    m.HpMul = 1.05f;
                    m.NoteEn = "Board shift: acts first, slips hits";
                    m.NoteZh = "整板位移：先手并闪避";
                    break;
                case MechLeech:
                    m.HpMul = 1.30f;
                    m.AtkAdd = 3f;
                    m.DefAdd = 2f;
                    m.NoteEn = "Shepherd leech: drains through volume";
                    m.NoteZh = "牧者噬能：以量换伤";
                    break;
                case MechEntropyVeil:
                    m.AccAdd = -0.08f;
                    m.DodgeAdd = 0.08f;
                    m.DefAdd = 4f;
                    m.HpMul = 1.15f;
                    m.NoteEn = "Entropy veil: contested accuracy";
                    m.NoteZh = "熵幕：双方命中拉扯";
                    break;
                case MechStaticField:
                    m.SpdAdd = -4f;
                    m.DefAdd = 7f;
                    m.HpMul = 1.18f;
                    m.AtkAdd = 1f;
                    m.RoleOverride = "Guard";
                    m.SkillOverride = "Magki";
                    m.NoteEn = "Static field: slows the board, raises DEF";
                    m.NoteZh = "静电场：降速抬防，工业压制";
                    break;
                case MechSignalJam:
                    m.AccAdd = -0.06f;
                    m.SpdAdd = 5f;
                    m.AtkAdd = 3f;
                    m.HpMul = 1.12f;
                    m.NoteEn = "Signal jam: contested aim, faster strikes";
                    m.NoteZh = "信号干扰：命中拉扯并加快出手";
                    break;
                case MechOvercharge:
                    m.AtkAdd = 5f;
                    m.DefAdd = -4f;
                    m.SpdAdd = 3f;
                    m.HpMul = 1.12f;
                    m.RoleOverride = "Raider";
                    m.SkillOverride = "Sernia";
                    m.NoteEn = "Overcharge: ATK up, DEF down";
                    m.NoteZh = "过载：攻升防降";
                    break;
                default:
                    m.HpMul = 1.15f;
                    m.AtkAdd = 2f;
                    m.DefAdd = 2f;
                    break;
            }
        }

        private static void ApplyBoss(MechMods m, string key)
        {
            m.MechanismKey = string.IsNullOrEmpty(key) ? MechBossPhases : key;
            m.HpMul = 1.45f;
            m.AtkAdd = 2f;
            m.DefAdd = 3f;
            if (key == MechSignalJam)
            {
                m.HpMul = 1.35f;
                m.SpdAdd = 4f;
                m.AccAdd = -0.05f;
                m.NoteEn = "Signal intercept: jammed targeting, multi-form";
                m.NoteZh = "信号拦截：瞄准干扰，多形态";
                return;
            }

            m.NoteEn = "Boss form: multi-phase or heavy curve";
            m.NoteZh = "Boss 形态：多阶段或强化曲线";
        }
    }
}
