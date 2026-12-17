using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Assets.Resources.Scripts.Battle.Domain
{
    /// <summary>
    /// Player-card combat budget: shared level curve + archetype role mix + rarity expertise budget.
    /// Keeps total power on a single formula while roles redistribute ATK/DEF/HP/SPD.
    /// </summary>
    public static class CardBalanceRules
    {
        public const float OutlierTolerance = 0.12f;

        /// <summary>Level-1 naked baseline matching BaseAttributes.json (no expertise).</summary>
        public static readonly StatBlock Level1Base = new StatBlock(
            health: 100f, attack: 10f, defense: 10f, speed: 30f,
            accuracy: 0.8f, dodge: 0.1f, critical: 0.1f, criticalDamage: 1.2f,
            damageReduction: 0f, energyRate: 10f);

        /// <summary>Per-level growth matching BaseAttributes.json (+50 HP, +5 ATK/DEF).</summary>
        public const float HpPerLevel = 50f;
        public const float AtkPerLevel = 5f;
        public const float DefPerLevel = 5f;

        public sealed class StatBlock
        {
            public float Health;
            public float Attack;
            public float Defense;
            public float Speed;
            public float Accuracy;
            public float Dodge;
            public float Critical;
            public float CriticalDamage;
            public float DamageReduction;
            public float EnergyRate;

            public StatBlock(
                float health, float attack, float defense, float speed,
                float accuracy, float dodge, float critical, float criticalDamage,
                float damageReduction, float energyRate)
            {
                Health = health;
                Attack = attack;
                Defense = defense;
                Speed = speed;
                Accuracy = accuracy;
                Dodge = dodge;
                Critical = critical;
                CriticalDamage = criticalDamage;
                DamageReduction = damageReduction;
                EnergyRate = energyRate;
            }

            public int Power => CombatPowerRules.Score(
                Health, Attack, Defense, Speed,
                Accuracy, Dodge, Critical, CriticalDamage,
                DamageReduction, EnergyRate);
        }

        /// <summary>Role mix multipliers applied on top of the shared level curve (product ≈ 1 for primary trio).</summary>
        public sealed class RoleBudget
        {
            public string RoleId;
            public string Archetype;
            public float HpMul;
            public float AtkMul;
            public float DefMul;
            public float SpdMul;
            public string SkillTag;
            public string SkillZh;

            public RoleBudget(
                string roleId, string archetype,
                float hpMul, float atkMul, float defMul, float spdMul,
                string skillTag, string skillZh)
            {
                RoleId = roleId;
                Archetype = archetype;
                HpMul = hpMul;
                AtkMul = atkMul;
                DefMul = defMul;
                SpdMul = spdMul;
                SkillTag = skillTag;
                SkillZh = skillZh;
            }
        }

        private static readonly Dictionary<string, RoleBudget> Roles = new Dictionary<string, RoleBudget>(StringComparer.OrdinalIgnoreCase)
        {
            ["Assassin"] = new RoleBudget("assassin", "Assassin", 0.90f, 1.15f, 0.85f, 1.20f, "back_strike", "后排突袭"),
            ["Magician"] = new RoleBudget("caster", "Magician", 0.92f, 1.20f, 0.88f, 1.00f, "aoe_freeze", "范围冻结"),
            ["Mechanician"] = new RoleBudget("support", "Mechanician", 1.00f, 0.95f, 1.00f, 0.95f, "front_debuff", "前排破甲"),
            ["Monster"] = new RoleBudget("guard", "Monster", 1.20f, 0.90f, 1.25f, 0.90f, "front_stun", "前排眩晕"),
            ["Warrior"] = new RoleBudget("guard", "Warrior", 1.15f, 0.95f, 1.20f, 0.92f, "front_stun", "前排眩晕"),
            ["Potioneer"] = new RoleBudget("support", "Potioneer", 1.05f, 0.90f, 0.95f, 1.05f, "utility_burn", "灼烧辅助"),
            ["Default"] = new RoleBudget("striker", "Default", 1.00f, 1.00f, 1.00f, 1.00f, "basic", "基础打击"),
        };

        /// <summary>Deterministic midpoints for character-kit expertises (replaces Random.Range on kit apply).</summary>
        public static float ExpertiseMidpoint(string tierName)
        {
            switch (NormalizeTier(tierName))
            {
                case "SS": return 0.95f;
                case "S": return 0.60f;
                case "A": return 0.40f;
                case "B": return 0.205f;
                case "C": return 0.12f;
                case "D": return 0.07f;
                case "E": return 0.05f;
                default: return 0f;
            }
        }

        /// <summary>Expected expertise budget contribution to panel multipliers by rarity.</summary>
        public static float TierExpertiseBudget(string tierName)
        {
            switch (NormalizeTier(tierName))
            {
                case "SS": return 0.90f;
                case "S": return 0.55f;
                case "A": return 0.35f;
                case "B": return 0.20f;
                case "C": return 0.12f;
                case "D": return 0.07f;
                case "E": return 0.05f;
                default: return 0f;
            }
        }

        public static RoleBudget GetRole(string archetype)
        {
            if (string.IsNullOrEmpty(archetype)) return Roles["Default"];
            return Roles.TryGetValue(archetype, out var role) ? role : Roles["Default"];
        }

        public static StatBlock BaseAtLevel(int level)
        {
            var lv = Math.Max(1, level);
            return new StatBlock(
                health: Level1Base.Health + (lv - 1) * HpPerLevel,
                attack: Level1Base.Attack + (lv - 1) * AtkPerLevel,
                defense: Level1Base.Defense + (lv - 1) * DefPerLevel,
                speed: Level1Base.Speed,
                accuracy: Level1Base.Accuracy,
                dodge: Level1Base.Dodge,
                critical: Level1Base.Critical,
                criticalDamage: Level1Base.CriticalDamage,
                damageReduction: Level1Base.DamageReduction,
                energyRate: Level1Base.EnergyRate);
        }

        /// <summary>
        /// Expected panel stats for a card of given level / archetype / rarity with no rolled extras.
        /// Character-kit midpoints are folded in via <see cref="KitMultipliers"/>.
        /// </summary>
        public static StatBlock ExpectedPanel(int level, string archetype, string tierName)
        {
            var bas = BaseAtLevel(level);
            var role = GetRole(archetype);
            var kit = KitMultipliers(archetype);
            var tierBudget = TierExpertiseBudget(tierName);
            // Spread rarity budget into the role's primary stats (keeps total power on curve).
            var atkMul = role.AtkMul * kit.AtkMul * (1f + tierBudget * 0.35f);
            var defMul = role.DefMul * kit.DefMul * (1f + tierBudget * 0.25f);
            var hpMul = role.HpMul * kit.HpMul * (1f + tierBudget * 0.40f);
            var spdMul = role.SpdMul * kit.SpdMul;
            return new StatBlock(
                health: bas.Health * hpMul,
                attack: bas.Attack * atkMul,
                defense: bas.Defense * defMul,
                speed: bas.Speed * spdMul,
                accuracy: bas.Accuracy * kit.AccMul,
                dodge: bas.Dodge * kit.DodgeMul,
                critical: bas.Critical * kit.CritMul,
                criticalDamage: bas.CriticalDamage * kit.CritDmgMul,
                damageReduction: bas.DamageReduction + kit.DrAdd,
                energyRate: bas.EnergyRate * kit.EnergyMul);
        }

        public static int ExpectedPower(int level, string archetype, string tierName) =>
            ExpectedPanel(level, archetype, tierName).Power;

        public static bool IsOnCurve(int actualPower, int expectedPower, float tolerance = OutlierTolerance)
        {
            if (expectedPower <= 0) return actualPower <= 0;
            var ratio = actualPower / (float)expectedPower;
            return ratio >= 1f - tolerance && ratio <= 1f + tolerance;
        }

        /// <summary>Roster kit metadata for docs / validators (skills are C# strategies; tags are balance labels).</summary>
        public static IReadOnlyList<CardKitRow> RosterKits()
        {
            return new[]
            {
                Kit("Asra", "Mechanician", "E–SS", "front_debuff", "前排破甲连击"),
                Kit("Magki", "Monster", "E–SS", "front_stun", "前排眩晕坦克"),
                Kit("Sernia", "Magician", "E–SS", "aoe_freeze", "范围冻结"),
                Kit("Cole", "Assassin", "E–SS", "back_strike", "后排刺客"),
                Kit("Ibalon", "Warrior", "E–SS", "front_stun", "前排眩晕"),
                Kit("Vex", "Mechanician", "E–SS", "burn_strike", "灼烧打击"),
                Kit("Kael", "Warrior", "E–SS", "front_stun", "前排眩晕"),
                Kit("Lyra", "Magician", "E–SS", "aoe_freeze", "范围冻结"),
                Kit("Groth", "Monster", "E–SS", "front_stun", "前排眩晕"),
                Kit("Nyx", "Assassin", "E–SS", "burn_strike", "灼烧突袭"),
                Kit("Orin", "Magician", "E–SS", "aoe_freeze", "范围冻结"),
                Kit("Rynn", "Potioneer", "E–SS", "burn_strike", "灼烧辅助"),
                Kit("Dax", "Warrior", "E–SS", "template", "模板技能"),
                Kit("Mira", "Magician", "E–SS", "template", "模板技能"),
                Kit("Solen", "Mechanician", "E–SS", "template", "模板技能"),
                Kit("Brann", "Monster", "E–SS", "template", "模板技能"),
                Kit("Tess", "Assassin", "E–SS", "template", "模板技能"),
                Kit("Juno", "Potioneer", "E–SS", "template", "模板技能"),
                Kit("Pike", "Warrior", "E–SS", "template", "模板技能"),
                Kit("Wren", "Magician", "E–SS", "template", "模板技能"),
                Kit("Hale", "Mechanician", "E–SS", "template", "模板技能"),
                Kit("Zara", "Assassin", "E–SS", "template", "模板技能"),
                Kit("Keth", "Monster", "E–SS", "template", "模板技能"),
                Kit("Voss", "Warrior", "E–SS", "template", "模板技能"),
                Kit("Nira", "Magician", "E–SS", "template", "模板技能"),
                Kit("Quill", "Potioneer", "E–SS", "template", "模板技能"),
                Kit("Draven", "Assassin", "E–SS", "template", "模板技能"),
                Kit("Sable", "Mechanician", "E–SS", "template", "模板技能"),
                Kit("Yara", "Magician", "E–SS", "template", "模板技能"),
                Kit("Thorn", "Monster", "E–SS", "template", "模板技能"),
                Kit("Cinder", "Assassin", "E–SS", "template", "模板技能"),
                Kit("Rook", "Warrior", "E–SS", "template", "模板技能"),
                Kit("Faye", "Potioneer", "E–SS", "template", "模板技能"),
                Kit("Lumen", "Magician", "E–SS", "template", "模板技能"),
                Kit("Ash", "Mechanician", "E–SS", "template", "模板技能"),
                Kit("Korin", "Monster", "E–SS", "template", "模板技能"),
                Kit("Vega", "Assassin", "E–SS", "template", "模板技能"),
                // Late-content midgame (lower spawn weight in Batch3)
                Kit("Pax", "Warrior", "E–SS", "front_stun", "前排眩晕"),
                Kit("Ion", "Magician", "E–SS", "aoe_freeze", "范围冻结"),
                Kit("Seraph", "Mechanician", "E–SS", "burn_strike", "灼烧打击"),
                Kit("Flint", "Assassin", "E–SS", "burn_strike", "灼烧突袭"),
                Kit("Luna", "Assassin", "D–SS", "back_burn", "后排灼烧"),
            };
        }

        public sealed class CardKitRow
        {
            public string Name;
            public string Archetype;
            public string TierRange;
            public string SkillTag;
            public string SkillZh;
            public int PowerLv1E;
            public int PowerLv5B;
            public int PowerLv10A;
        }

        public static string BuildMarkdownTable()
        {
            var sb = new StringBuilder();
            sb.AppendLine("| 角色 | 职业 | 稀有度 | 技能标签 | Lv1/E 战力 | Lv5/B 战力 | Lv10/A 战力 | 成长要点 |");
            sb.AppendLine("| --- | --- | --- | --- | ---: | ---: | ---: | --- |");
            foreach (var kit in RosterKits())
            {
                var role = GetRole(kit.Archetype);
                sb.Append("| ").Append(kit.Name)
                    .Append(" | ").Append(kit.Archetype)
                    .Append(" | ").Append(kit.TierRange)
                    .Append(" | ").Append(kit.SkillZh)
                    .Append(" | ").Append(kit.PowerLv1E.ToString(CultureInfo.InvariantCulture))
                    .Append(" | ").Append(kit.PowerLv5B.ToString(CultureInfo.InvariantCulture))
                    .Append(" | ").Append(kit.PowerLv10A.ToString(CultureInfo.InvariantCulture))
                    .Append(" | HP×").Append(role.HpMul.ToString("0.00", CultureInfo.InvariantCulture))
                    .Append(" ATK×").Append(role.AtkMul.ToString("0.00", CultureInfo.InvariantCulture))
                    .Append(" DEF×").Append(role.DefMul.ToString("0.00", CultureInfo.InvariantCulture))
                    .Append(" SPD×").Append(role.SpdMul.ToString("0.00", CultureInfo.InvariantCulture))
                    .AppendLine(" |");
            }

            return sb.ToString();
        }

        public static IReadOnlyList<(int Level, int PowerE, int PowerB, int PowerA)> GrowthCurveSample(
            string archetype, int maxLevel = 20)
        {
            var list = new List<(int, int, int, int)>();
            for (var lv = 1; lv <= maxLevel; lv++)
            {
                list.Add((
                    lv,
                    ExpectedPower(lv, archetype, "E"),
                    ExpectedPower(lv, archetype, "B"),
                    ExpectedPower(lv, archetype, "A")));
            }

            return list;
        }

        private sealed class KitMul
        {
            public float HpMul = 1f;
            public float AtkMul = 1f;
            public float DefMul = 1f;
            public float SpdMul = 1f;
            public float AccMul = 1f;
            public float DodgeMul = 1f;
            public float CritMul = 1f;
            public float CritDmgMul = 1f;
            public float EnergyMul = 1f;
            public float DrAdd;
        }

        /// <summary>Matches CardDataManager.GetCharacterExpertises midpoints folded as panel multipliers.</summary>
        private static KitMul KitMultipliers(string archetype)
        {
            var kit = new KitMul();
            switch ((archetype ?? "").Trim())
            {
                case "Magician":
                    kit.AtkMul += ExpertiseMidpoint("B");
                    kit.CritMul += ExpertiseMidpoint("C");
                    kit.CritDmgMul += ExpertiseMidpoint("E");
                    break;
                case "Warrior":
                case "Monster":
                    kit.HpMul += ExpertiseMidpoint("B");
                    kit.DefMul += ExpertiseMidpoint("C");
                    kit.DrAdd += ExpertiseMidpoint("E");
                    break;
                default:
                    kit.EnergyMul += ExpertiseMidpoint("A");
                    kit.AccMul += ExpertiseMidpoint("C");
                    kit.HpMul += ExpertiseMidpoint("E");
                    break;
            }

            return kit;
        }

        private static CardKitRow Kit(string name, string archetype, string tiers, string tag, string zh)
        {
            return new CardKitRow
            {
                Name = name,
                Archetype = archetype,
                TierRange = tiers,
                SkillTag = tag,
                SkillZh = zh,
                PowerLv1E = ExpectedPower(1, archetype, "E"),
                PowerLv5B = ExpectedPower(5, archetype, "B"),
                PowerLv10A = ExpectedPower(10, archetype, "A")
            };
        }

        private static string NormalizeTier(string tierName)
        {
            if (string.IsNullOrEmpty(tierName)) return "";
            var t = tierName.Trim();
            if (t.StartsWith("Tier", StringComparison.OrdinalIgnoreCase))
                t = t.Substring(4);
            return t.ToUpperInvariant();
        }
    }
}
