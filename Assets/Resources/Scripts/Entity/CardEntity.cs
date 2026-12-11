using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.Battle.Domain;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.CharacterPanel;
using Assets.Resources.Scripts.Economy;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.Progression.Domain;
using Assets.Resources.Scripts.Props;
using Assets.Resources.Scripts.Utils;
using EnergyRankKind = Assets.Resources.Scripts.Progression.Domain.EnergyRank;

namespace Assets.Resources.Scripts.Entity
{
    /// <summary>
    /// Serializable source of truth for a collectible character card.
    /// It contains persistent identity and progression data plus transient battle multipliers.
    /// Card MonoBehaviours render and animate this model but do not own its gameplay state.
    /// </summary>
    /// <remarks>
    /// JsonUtility serializes fields rather than properties. Keep the public backing fields compatible
    /// with existing saves, and avoid reordering persisted enums without a migration.
    /// </remarks>
    [Serializable]
    public class CardEntity
    {
        public string cardName = "";
        public CharacterName characterName = CharacterName.Default;
        public LineupPosition position = LineupPosition.None;
        public Archetype archetype;
        public string id = "";
        public float power = 0f; // shown on main panel
        /// <summary>P2 AFK farm wear; pauses AutoCombat at WorldConstants.FarmWearPauseThreshold.</summary>
        public int farmWear;
        public CardSource cardSource = CardSource.None;
        public CardBoundReason boundReason = CardBoundReason.None;
        public int energyRank;
        public float storedCombatXp;
        public int gatherSkill = 1;
        public int craftSkill = 1;
        public int scanSkill = 1;
        public int navSkill = 1;
        public int logisticsSkill = 1;
        public float gatherXp;
        public float craftXp;
        public float scanXp;
        public float navXp;
        public float logisticsXp;
        public float storedGatherXp;
        public float storedCraftXp;
        public float storedScanXp;
        public float storedNavXp;
        public float storedLogisticsXp;
        public int craftSpec;
        public int gatherSpec;

        public EnergyRankKind EnergyRank
        {
            get => ProgressionRules.ClampRank((EnergyRankKind)energyRank);
            set
            {
                var next = (int)ProgressionRules.ClampRank(value);
                if (next == energyRank) return;
                energyRank = next;
                CalculatePower();
            }
        }

        public int Level
        {
            get => level;
            set
            {
                level = value;
                CalculatePower();
            }
        } // shown on main panel
        public bool EvolutionPending
        {
            get => evolutionPending;
            set
            {
                evolutionPending = value;
                CalculatePower();
            }
        }
        public float CurrentExp
        {
            get => currentExp;
            set
            {
                currentExp = value;
                CalculatePower();
            }
        }
        public float ExpToNextLevel
        {
            get => expToLevelUp;
            set
            {
                expToLevelUp = value;
                CalculatePower();
            }
        }
        public CharacterTier CharacterTier
        {
            get => characterTier;
            set
            {
                characterTier = value;
                CalculatePower();
            }
        }
        public float Health
        {
            get => health;
            set
            {
                health = value;
                CalculatePower();
            }
        }
        public float Attack
        {
            get => attack;
            set
            {
                attack = value;
                CalculatePower();
            }
        }
        public float Defense
        {
            get => defense;
            set
            {
                defense = value;
                CalculatePower();
            }
        }
        public float Accuracy
        {
            get => accuracy;
            set
            {
                accuracy = value;
                CalculatePower();
            }
        }
        public float Dodge
        {
            get => dodge;
            set
            {
                dodge = value;
                CalculatePower();
            }
        }
        public float Critical
        {
            get => critical;
            set
            {
                critical = value;
                CalculatePower();
            }
        }
        public float CriticalDamage
        {
            get => criticalDamage;
            set
            {
                criticalDamage = value;
                CalculatePower();
            }
        }
        public float DamageReduction
        {
            get => damageReduction;
            set
            {
                damageReduction = value;
                CalculatePower();
            }
        }
        public float EnergyGenerateRate
        {
            get => energyGenerateRate;
            set
            {
                energyGenerateRate = value;
                CalculatePower();
            }
        }
        public float Speed
        {
            get => speed;
            set
            {
                speed = value;
                CalculatePower();
            }
        }
        public float expToLevelUp = 50f;
        public CharacterTier characterTier = CharacterTier.None; // shown on main panel
        public float health = 100f;
        public float attack = 10f;
        public float defense = 10f;
        public float accuracy = 0.8f;
        public float dodge = 0.1f;
        public float critical = 0.1f;
        public float criticalDamage = 1.2f;
        public float damageReduction = 0f;
        public float energyGenerateRate = 10f;
        public float speed = 30f;
        public float currentExp; // Backing field
        public int level; // Backing field
        public bool evolutionPending; // Backing field
        public float maxEnergy = 100f;
        public float maxAttack = 100f;
        public float score = 5f;
        /// <summary>Sprite name under Images/Cards/Characters. Encounter enemies use EnemyPlaceholder.</summary>
        public string portraitKey = "";
        /// <summary>EnemyCatalog profile id. Empty on player cards.</summary>
        public string enemyProfileId = "";
        /// <summary>Zero-based phase index for a configured boss. Zero on everyone else.</summary>
        public int enemyPhaseIndex;
        /// <summary>
        /// All the card attributes and expertises are stored here.
        /// </summary>
        ///<remarks>
        /// All expertises for a card, should be applied to <see cref="CardPreviewController"/>
        /// battleAttributes should be applied to <see cref="BattleController"/>
        /// </remarks>
        public List<ExpertiseEntity> expertises = new();
        // Each archetype should have its own specialization
        public List<ExpertiseEntity> characterExpertises = new();
        public List<SkillEntity> skills = new();
        // Displayed attributes = base value * characterAttrs * panelAttrs.
        // Battle attributes add battleAttrs as a final transient multiplier layer.
        Dictionary<Status.AttributeType, float> characterAttrs = new();
        Dictionary<Status.AttributeType, float> panelAttrs = new();
        Dictionary<Status.AttributeType, float> battleAttrs = new();
        /// <summary>Raised whenever a derived value changes and views should refresh.</summary>
        public event Action OnDataChanged;

        /// <summary>Raised after an energy-rank breakthrough applies.</summary>
        public event Action OnCardUpgraded;
        private static int persistSuppress;

        public void NotifyRankAscended() => OnCardUpgraded?.Invoke();

        public static void BeginBatchPersist() => persistSuppress++;

        public static void EndBatchPersist(bool flush)
        {
            if (persistSuppress > 0)
                persistSuppress--;
            if (persistSuppress == 0 && flush)
                DataUtil.Instance?.SaveCardData(CardListManager.Instance?.cardEntities);
        }

        public CardEntity()
        {
            id = Guid.NewGuid().ToString();
            InitAttributes();
            UpdateExpertises();
        }

        private void InitAttributes()
        {
            foreach (Status.AttributeType attribute in Enum.GetValues(typeof(Status.AttributeType)))
            {
                characterAttrs[attribute] = 1f;
                panelAttrs[attribute] = 1f;
                battleAttrs[attribute] = 1f;
            }
            if (characterName != CharacterName.Default)
            {
                characterExpertises = CardDataManager.Instance.GetCharacterExpertises(characterName);
            }
        }

        private void UpdateExpertises()
        {
            foreach (ExpertiseEntity expertise in expertises)
            {
                panelAttrs[expertise.attributeType] += expertise.value;
            }
        }

        private void UpdateCharacterExpertises()
        {
            foreach (ExpertiseEntity expertise in characterExpertises)
            {
                characterAttrs[expertise.attributeType] += expertise.value;
            }
        }

        /// <summary>Applies a battle-only multiplier delta without changing persisted base stats.</summary>
        public void ChangeBattleAttribute(Status.AttributeType attributeType, float value)
        {
            battleAttrs[attributeType] += value;
        }

        public void AddExpertise(ExpertiseEntity expertise)
        {
            if (expertises.Contains(expertise))
            {
                return;
            }
            expertises.Add(expertise);
            // Sort the expertises by tier
            expertises.Sort((a, b) => b.expertiseTier.CompareTo(a.expertiseTier));
            UpdateExpertises();
        }

        public void RemoveExpertise(ExpertiseEntity expertise)
        {
            if (!expertises.Contains(expertise))
            {
                return;
            }
            expertises.Remove(expertise);
            UpdateExpertises();
        }

        /// <summary>Adds battle experience, levels automatically, and banks overflow at the energy-rank cap.</summary>
        public void AddExperience(float exp)
        {
            if (exp <= 0f) return;
            EnsureProgressionDefaults();
            var state = new CombatXpState
            {
                Level = Level,
                CurrentXp = CurrentExp,
                ExpToNext = ExpToNextLevel,
                StoredXp = storedCombatXp
            };
            var before = Level;
            state = ProgressionRules.ApplyCombatXp(state, EnergyRank, exp);
            ApplyCombatState(state);
            if (Level != before)
                RefreshBaseAttributes();
        }

        /// <summary>
        /// Refreshes a battle snapshot from its persistent card without touching transient battle
        /// attributes or the current HP/energy held by the Card view.
        /// </summary>
        public void ApplyProgressionFrom(CardEntity source)
        {
            if (source == null || ReferenceEquals(this, source)) return;

            energyRank = source.energyRank;
            storedCombatXp = source.storedCombatXp;
            gatherSkill = source.gatherSkill;
            craftSkill = source.craftSkill;
            scanSkill = source.scanSkill;
            navSkill = source.navSkill;
            logisticsSkill = source.logisticsSkill;
            gatherXp = source.gatherXp;
            craftXp = source.craftXp;
            scanXp = source.scanXp;
            navXp = source.navXp;
            logisticsXp = source.logisticsXp;
            storedGatherXp = source.storedGatherXp;
            storedCraftXp = source.storedCraftXp;
            storedScanXp = source.storedScanXp;
            storedNavXp = source.storedNavXp;
            storedLogisticsXp = source.storedLogisticsXp;
            craftSpec = source.craftSpec;
            gatherSpec = source.gatherSpec;
            expToLevelUp = source.expToLevelUp;
            characterTier = source.characterTier;
            health = source.health;
            attack = source.attack;
            defense = source.defense;
            accuracy = source.accuracy;
            dodge = source.dodge;
            critical = source.critical;
            criticalDamage = source.criticalDamage;
            damageReduction = source.damageReduction;
            energyGenerateRate = source.energyGenerateRate;
            speed = source.speed;
            currentExp = source.currentExp;
            level = source.level;
            evolutionPending = source.evolutionPending;
            maxEnergy = source.maxEnergy;
            maxAttack = source.maxAttack;
            score = source.score;
            CalculatePower();
        }

        private void ApplyCombatState(CombatXpState state)
        {
            level = state.Level;
            currentExp = state.CurrentXp;
            expToLevelUp = state.ExpToNext;
            storedCombatXp = state.StoredXp;
            evolutionPending = state.AtCap && EnergyRank < EnergyRankKind.S;
            CalculatePower();
        }

        public void DumpStoredCombatXp()
        {
            EnsureProgressionDefaults();
            var before = Level;
            var state = new CombatXpState
            {
                Level = Level,
                CurrentXp = CurrentExp,
                ExpToNext = ExpToNextLevel,
                StoredXp = storedCombatXp
            };
            state = ProgressionRules.DumpStoredCombatXp(state, EnergyRank);
            ApplyCombatState(state);
            if (Level != before)
                RefreshBaseAttributes();
        }

        public ProfessionXpState AddProfessionExperience(ProfessionSkill skill, float exp)
        {
            EnsureProgressionDefaults();
            var state = ReadProfessionState(skill);
            var before = state.Level;
            state = ProgressionRules.ApplyProfessionXp(state, EnergyRank, exp);
            WriteProfessionState(skill, state);
            if (state.Level != before)
                CalculatePower();
            return state;
        }

        public void DumpStoredProfessionXp()
        {
            EnsureProgressionDefaults();
            foreach (ProfessionSkill skill in new[]
            {
                ProfessionSkill.Gather, ProfessionSkill.Craft, ProfessionSkill.Scan,
                ProfessionSkill.Navigate, ProfessionSkill.Logistics
            })
            {
                var state = ReadProfessionState(skill);
                state = ProgressionRules.DumpStoredProfessionXp(state, EnergyRank);
                WriteProfessionState(skill, state);
            }
        }

        public int GetProfessionLevel(ProfessionSkill skill)
        {
            EnsureProgressionDefaults();
            return skill switch
            {
                ProfessionSkill.Gather => gatherSkill,
                ProfessionSkill.Craft => craftSkill,
                ProfessionSkill.Scan => scanSkill,
                ProfessionSkill.Navigate => navSkill,
                ProfessionSkill.Logistics => logisticsSkill,
                _ => 1
            };
        }

        public float GetProfessionXp(ProfessionSkill skill)
        {
            EnsureProgressionDefaults();
            return skill switch
            {
                ProfessionSkill.Gather => gatherXp,
                ProfessionSkill.Craft => craftXp,
                ProfessionSkill.Scan => scanXp,
                ProfessionSkill.Navigate => navXp,
                ProfessionSkill.Logistics => logisticsXp,
                _ => 0f
            };
        }

        public float GetProfessionStoredXp(ProfessionSkill skill)
        {
            EnsureProgressionDefaults();
            return skill switch
            {
                ProfessionSkill.Gather => storedGatherXp,
                ProfessionSkill.Craft => storedCraftXp,
                ProfessionSkill.Scan => storedScanXp,
                ProfessionSkill.Navigate => storedNavXp,
                ProfessionSkill.Logistics => storedLogisticsXp,
                _ => 0f
            };
        }

        public ProfessionSpec GetProfessionSpec(ProfessionSkill skill) => skill switch
        {
            ProfessionSkill.Craft => (ProfessionSpec)craftSpec,
            ProfessionSkill.Gather => (ProfessionSpec)gatherSpec,
            _ => ProfessionSpec.None
        };

        public void SetProfessionSpec(ProfessionSkill skill, ProfessionSpec spec)
        {
            if (skill == ProfessionSkill.Craft) craftSpec = (int)spec;
            else if (skill == ProfessionSkill.Gather) gatherSpec = (int)spec;
        }

        public void EnsureProgressionDefaults()
        {
            if (gatherSkill < 1) gatherSkill = 1;
            if (craftSkill < 1) craftSkill = 1;
            if (scanSkill < 1) scanSkill = 1;
            if (navSkill < 1) navSkill = 1;
            if (logisticsSkill < 1) logisticsSkill = 1;
            EnergyRank = EnergyRank;
            if (level < 1) level = 1;

            var beforeLevel = level;
            var combat = ProgressionRules.ApplyCombatXp(
                new CombatXpState
                {
                    Level = level,
                    CurrentXp = currentExp,
                    ExpToNext = expToLevelUp,
                    StoredXp = storedCombatXp
                },
                EnergyRank,
                0f);
            level = combat.Level;
            currentExp = combat.CurrentXp;
            expToLevelUp = combat.ExpToNext;
            storedCombatXp = combat.StoredXp;
            evolutionPending = level >= ProgressionRules.CombatCap(EnergyRank) && EnergyRank < EnergyRankKind.S;

            foreach (var skill in new[]
            {
                ProfessionSkill.Gather, ProfessionSkill.Craft, ProfessionSkill.Scan,
                ProfessionSkill.Navigate, ProfessionSkill.Logistics
            })
            {
                WriteProfessionState(skill, ProgressionRules.ApplyProfessionXp(
                    ReadProfessionState(skill), EnergyRank, 0f));
            }

            if (level != beforeLevel)
                RefreshBaseAttributes();
        }

        private ProfessionXpState ReadProfessionState(ProfessionSkill skill) => skill switch
        {
            ProfessionSkill.Gather => new ProfessionXpState { Level = gatherSkill, CurrentXp = gatherXp, StoredXp = storedGatherXp },
            ProfessionSkill.Craft => new ProfessionXpState { Level = craftSkill, CurrentXp = craftXp, StoredXp = storedCraftXp },
            ProfessionSkill.Scan => new ProfessionXpState { Level = scanSkill, CurrentXp = scanXp, StoredXp = storedScanXp },
            ProfessionSkill.Navigate => new ProfessionXpState { Level = navSkill, CurrentXp = navXp, StoredXp = storedNavXp },
            ProfessionSkill.Logistics => new ProfessionXpState { Level = logisticsSkill, CurrentXp = logisticsXp, StoredXp = storedLogisticsXp },
            _ => new ProfessionXpState { Level = 1 }
        };

        private void WriteProfessionState(ProfessionSkill skill, ProfessionXpState state)
        {
            switch (skill)
            {
                case ProfessionSkill.Gather:
                    gatherSkill = state.Level; gatherXp = state.CurrentXp; storedGatherXp = state.StoredXp; break;
                case ProfessionSkill.Craft:
                    craftSkill = state.Level; craftXp = state.CurrentXp; storedCraftXp = state.StoredXp; break;
                case ProfessionSkill.Scan:
                    scanSkill = state.Level; scanXp = state.CurrentXp; storedScanXp = state.StoredXp; break;
                case ProfessionSkill.Navigate:
                    navSkill = state.Level; navXp = state.CurrentXp; storedNavXp = state.StoredXp; break;
                case ProfessionSkill.Logistics:
                    logisticsSkill = state.Level; logisticsXp = state.CurrentXp; storedLogisticsXp = state.StoredXp; break;
            }
        }

        /// <summary>Post-payment half of an energy-rank breakthrough: new rank, banked XP settled, stats recomputed.</summary>
        public void ApplyRankAscension(EnergyRankKind to)
        {
            EnergyRank = to;
            DumpStoredCombatXp();
            DumpStoredProfessionXp();
            EnsureProgressionDefaults();
            RefreshBaseAttributes();
        }

        public void RefreshBaseAttributes()
        {
            var attrEntity = CardDataManager.Instance?.GetBaseAttrEntitiy(Math.Max(1, Level));
            if (attrEntity == null)
            {
                var curve = CardBalanceRules.BaseAtLevel(Level);
                health = curve.Health;
                attack = curve.Attack;
                defense = curve.Defense;
                accuracy = curve.Accuracy;
                dodge = curve.Dodge;
                critical = curve.Critical;
                criticalDamage = curve.CriticalDamage;
                damageReduction = curve.DamageReduction;
                energyGenerateRate = curve.EnergyRate;
                speed = curve.Speed;
                CalculatePower();
                return;
            }

            health = attrEntity.health;
            attack = attrEntity.attack;
            defense = attrEntity.defense;
            accuracy = attrEntity.accuracy;
            dodge = attrEntity.dodge;
            critical = attrEntity.critical;
            criticalDamage = attrEntity.criticalDamage;
            damageReduction = attrEntity.damageReduction;
            energyGenerateRate = attrEntity.energyGenerateRate;
            speed = attrEntity.speed;
            CalculatePower();
        }

        /// <summary>
        /// Recomputes the score shown by collection and formation UI, then notifies listeners.
        /// Current implementation also persists the complete collection through CardListManager
        /// unless a grant batch is in progress.
        /// </summary>
        private void CalculatePower()
        {
            EquipmentV2Service.EnsureLoaded();
            var gear = EquipmentCombatRules.ForCard(
                id, ItemFactory.ToStacks(ProductionService.GetLocalItems()));
            power = CombatPowerRules.Score(
                GetPanelHealth() + gear.hp,
                GetPanelAttack() + gear.attack,
                GetPanelDefense() + gear.defense,
                GetPanelSpeed() + gear.speed,
                GetPanelAccuracy() + gear.accuracy,
                GetPanelDodge() + gear.dodge,
                GetPanelCritical() + gear.critical,
                GetPanelCritialDamage() + gear.criticalDamage,
                GetPanelDMGReduction() + gear.damageReduction,
                GetPanelEnergyRate() + gear.energyRate);
            OnDataChanged?.Invoke();
            if (persistSuppress == 0)
                DataUtil.Instance?.SaveCardData(CardListManager.Instance?.cardEntities);
        }

        public void RefreshDerivedStats()
        {
            CalculatePower();
        }

        public void UpgradeCard()
        {
            Assets.Resources.Scripts.Progression.ProgressionService.TryAscendEnergyRank(this);
        }

        // Other Setters and Getters
        public CardEntity SetCardName(string cardName)
        {
            this.cardName = cardName;
            return this;
        }

        public CardEntity SetCharacterName(CharacterName character)
        {
            characterName = character;
            return this;
        }

        public CardEntity SetArchetype(Archetype archetype)
        {
            this.archetype = archetype;
            return this;
        }

        public CardEntity SetId(string id)
        {
            this.id = id;
            return this;
        }

        public CardEntity SetLevel(int level)
        {
            this.Level = level;
            return this;
        }

        public CardEntity SetExp(float exp)
        {
            this.CurrentExp = exp;
            return this;
        }

        public CardEntity SetCharacterTier(CharacterTier characterTier)
        {
            this.characterTier = characterTier;
            return this;
        }

        public CardEntity SetHealth(float health)
        {
            this.health = health;
            return this;
        }

        public CardEntity SetAttack(float attack)
        {
            this.attack = attack;
            return this;
        }

        public CardEntity SetDefense(float defense)
        {
            this.defense = defense;
            return this;
        }

        public CardEntity SetScore(float score)
        {
            this.score = score;
            return this;
        }

        public CardEntity SetCardType(Archetype archetype)
        {
            this.archetype = archetype;
            return this;
        }

        public CardEntity SetAccuracy(float accuracy)
        {
            this.accuracy = accuracy;
            return this;
        }

        public CardEntity SetDodge(float dodge)
        {
            this.dodge = dodge;
            return this;
        }

        public CardEntity SetCritical(float critical)
        {
            this.critical = critical;
            return this;
        }

        public CardEntity SetCriticalDamage(float criticalDamage)
        {
            this.criticalDamage = criticalDamage;
            return this;
        }

        public CardEntity SetDagameReduction(float dagameReduction)
        {
            this.damageReduction = dagameReduction;
            return this;
        }

        public CardEntity SetEnergyGenerateRate(int energyGenerateRate)
        {
            this.energyGenerateRate = energyGenerateRate;
            return this;
        }

        public CardEntity SetSpeed(float speed)
        {
            this.speed = speed;
            return this;
        }

        public CardEntity SetMaxEnergy(float maxEnergy)
        {
            this.maxEnergy = maxEnergy;
            return this;
        }

        public CardEntity SetMaxAttack(float maxAttack)
        {
            this.maxAttack = maxAttack;
            return this;
        }

        public CardEntity SetLineupPosition(LineupPosition position)
        {
            this.position = position;
            return this;
        }

        public CardEntity SetLineupPosition(int position)
        {
            this.position = (LineupPosition)position;
            return this;
        }

        public LineupPosition GetLineupPosition()
        {
            return position;
        }

        public float GetPanelHealth()
        {
            var value = health * characterAttrs[Status.AttributeType.Health] * panelAttrs[Status.AttributeType.Health] * RankAttrMul;
            return OutfitService.ApplyPanelStat(value, characterName.ToString(), "hp");
        }

        public float GetPanelAttack()
        {
            var value = attack * characterAttrs[Status.AttributeType.Attack] * panelAttrs[Status.AttributeType.Attack] * RankAttrMul;
            return OutfitService.ApplyPanelStat(value, characterName.ToString(), "attack");
        }

        public float GetPanelDefense()
        {
            var value = defense * characterAttrs[Status.AttributeType.Defense] * panelAttrs[Status.AttributeType.Defense] * RankAttrMul;
            return OutfitService.ApplyPanelStat(value, characterName.ToString(), "defense");
        }

        private float RankAttrMul => ProgressionRules.RankAttrMultiplier(EnergyRank);

        public float GetPanelAccuracy()
        {
            return accuracy * characterAttrs[Status.AttributeType.Accuracy] * panelAttrs[Status.AttributeType.Accuracy];
        }

        public float GetPanelDodge()
        {
            return dodge * characterAttrs[Status.AttributeType.Dodge] * panelAttrs[Status.AttributeType.Dodge];
        }

        public float GetPanelCritical()
        {
            return critical * characterAttrs[Status.AttributeType.Critical] * panelAttrs[Status.AttributeType.Critical];
        }

        public float GetPanelCritialDamage()
        {
            return criticalDamage * characterAttrs[Status.AttributeType.CriticalDamage] * panelAttrs[Status.AttributeType.CriticalDamage];
        }

        public float GetPanelDMGReduction()
        {
            return damageReduction * characterAttrs[Status.AttributeType.DamageReduction] * panelAttrs[Status.AttributeType.DamageReduction];
        }

        public float GetPanelEnergyRate()
        {
            return energyGenerateRate * characterAttrs[Status.AttributeType.EnergyGenerateRate] * panelAttrs[Status.AttributeType.EnergyGenerateRate];
        }

        public float GetPanelSpeed()
        {
            var value = speed * characterAttrs[Status.AttributeType.Speed] * panelAttrs[Status.AttributeType.Speed];
            return OutfitService.ApplyPanelStat(value, characterName.ToString(), "speed");
        }

        public float GetBattleHealth()
        {
            return GetPanelHealth() * battleAttrs[Status.AttributeType.Health];
        }

        public float GetBattleAttack()
        {
            return GetPanelAttack() * battleAttrs[Status.AttributeType.Attack];
        }

        public float GetBattleDefense()
        {
            return GetPanelDefense() * battleAttrs[Status.AttributeType.Defense];
        }

        public float GetBattleAccuracy()
        {
            return GetPanelAccuracy() * battleAttrs[Status.AttributeType.Accuracy];
        }

        public float GetBattleDodge()
        {
            return GetPanelDodge() * battleAttrs[Status.AttributeType.Dodge];
        }

        public float GetBattleCritical()
        {
            return GetPanelCritical() * battleAttrs[Status.AttributeType.Critical];
        }

        public float GetBattleCriticalDamage()
        {
            return GetPanelCritialDamage() * battleAttrs[Status.AttributeType.CriticalDamage];
        }

        public float GetBattleDMGReduction()
        {
            return GetPanelDMGReduction() * battleAttrs[Status.AttributeType.DamageReduction];
        }

        public float GetBattleEnergyRate()
        {
            return GetPanelEnergyRate() * battleAttrs[Status.AttributeType.EnergyGenerateRate];
        }

        public float GetBattleSpeed()
        {
            return GetPanelSpeed() * battleAttrs[Status.AttributeType.Speed];
        }
    }

    public enum LineupPosition
    {
        ZERO,
        ONE,
        Two,
        Three,
        Four,
        None
    }
}
