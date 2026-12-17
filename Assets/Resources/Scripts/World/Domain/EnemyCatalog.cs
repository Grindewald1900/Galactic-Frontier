using System;
using System.Collections.Generic;

namespace Assets.Resources.Scripts.World.Domain
{
    /// <summary>
    /// One configured phase of a boss. Phase 0 is the form the fight starts in.
    /// <see cref="leaveAtHpRatio"/> 0 means "when this phase's HP is depleted, enter the next form".
    /// </summary>
    public sealed class EnemyPhase
    {
        public string displayNameEn = "";
        public string displayNameZh = "";
        public string role = "";
        public string skillKey = "Asra";
        public float attack;
        public float defense;
        public float health;
        public float speed = 18f;
        public float leaveAtHpRatio;
        public string logEn = "";
        public string logZh = "";
    }

    public sealed class EnemyProfile
    {
        public string profileId = "";
        public string displayNameEn = "";
        public string displayNameZh = "";
        public string role = "";
        public string skillKey = "Asra";
        public int level = 1;
        public float attack;
        public float defense;
        public float health;
        public float speed = 18f;
        public EnemyPhase[] phases;
    }

    /// <summary>Deterministic enemy resolved from a profile or the shared level curve.</summary>
    public sealed class ResolvedEnemy
    {
        public string ProfileId;
        public string DisplayNameEn;
        public string DisplayNameZh;
        public string Role;
        public string SkillKey;
        public int Level;
        public float Attack;
        public float Defense;
        public float Health;
        public float Speed;
        public float Accuracy;
        public float Dodge;
        public float Critical;
        public float CriticalDamage;
        public float Energy;
        public int Power;
        public bool HasPhases;
        public BattleStageType StageType;
        public string MechanismKey;
        public string MechanismNoteEn;
        public string MechanismNoteZh;
    }

    /// <summary>
    /// Authored encounter enemies plus a deterministic curve for the rest of the encounter table.
    /// Recommended power uses <see cref="Assets.Resources.Scripts.Battle.Domain.CombatPowerRules"/>
    /// (same terms as player cards). Old stage hints (80–160) are not used.
    /// </summary>
    public static class EnemyCatalog
    {
        public const string PlaceholderSprite = "EnemyPlaceholder";

        /// <summary>Role (+ optional faction) → art under Images/Cards/Characters/.</summary>
        public static string PortraitKeyFor(
            string role,
            bool boss = false,
            string regionId = null,
            string encounterId = null,
            string profileId = null) =>
            EnemyPortraitRules.PortraitKey(role, boss, regionId, encounterId, profileId);
        public const float Accuracy = Assets.Resources.Scripts.Battle.Domain.CombatPowerRules.EnemyAccuracy;
        public const float Dodge = Assets.Resources.Scripts.Battle.Domain.CombatPowerRules.EnemyDodge;
        public const float Critical = Assets.Resources.Scripts.Battle.Domain.CombatPowerRules.EnemyCritical;
        public const float CriticalDamage = Assets.Resources.Scripts.Battle.Domain.CombatPowerRules.EnemyCriticalDamage;
        public const float Energy = Assets.Resources.Scripts.Battle.Domain.CombatPowerRules.EnemyEnergy;

        private static Dictionary<string, EnemyProfile> profiles;

        public static EnemyProfile Get(string profileId)
        {
            Ensure();
            if (string.IsNullOrEmpty(profileId)) return null;
            return profiles.TryGetValue(profileId, out var profile) ? profile : null;
        }

        public static bool IsEmptySlot(EncounterEnemySlot slot)
        {
            if (slot == null) return true;
            return string.IsNullOrEmpty(slot.profileId) && string.IsNullOrEmpty(slot.characterKey);
        }

        public static bool ShouldLeavePhase(float currentHp, float maxHp, float leaveAtHpRatio)
        {
            if (maxHp <= 0f) return true;
            if (leaveAtHpRatio <= 0f)
                return currentHp <= 0.01f;
            return currentHp / maxHp <= leaveAtHpRatio;
        }

        public static int Score(float health, float attack, float defense, float speed) =>
            Assets.Resources.Scripts.Battle.Domain.CombatPowerRules.Score(
                health, attack, defense, speed, Accuracy, Dodge, Critical, CriticalDamage, 0f, Energy);

        public static int RecommendedPower(string encounterId)
        {
            var encounter = EncounterCatalog.Get(encounterId);
            if (encounter?.enemies == null) return 0;
            var sum = 0;
            for (var i = 0; i < encounter.enemies.Length; i++)
            {
                var slot = encounter.enemies[i];
                if (IsEmptySlot(slot)) continue;
                var profile = string.IsNullOrEmpty(slot.profileId) ? null : Get(slot.profileId);
                if (profile?.phases != null && profile.phases.Length > 1)
                {
                    foreach (var phase in profile.phases)
                    {
                        if (phase == null) continue;
                        sum += Score(phase.health, phase.attack, phase.defense, phase.speed);
                    }

                    continue;
                }

                var resolved = Resolve(encounter, slot, i);
                if (resolved != null)
                    sum += resolved.Power;
            }

            return sum;
        }

        public static ResolvedEnemy Resolve(EncounterConfig encounter, EncounterEnemySlot slot, int index)
        {
            if (IsEmptySlot(slot)) return null;
            Ensure();
            if (!string.IsNullOrEmpty(slot.profileId))
            {
                var profile = Get(slot.profileId);
                return profile == null ? null : FromProfile(profile);
            }

            return FromCurve(encounter, slot, index);
        }

        private static void Ensure()
        {
            if (profiles != null) return;
            profiles = new Dictionary<string, EnemyProfile>();
            Add(Unit("drone_sweeper", "Sweep Drone", "清扫无人机", "Striker", "Asra", 1, 8f, 6f, 72f, 16f));

            Add(Unit("outer_lane_raider", "Lane Raider", "航道劫掠者", "Guard", "Magki", 1, 9f, 9f, 96f, 16f));
            Add(Unit("outer_lane_scout", "Lane Scout", "航道侦察艇", "Raider", "Sernia", 1, 8f, 5f, 64f, 20f));

            Add(Unit("outer_wreck_bruiser", "Wreck Bruiser", "残骸打手", "Guard", "Magki", 2, 8f, 8f, 84f, 16f));
            Add(Unit("outer_salvage_guard", "Salvage Guard", "拾荒守卫", "Raider", "Sernia", 2, 7f, 6f, 64f, 18f));
            Add(Unit("outer_hold_piercer", "Hold Piercer", "货舱穿刺者", "Raider", "Sernia", 2, 8f, 5f, 68f, 20f));

            Add(Unit("outer_escort_guard", "Escort Guard", "护航卫兵", "Guard", "Magki", 2, 10f, 12f, 120f, 16f));
            Add(Unit("outer_fast_boat", "Fast Boat", "高速掠袭艇", "Raider", "Sernia", 3, 13f, 6f, 90f, 24f));

            Add(Unit("outer_fog_striker", "Fog Striker", "雾中打手", "Striker", "Asra", 3, 12f, 8f, 100f, 18f));
            Add(Unit("outer_fog_caster", "Fog Caster", "熵雾术士", "Raider", "Sernia", 3, 12f, 7f, 90f, 18f));

            Add(Unit("outer_elite_command", "Elite Command", "精英指挥舰", "Guard", "Magki", 4, 12f, 16f, 150f, 16f));
            Add(Unit("outer_blockade", "Blockade Striker", "封锁打击者", "Striker", "Asra", 3, 11f, 10f, 110f, 17f));
            Add(Unit("outer_elite_rear", "Rear Raider", "后排突袭者", "Raider", "Sernia", 4, 13f, 8f, 100f, 21f));

            Add(Boss("outer_flagship", "Shield Hull", "劫掠旗舰·护盾",
                Phase("Shield Hull", "劫掠旗舰·护盾", "Guard", "Magki", 12f, 14f, 180f, 16f, 0f,
                    "The raid flagship's shield hull collapses.",
                    "护盾破裂，劫掠旗舰露出核心，改为后排突袭。"),
                Phase("Core Breach", "劫掠旗舰·核心", "Raider", "Sernia", 16f, 8f, 140f, 22f, 0f,
                    "The flagship core strikes the rear line.",
                    "核心暴露，旗舰开始后排突袭。")));

            Add(Unit("outer_scrap_drone", "Scrap Drone", "残骸无人机", "Striker", "Asra", 1, 7f, 5f, 60f, 16f));

            Add(Boss("mining_leviathan", "Shell Plate", "矿核巨兽·甲壳",
                Phase("Shell Plate", "矿核巨兽·甲壳", "Guard", "Magki", 14f, 18f, 210f, 16f, 0f,
                    "The ore leviathan's shell cracks.",
                    "甲壳崩裂，矿核过载并开始灼烧。"),
                Phase("Overload Core", "矿核巨兽·过载", "Striker", "Asra", 18f, 9f, 158f, 20f, 0f,
                    "The exposed core overloads.",
                    "矿核过载，巨兽改为灼烧打击。")));

            // Mining elite — shield pack (not just higher levels)
            Add(Unit("mining_elite_barge", "Drill Barge", "精英钻艇", "Guard", "Magki", 4, 11f, 20f, 180f, 14f));
            Add(Unit("mining_elite_spotter", "Ore Spotter", "矿脉标测者", "Raider", "Sernia", 3, 14f, 7f, 95f, 22f));

            // Rift elite — phase shift / board control
            Add(Unit("rift_elite_warden", "Warden Prime", "看守长", "Raider", "Sernia", 5, 16f, 10f, 130f, 26f));
            Add(Unit("rift_elite_mirror", "Mirror Blade", "镜像刃", "Hunter", "Cole", 5, 15f, 8f, 110f, 24f));

            // Abyss elite — leech volume
            Add(Unit("abyss_elite_shepherd", "Host Shepherd", "宿主牧者", "Guard", "Magki", 6, 14f, 18f, 200f, 15f));
            Add(Unit("abyss_elite_leech", "Leech Chorus", "噬能合唱", "Striker", "Asra", 6, 17f, 10f, 140f, 18f));

            // Convoy elite — mark / focus (early trade fork; below Abyss elites)
            Add(Unit("convoy_elite_cruiser", "Escort Breaker", "护航撕裂者", "Hunter", "Cole", 4, 15f, 10f, 130f, 18f));
            Add(Unit("convoy_elite_jammer", "Jam Picket", "干扰哨舰", "Raider", "Sernia", 3, 12f, 8f, 100f, 20f));

            // Frontier elite + boss
            Add(Unit("frontier_elite_veil", "Entropy Veil", "熵幕守卫", "Guard", "Magki", 7, 16f, 22f, 220f, 16f));
            Add(Unit("frontier_elite_gate", "Gatebreaker", "破门者", "Striker", "Asra", 7, 20f, 12f, 170f, 19f));
            Add(Boss("frontier_anchor_core", "Anchor Shell", "锚点核心·外壳",
                Phase("Anchor Shell", "锚点核心·外壳", "Guard", "Magki", 18f, 24f, 260f, 15f, 0f,
                    "The anchor shell cracks; entropy floods the lane.",
                    "外壳崩裂，熵流涌入航道。"),
                Phase("Core Surge", "锚点核心·涌动", "Raider", "Sernia", 24f, 12f, 200f, 24f, 0f,
                    "The exposed core surges the rear line.",
                    "核心暴露，开始后排涌动打击。")));

            // Midgame / late-content (Ch5–6) residual threats — mechanism-first, not flat ×N
            // Tuned vs recommended-power party: Normal ~85%, Elite ~60–70%, Boss ~35–45%.
            Add(Unit("mid_static_pylon", "Static Pylon", "静电塔", "Guard", "Magki", 7, 15f, 22f, 230f, 12f));
            Add(Unit("mid_static_drone", "Static Drone", "静电无人机", "Raider", "Sernia", 6, 17f, 10f, 135f, 21f));
            Add(Unit("mid_patrol_guard", "Workshop Patrol", "工坊巡逻", "Guard", "Magki", 5, 12f, 14f, 150f, 15f));
            Add(Unit("mid_patrol_raider", "Lane Skimmer", "航道掠艇", "Raider", "Sernia", 5, 14f, 8f, 110f, 19f));
            Add(Unit("mid_overcharge_core", "Overcharge Core", "过载核心", "Raider", "Sernia", 8, 21f, 8f, 155f, 21f));
            Add(Unit("mid_overcharge_cap", "Capacitor Guard", "电容护卫", "Guard", "Magki", 7, 14f, 13f, 175f, 16f));
            Add(Unit("mid_echo_scout", "Echo Scout", "回声侦察", "Hunter", "Cole", 6, 14f, 9f, 120f, 20f));
            Add(Unit("mid_echo_relay", "Echo Relay", "回声中继", "Raider", "Sernia", 6, 13f, 9f, 115f, 19f));
            Add(Unit("mid_signal_jammer", "Signal Jammer", "信号干扰机", "Raider", "Sernia", 8, 19f, 12f, 175f, 23f));
            Add(Unit("mid_signal_guard", "Signal Guard", "信号护卫", "Guard", "Magki", 8, 16f, 20f, 220f, 14f));
            Add(Boss("mid_signal_core", "Signal Core", "信号核心·外壳",
                Phase("Beacon Echo", "信标回声", "Guard", "Magki", 19f, 24f, 275f, 14f, 0f,
                    "The intercept core hardens into a beacon shell.",
                    "拦截核心硬化为信标外壳。"),
                Phase("Second Frontier Ping", "第二前沿脉冲", "Raider", "Sernia", 25f, 12f, 205f, 24f, 0f,
                    "A second-frontier ping tears the rear line.",
                    "第二前沿脉冲撕裂后排。")));
        }

        private static void Add(EnemyProfile profile)
        {
            if (profile == null || string.IsNullOrEmpty(profile.profileId)) return;
            profiles[profile.profileId] = profile;
        }

        private static EnemyProfile Unit(
            string id, string nameEn, string nameZh, string role, string skill,
            int level, float attack, float defense, float health, float speed) =>
            new EnemyProfile
            {
                profileId = id,
                displayNameEn = nameEn,
                displayNameZh = nameZh,
                role = role,
                skillKey = skill,
                level = level,
                attack = attack,
                defense = defense,
                health = health,
                speed = speed
            };

        private static EnemyProfile Boss(string id, string nameEn, string nameZh, params EnemyPhase[] phases)
        {
            var first = phases != null && phases.Length > 0 ? phases[0] : null;
            return new EnemyProfile
            {
                profileId = id,
                displayNameEn = nameEn,
                displayNameZh = nameZh,
                role = first?.role ?? "Boss",
                skillKey = first?.skillKey ?? "Magki",
                level = 4,
                attack = first?.attack ?? 10f,
                defense = first?.defense ?? 10f,
                health = first?.health ?? 100f,
                speed = first?.speed ?? 16f,
                phases = phases ?? Array.Empty<EnemyPhase>()
            };
        }

        private static EnemyPhase Phase(
            string nameEn, string nameZh, string role, string skill,
            float attack, float defense, float health, float speed, float leaveAtHpRatio,
            string logEn, string logZh) =>
            new EnemyPhase
            {
                displayNameEn = nameEn,
                displayNameZh = nameZh,
                role = role,
                skillKey = skill,
                attack = attack,
                defense = defense,
                health = health,
                speed = speed,
                leaveAtHpRatio = leaveAtHpRatio,
                logEn = logEn,
                logZh = logZh
            };

        private static ResolvedEnemy FromProfile(EnemyProfile profile)
        {
            var phase = profile.phases != null && profile.phases.Length > 0 ? profile.phases[0] : null;
            var attack = phase?.attack ?? profile.attack;
            var defense = phase?.defense ?? profile.defense;
            var health = phase?.health ?? profile.health;
            var speed = phase?.speed ?? profile.speed;
            var hasPhases = profile.phases != null && profile.phases.Length > 1;
            var mech = MechanismForProfile(profile.profileId, hasPhases);
            return new ResolvedEnemy
            {
                ProfileId = profile.profileId,
                DisplayNameEn = phase?.displayNameEn ?? profile.displayNameEn,
                DisplayNameZh = phase?.displayNameZh ?? profile.displayNameZh,
                Role = phase?.role ?? profile.role,
                SkillKey = phase?.skillKey ?? profile.skillKey,
                Level = Math.Max(1, profile.level),
                Attack = attack,
                Defense = defense,
                Health = health,
                Speed = speed,
                Accuracy = Accuracy,
                Dodge = Dodge,
                Critical = Critical,
                CriticalDamage = CriticalDamage,
                Energy = Energy,
                Power = Score(health, attack, defense, speed),
                HasPhases = hasPhases,
                StageType = hasPhases ? BattleStageType.Boss
                    : (profile.profileId != null && profile.profileId.Contains("elite")
                        ? BattleStageType.Elite
                        : BattleStageType.Normal),
                MechanismKey = mech.Key,
                MechanismNoteEn = mech.En,
                MechanismNoteZh = mech.Zh
            };
        }

        private static (string Key, string En, string Zh) MechanismForProfile(string profileId, bool hasPhases)
        {
            if (hasPhases)
                return (EnemyTierRules.MechBossPhases, "Multi-phase boss form", "多阶段 Boss 形态");
            if (string.IsNullOrEmpty(profileId))
                return (EnemyTierRules.MechNone, "", "");
            if (profileId.Contains("elite_command") || profileId.Contains("outer_elite"))
                return (EnemyTierRules.MechCommandAura, "Command aura: shields the pack", "指挥光环：为友军抬防");
            if (profileId.Contains("mining_elite"))
                return (EnemyTierRules.MechShieldPack, "Drill barge shield", "钻艇护盾");
            if (profileId.Contains("rift_elite"))
                return (EnemyTierRules.MechPhaseShift, "Phase shift / board control", "相位位移");
            if (profileId.Contains("abyss_elite"))
                return (EnemyTierRules.MechLeech, "Leech volume", "噬能堆血");
            if (profileId.Contains("convoy_elite"))
                return (EnemyTierRules.MechMarkTarget, "Mark focus fire", "标记集火");
            if (profileId.Contains("frontier_elite"))
                return (EnemyTierRules.MechEntropyVeil, "Entropy veil", "熵幕");
            if (profileId.Contains("mid_static"))
                return (EnemyTierRules.MechStaticField, "Static field", "静电场");
            if (profileId.Contains("mid_overcharge"))
                return (EnemyTierRules.MechOvercharge, "Overcharge", "过载");
            if (profileId.Contains("mid_echo"))
                return (EnemyTierRules.MechEchoPulse, "Echo pulse", "回声脉冲");
            if (profileId.Contains("mid_signal"))
                return (EnemyTierRules.MechSignalJam, "Signal jam", "信号干扰");
            if (profileId.Contains("mid_patrol"))
                return (EnemyTierRules.MechNone, "Workshop patrol", "工坊巡逻");
            if (profileId.Contains("fast_boat") || profileId.Contains("elite_rear"))
                return (EnemyTierRules.MechRearStrike, "Rear-line strike", "后排突袭");
            if (profileId.Contains("hold_piercer"))
                return (EnemyTierRules.MechHoldPierce, "Cargo-hold pierce", "货舱穿刺");
            if (profileId.Contains("fog"))
                return (EnemyTierRules.MechFogAccuracy, "Entropy fog accuracy", "熵雾命中");
            return (EnemyTierRules.MechNone, "", "");
        }

        /// <summary>
        /// Later nodes keep the encounter table but no longer roll tier or attack.
        /// Level comes from the slot. Role comes from the skill key.
        /// Elite/Boss apply <see cref="EnemyTierRules"/> mechanics (not flat ×N).
        /// </summary>
        private static ResolvedEnemy FromCurve(EncounterConfig encounter, EncounterEnemySlot slot, int index)
        {
            var level = Math.Max(1, slot.level);
            var skill = string.IsNullOrEmpty(slot.characterKey) ? "Asra" : slot.characterKey;
            var role = skill switch
            {
                "Magki" => "Guard",
                "Sernia" => "Raider",
                "Cole" => "Hunter",
                _ => "Striker"
            };
            var health = 70f + level * 20f;
            var attack = 7f + level * 1.5f;
            var defense = 5f + level * 1.5f;
            switch (role)
            {
                case "Guard":
                    health *= 1.15f;
                    defense += 3f;
                    attack -= 1f;
                    break;
                case "Raider":
                case "Hunter":
                    health *= 0.9f;
                    attack += 2f;
                    defense -= 1f;
                    break;
            }

            var speed = role == "Raider" || role == "Hunter" ? 22f : 16f;
            var accuracy = Accuracy;
            var dodge = Dodge;
            var critical = Critical;
            var stage = EnemyTierRules.InferStageType(encounter);
            var mods = EnemyTierRules.For(encounter, role, encounter != null && encounter.isBoss);
            health *= mods.HpMul;
            attack += mods.AtkAdd;
            defense += mods.DefAdd;
            speed += mods.SpdAdd;
            accuracy = Math.Max(0.05f, Math.Min(1f, accuracy + mods.AccAdd));
            dodge = Math.Max(0f, Math.Min(0.9f, dodge + mods.DodgeAdd));
            critical = Math.Max(0f, Math.Min(0.9f, critical + mods.CritAdd));
            if (!string.IsNullOrEmpty(mods.RoleOverride))
                role = mods.RoleOverride;
            if (!string.IsNullOrEmpty(mods.SkillOverride))
                skill = mods.SkillOverride;
            if (encounter != null && encounter.isBoss)
                stage = BattleStageType.Boss;

            var nameEn = encounter == null || string.IsNullOrEmpty(encounter.displayName)
                ? role
                : encounter.displayName;
            var nameZh = encounter == null || string.IsNullOrEmpty(encounter.displayNameZh)
                ? role
                : encounter.displayNameZh;
            var suffix = role switch
            {
                "Guard" => "卫兵",
                "Raider" => "突袭者",
                "Hunter" => "猎手",
                _ => "打击者"
            };
            return new ResolvedEnemy
            {
                ProfileId = (encounter?.encounterId ?? "enc") + "#" + index,
                DisplayNameEn = nameEn + " " + role + " " + (index + 1),
                DisplayNameZh = nameZh + suffix + (index + 1),
                Role = role,
                SkillKey = skill,
                Level = level,
                Attack = attack,
                Defense = defense,
                Health = health,
                Speed = speed,
                Accuracy = accuracy,
                Dodge = dodge,
                Critical = critical,
                CriticalDamage = CriticalDamage,
                Energy = Energy,
                Power = Assets.Resources.Scripts.Battle.Domain.CombatPowerRules.Score(
                    health, attack, defense, speed, accuracy, dodge, critical, CriticalDamage, 0f, Energy),
                HasPhases = false,
                StageType = stage,
                MechanismKey = mods.MechanismKey,
                MechanismNoteEn = mods.NoteEn,
                MechanismNoteZh = mods.NoteZh
            };
        }
    }
}
