using System.Collections.Generic;
using System.Linq;
using System;
using UnityEngine;
using System.Collections;
using Assets.Resources.Scripts.Cards;
using Assets.Resources.Scripts.Entity;
using Assets.Resources.Scripts.Props;
using Assets.Resources.Scripts.CharacterPanel;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.Utils.Save;
using Assets.Resources.Scripts.Main;
using Assets.Resources.Scripts.UI.Nexus;
using Assets.Resources.Scripts.Battle.Domain;
using Assets.Resources.Scripts.Deck;
using Assets.Resources.Scripts.Deck.Domain;
using Assets.Resources.Scripts.World;
using Assets.Resources.Scripts.ChapterQuest;
using Assets.Resources.Scripts.Progression;
using Assets.Resources.Scripts.Progression.Domain;
using Assets.Resources.Scripts.Quest;
using Assets.Resources.Scripts.Economy;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.World.Domain;
using Assets.Resources.Scripts.Scene;
using TMPro;
using UnityEngine.UI;

namespace Assets.Resources.Scripts.Battle
{
    /// <summary>
    /// Orchestrates battle initialization, initiative order, attacks, victory checks, and reporting.
    /// Player formation entities are deep-copied before combat so transient health and modifiers do
    /// not mutate the persistent collection owned by CardListManager.
    /// </summary>
    /// <remarks>
    /// Character implementations perform individual attacks; this controller owns round ordering
    /// and selects whether a normal or energy-gated special attack runs.
    /// </remarks>
    public class BattleController : MonoBehaviour
    {
        #region Variables
        private const int MaxRound = 15;

        /// <summary>Seconds the settlement report stays up before the next idle-spectate fight auto-starts.</summary>
        private const float SpectateReportSeconds = 3f;

        private int currentRound = 0;
        private Coroutine spectateLoopRoutine;
        private bool continuingSpectate;

        /// <summary>Current auto-battle round; exposed for BattleChrome HUD (Option A).</summary>
        public int CurrentRound => currentRound;
        /// <summary>
        /// Singleton instance.
        /// </summary>
        public static BattleController Instance { get; private set; }
        [SerializeField] private List<Card> playerCards;
        [SerializeField] private List<Card> enemyCards;
        private List<CardEntity> inlineEntities = new();
        [SerializeField] private BattleController enemyController;

        public GameObject reportPanel;
        [SerializeField] private Button confirmButton;
        [SerializeField] private TextMeshProUGUI reportTitle;

        /// <summary>Outcome of the last finished battle; set before the report opens.</summary>
        public BattleOutcome LastOutcome { get; private set; } = BattleOutcome.None;
        private RewardService.GrantResult lastGrant;

        /// <summary>Seed used for this battle's hit/crit rolls.</summary>
        public long BattleSeed { get; private set; }

        /// <summary>Field-ration sortie prep ATK bonus for this fight (fraction, e.g. 0.12).</summary>
        public float SortiePrepAtkBonus { get; private set; }

        /// <summary>Optional seed set before loading BattleScene (e.g. Explore / AFK).</summary>
        public static long? PendingBattleSeed { get; set; }

        /// <summary>
        /// Combat party captured before BattleScene load so the fight does not depend on
        /// CardListManager surviving the scene change.
        /// </summary>
        public static List<CardEntity> PendingPlayerParty { get; set; }

        /// <summary>Optional combat target id (region) for MainCombat occupation / progress.</summary>
        public static string PendingBattleTargetId { get; set; }

        /// <summary>Encounter id for enemy party load (P2.3).</summary>
        public static string PendingEncounterId { get; set; }

        /// <summary>
        /// When true, victory still notifies encounter/quest progress and combat wear,
        /// but skips region-clear registration, region quest notifies, and region rewards (R7).
        /// </summary>
        public static bool PendingSuppressRegionProgression { get; set; }

        /// <summary>Optional quest id for quest-launched mid-encounters (logging).</summary>
        public static string PendingQuestId { get; set; }

        /// <summary>Shared battle entry used by Explore and debug tools.</summary>
        public static void LaunchEncounter(string regionId, string encounterId, bool suppressRegionProgression = false)
        {
            PendingBattleTargetId = regionId;
            PendingEncounterId = encounterId;
            PendingSuppressRegionProgression = suppressRegionProgression;
            PendingSpectateAutoCombat = false;
            PendingResumeLiveSession = false;
            PendingBattleSeed =
                unchecked((regionId ?? "").GetHashCode() * 1_000_003L ^ DateTime.UtcNow.Ticks);
            // A leftover live session would restore the previous party and ignore the saved deck.
            LiveBattleSession.Clear();
            var deck = DeckService.GetActiveCombatDeck();
            Debug.Log(
                $"[BATTLE] Launch deck={deck?.deckId ?? ""} " +
                $"slots=[{string.Join(",", DeckRules.BattleStations(deck))}]" +
                $" suppressRegion={suppressRegionProgression}");
            LoadingOverlay.LoadScene(nameof(SceneLoader.SceneName.BattleScene));
        }

        /// <summary>Chapter 1 prologue battle — skips world region registration.</summary>
        public static bool PendingIsChapterPrologue { get; set; }

        /// <summary>
        /// Watch a live farm fight without starting MainCombat or stopping AutoCombat.
        /// </summary>
        public static bool PendingSpectateAutoCombat { get; set; }

        /// <summary>Resume an in-progress <see cref="LiveBattleSession"/> instead of starting Round 1.</summary>
        public static bool PendingResumeLiveSession { get; set; }

        /// <summary>Screen to open when leaving BattleScene (defaults to Explore).</summary>
        public static AppScreen? PendingReturnScreen { get; set; }

        [Tooltip("Non-zero overrides PendingBattleSeed / auto seed (Editor testing).")]
        [SerializeField] private long battleSeedOverride;

        private BattleRng battleRng;
        private bool reportConfirmWired;
        private bool progressApplied;
        private CombatStrategyId activeStrategy = CombatStrategyId.Balanced;
        #endregion

        private void Awake()
        {
            if (Instance == null) Instance = this;
            CardListManager.Instance?.HideCollectionUi();
        }
        private void Start()
        {
            CardListManager.Instance?.HideCollectionUi();
            if (GameStatusManager.Instance != null)
                GameStatusManager.Instance.IsBattle = false;

            // Prologue must start a fresh fight. A leftover AutoCombat session would skip
            // Round 1 and dump the player onto the settlement report.
            bool prologue = PendingIsChapterPrologue;
            if (prologue)
            {
                LiveBattleSession.Clear();
                PendingSpectateAutoCombat = false;
                PendingIsChapterPrologue = true;
            }

            bool resume = !prologue && LiveBattleSession.CanResume;
            PendingResumeLiveSession = false;

            BackgroundBattleHost.Ensure().AttachPresentation();

            Init(resume);
            WireReportConfirm();
            if (resume)
            {
                Debug.Log($"[BATTLE] Resuming live session at round {LiveBattleSession.CurrentRound}");
                StartBattleResumed();
            }
            else
            {
                StartBattle();
            }
        }

        private void OnEnable()
        {
            if (GameStatusManager.Instance != null)
                GameStatusManager.Instance.CurrentScene = CurrentScene.BATTLE_SCENE;
            if (reportPanel != null)
                reportPanel.SetActive(false);
        }

        #region Initialization 🚀 
        private void Init(bool resume = false)
        {
            // Prefer the cross-scene collection, but support direct BattleScene entry from a save.
            CharacterSkillController.InitSkillSet();
            var cardListMgr = CardListManager.Instance;
            Debug.Log("inLine counts cardListMgr " + (cardListMgr != null));
            if (resume && LiveBattleSession.CanResume)
            {
                RestoreFromLiveSession();
                return;
            }

            IList<CardEntity> ownedCards = null;
            if (cardListMgr != null)
            {
                if (DataUtil.Instance != null && !DeckService.IsLoaded)
                    DeckService.EnsureLoaded(DataUtil.Instance, cardListMgr.cardEntities);
                ownedCards = cardListMgr.cardEntities;
            }
            else if (DataUtil.Instance != null)
            {
                ownedCards = DataUtil.Instance.LoadCardData();
                DeckService.EnsureLoaded(DataUtil.Instance, ownedCards);
            }

            HideCards(playerCards);
            HideCards(enemyCards);
            PlacePlayerParty(ownedCards);

            if (PendingIsChapterPrologue && !HasPlacedPlayerCards())
            {
                Debug.LogWarning("[BATTLE] Prologue party empty — rebuilding starter fleet.");
                ChapterQuestService.PrepareStarterFleet();
                ownedCards = CardListManager.Instance != null
                    ? CardListManager.Instance.cardEntities
                    : DataUtil.Instance?.LoadCardData();
                if (DataUtil.Instance != null && ownedCards != null)
                    DeckService.EnsureLoaded(DataUtil.Instance, ownedCards);
                PlacePlayerParty(ownedCards);
            }

            if (DeckService.IsLoaded)
            {
                var deck = DeckService.GetActiveCombatDeck();
                activeStrategy = CombatStrategyRules.Parse(deck?.combatStrategyId);
            }

            var encounter = EncounterCatalog.Get(PendingEncounterId);
            if (encounter == null && !string.IsNullOrEmpty(PendingBattleTargetId))
            {
                var region = RegionCatalog.Get(PendingBattleTargetId);
                if (region != null)
                    encounter = EncounterCatalog.Get(region.mainEncounterId);
            }

            if (encounter != null)
            {
                var party = EncounterPartyBuilder.Build(encounter);
                for (var i = 0; i < party.Count && i < enemyCards.Count; i++)
                    SetCard(enemyCards, i, party[i], false);
                Debug.Log($"[BATTLE] Loaded encounter {encounter.encounterId} enemies={party.Count}");
            }
            else if (DevData.IsActive)
            {
                var enemies = DevData.Current.CreateSampleEnemyParty(Mathf.Min(enemyCards.Count, 5));
                for (var i = 0; i < enemies.Count && i < enemyCards.Count; i++)
                    SetCard(enemyCards, i, enemies[i], false);
            }
            else
            {
                DevData.LogSkipped(nameof(BattleController) + ".CreateSampleEnemyParty");
                Debug.LogWarning("[BATTLE] No encounter configured and Dev Data off — enemy slots empty.");
            }

        }

        /// <summary>
        /// Places the saved main-combat deck onto the board. Station i is deck slot i;
        /// an empty slot stays hidden instead of pulling the next card forward.
        /// </summary>
        private void PlacePlayerParty(IList<CardEntity> ownedCards)
        {
            if (DataUtil.Instance != null)
                DeckService.EnsureLoaded(DataUtil.Instance, ownedCards);

            inlineEntities = new List<CardEntity>();
            var deck = DeckService.IsLoaded ? DeckService.GetActiveCombatDeck() : null;
            var stations = deck != null
                ? DeckService.GetStations(deck.deckId, ownedCards)
                : new List<DeckService.DeckStation>();

            foreach (var station in stations)
            {
                var copy = CopyCard(station.Card);
                if (copy == null) continue;
                SetCard(playerCards, station.SlotIndex, copy, true);
                inlineEntities.Add(copy);
            }

            if (inlineEntities.Count == 0 && PendingPlayerParty != null && PendingPlayerParty.Count > 0)
            {
                for (int i = 0; i < PendingPlayerParty.Count; i++)
                {
                    var copy = CopyCard(PendingPlayerParty[i]);
                    if (copy == null) continue;
                    int slot = (int)copy.GetLineupPosition();
                    if (copy.GetLineupPosition() == LineupPosition.None
                        || playerCards == null
                        || slot < 0
                        || slot >= playerCards.Count)
                        slot = i;
                    SetCard(playerCards, slot, copy, true);
                    inlineEntities.Add(copy);
                }
            }

            if (inlineEntities.Count > 0)
                PendingPlayerParty = null;

            Debug.Log(FormatPartyLog(deck, stations));
        }

        private static CardEntity CopyCard(CardEntity source)
        {
            if (source == null) return null;
            var copies = ListDeepCopyUtil.DeepCopyViaJson(new List<CardEntity> { source });
            return copies != null && copies.Count > 0 ? copies[0] : source;
        }

        private string FormatPartyLog(DeckEntity deck, List<DeckService.DeckStation> stations)
        {
            var saved = deck == null
                ? ""
                : string.Join(",", DeckRules.BattleStations(deck));
            var placed = new List<string>();
            if (playerCards != null)
            {
                for (int i = 0; i < playerCards.Count; i++)
                {
                    var card = playerCards[i];
                    if (card == null || card.cardEntity == null || !card.gameObject.activeSelf)
                        continue;
                    placed.Add($"{i}:{card.cardEntity.id}:{card.cardEntity.characterName}");
                }
            }

            return $"[BATTLE] Party deck={deck?.deckId ?? ""} saved=[{saved}] " +
                   $"resolved={stations?.Count ?? 0} placed=[{string.Join(",", placed)}]";
        }

        private bool HasPlacedPlayerCards()
        {
            return HasAliveCards(playerCards);
        }

        private void RestoreFromLiveSession()
        {
            HideCards(playerCards);
            HideCards(enemyCards);
            PendingBattleTargetId = LiveBattleSession.RegionId;
            PendingEncounterId = LiveBattleSession.EncounterId;
            PendingSpectateAutoCombat = LiveBattleSession.IsSpectateAuto;
            PendingIsChapterPrologue = LiveBattleSession.IsPrologue;
            activeStrategy = LiveBattleSession.Strategy;
            BattleSeed = LiveBattleSession.Seed;
            battleRng = LiveBattleSession.CreateRngAtCursor();
            currentRound = LiveBattleSession.CurrentRound;

            foreach (var state in LiveBattleSession.Players)
            {
                if (state?.entity == null) continue;
                var copies = ListDeepCopyUtil.DeepCopyViaJson(new List<CardEntity> { state.entity });
                var entity = copies != null && copies.Count > 0 ? copies[0] : state.entity;
                SetCard(playerCards, state.slotIndex, entity, true);
                if (state.slotIndex >= 0 && state.slotIndex < playerCards.Count && playerCards[state.slotIndex] != null)
                    playerCards[state.slotIndex].ApplyBattleRuntime(state.currentHp, state.currentEnergy);
            }

            foreach (var state in LiveBattleSession.Enemies)
            {
                if (state?.entity == null) continue;
                var copies = ListDeepCopyUtil.DeepCopyViaJson(new List<CardEntity> { state.entity });
                var entity = copies != null && copies.Count > 0 ? copies[0] : state.entity;
                SetCard(enemyCards, state.slotIndex, entity, false);
                if (state.slotIndex >= 0 && state.slotIndex < enemyCards.Count && enemyCards[state.slotIndex] != null)
                    enemyCards[state.slotIndex].ApplyBattleRuntime(state.currentHp, state.currentEnergy);
            }

            Debug.Log($"[BATTLE] Resumed live session at round {currentRound}");
        }
        #endregion

        /// <summary>
        /// Calculates damage entity between attacker and defender using the battle seed RNG.
        /// </summary>
        public DamageEntity CalculateDamage(Card playerCard, Card enemyCard, float attackMultiplier = 1)
        {
            if (playerCard?.cardEntity == null || enemyCard?.cardEntity == null)
                return new DamageEntity(0, DamageType.DAMAGE, 1);

            EnsureBattleRng();
            var pEntity = playerCard.cardEntity;
            var eEntity = enemyCard.cardEntity;
            var items = ItemFactory.ToStacks(ProductionService.GetLocalItems());
            var atkGear = EquipmentCombatRules.ForCard(pEntity.id, items);
            var defGear = EquipmentCombatRules.ForCard(eEntity.id, items);
            var mult = attackMultiplier;
            if (SortiePrepAtkBonus > 0f && playerCards != null && playerCards.Contains(playerCard))
                mult *= 1f + SortiePrepAtkBonus;
            var roll = CombatMath.ResolveAttack(
                attackerAccuracy: pEntity.Accuracy + atkGear.accuracy,
                defenderDodge: eEntity.Dodge + defGear.dodge,
                criticalChance: pEntity.Critical + atkGear.critical,
                criticalDamageMultiplier: pEntity.CriticalDamage + atkGear.criticalDamage,
                battleAttack: pEntity.GetBattleAttack() + atkGear.attack,
                battleDefense: eEntity.GetBattleDefense() + defGear.defense,
                fixedDamageReduction: eEntity.DamageReduction + defGear.damageReduction,
                attackMultiplier: mult,
                rng: battleRng);

            return new DamageEntity(roll.Damage, DamageType.DAMAGE, roll.CriticalMultiplier)
            {
                missed = !roll.Hit,
                blocked = roll.Hit && roll.Damage <= 0f
            };
        }

        /// <summary>
        /// Calculates defender's damage reduction rate.
        /// </summary>
        public float CalculateDmgReductionRate(CardEntity eEntity)
        {
            if (eEntity == null) return 0;
            return CombatMath.DamageReductionRate(eEntity.GetBattleDefense(), eEntity.DamageReduction);
        }

        /// <summary>
        /// Initializes a card in the specified list at the given index.
        /// </summary>
        public void SetCard(List<Card> target, int index, CardEntity cardEntity, bool isPlayer)
        {
            Debug.Log("Setting Card: " + index + ", CardEntity: " + cardEntity?.cardName + " isPlayer: " + isPlayer);

            if (target == null || index < 0 || index >= target.Count || target[index] == null || cardEntity == null) return;
            var card = target[index];
            card.gameObject.SetActive(true);
            card.InBattleRoster = true;
            card.isPlayerCard = isPlayer;
            card.position = index + 1;
            card.InitCard(cardEntity);
        }

        private void HideCards(List<Card> cards)
        {
            if (cards == null) return;
            foreach (var card in cards)
            {
                if (card != null && card.gameObject != null)
                {
                    card.InBattleRoster = false;
                    card.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>
        /// Deactivates and removes a card from a target list.
        /// </summary>
        /// <param name="target">List the card belongs to.</param>
        /// <param name="card">The card to remove.</param>
        public void RemoveCard(List<Card> target, Card card)
        {
            if (target == null || card == null) return;
            if (target.Remove(card))
                card.gameObject?.SetActive(false);
        }

        /// <summary>
        /// Starts the battle if not already active.
        /// </summary>
        public void StartBattle()
        {
            if (GameStatusManager.Instance.IsBattle) return;
#if UNITY_EDITOR
            LogBossEntry();
#endif
            GameStatusManager.Instance.IsBattle = true;
            currentRound = 0;
            LastOutcome = BattleOutcome.None;
            progressApplied = false;
            SortiePrepAtkBonus = ConsumableService.BeginBattleSortiePrep();
            // Idle-spectate loops keep the previous fight's lines (and result) above the new one.
            if (!continuingSpectate)
                BattleLog.Clear();
            continuingSpectate = false;
            if (SortiePrepAtkBonus > 0f)
                BattleLog.Add("Sortie prep active (+" + (int)(SortiePrepAtkBonus * 100f) + "% ATK).");
            BattleLog.BattleStarted(EncounterDisplayName(), CountAlive(playerCards), CountAlive(enemyCards));
            BeginSeededBattle();
            EnsureMainCombatOccupation();
            CaptureLiveSession(starting: true);
            BattleWinRateTracker.Ensure(gameObject).NotifyBattleStarted(WinRateSide(playerCards), WinRateSide(enemyCards), BattleSeed, 0);
            BackgroundBattleHost.Ensure().AttachPresentation();
            StartCoroutine(BattleRoutine());
        }

#if UNITY_EDITOR
        private void LogBossEntry()
        {
            var encounter = EncounterCatalog.Get(PendingEncounterId);
            if (encounter == null || !encounter.isBoss) return;
            Debug.Log($"[GF-EVENT] enter_boss encounter={encounter.encounterId} region={PendingBattleTargetId}");
        }
#endif

        /// <summary>Feel-pass boss entrance warning on enemy cards (presentation only).</summary>
        void PlayBossWarningFeedback()
        {
            if (enemyCards == null) return;
            for (int i = 0; i < enemyCards.Count; i++)
            {
                var card = enemyCards[i];
                if (card == null || !card.gameObject.activeInHierarchy) continue;
                // Shake around the card's post-layout rest pose (slot centre), never a pre-layout snapshot.
                card.PlayBossWarning();
            }
            if (enemyCards.Count > 0 && enemyCards[0] != null)
            {
                GfUiVfx.PlayFeedbackBurst(enemyCards[0].transform.parent,
                    enemyCards[0].RestLocalPosition, UiFeedbackRules.Kind.BossWarning);
            }
        }

        private void StartBattleResumed()
        {
            if (GameStatusManager.Instance.IsBattle) return;
            GameStatusManager.Instance.IsBattle = true;
            LastOutcome = BattleOutcome.None;
            progressApplied = false;
            BattleLog.Clear();
            BattleLog.BattleResumed(currentRound);
            BackgroundBattleHost.Ensure().AttachPresentation();
            StartCoroutine(BattleRoutine(resume: true));
        }

        private static string EncounterDisplayName()
        {
            var encounter = EncounterCatalog.Get(PendingEncounterId);
            if (encounter == null)
                return UiText.T("Unknown encounter", "未知遭遇");
            string en = string.IsNullOrEmpty(encounter.displayName) ? encounter.encounterId : encounter.displayName;
            return UiText.T(en, string.IsNullOrEmpty(encounter.displayNameZh) ? en : encounter.displayNameZh);
        }

        private static int CountAlive(List<Card> cards)
        {
            return cards == null ? 0 : cards.Count(card => card != null && card.IsAlive());
        }

        /// <summary>Snapshots the fight so Bridge can keep simulating after leaving BattleScene.</summary>
        public void CaptureLiveSession(bool starting = false)
        {
            var deck = DeckService.GetActiveCombatDeck();
            var players = CaptureSide(playerCards, true);
            var enemies = CaptureSide(enemyCards, false);
            // `starting: true` forces a new session (fresh fight). Leave/mid-fight use UpdateRuntime
            // so accrued XP and round are preserved.
            if (starting || !LiveBattleSession.Active)
            {
                LiveBattleSession.Begin(
                    BattleSeed,
                    battleRng?.CallCount ?? 0,
                    currentRound,
                    activeStrategy,
                    PendingBattleTargetId ?? "",
                    PendingEncounterId ?? "",
                    deck?.deckId ?? "",
                    PendingSpectateAutoCombat,
                    PendingIsChapterPrologue,
                    players,
                    enemies);
            }
            else
            {
                LiveBattleSession.UpdateRuntime(currentRound, battleRng?.CallCount ?? 0, players, enemies);
            }

            Debug.Log(
                $"[BATTLE] CaptureLiveSession starting={starting} round={LiveBattleSession.CurrentRound} " +
                $"players={players.Count} enemies={enemies.Count} rng={LiveBattleSession.RngCalls}");
        }

        private static List<LiveCombatantState> CaptureSide(List<Card> cards, bool isPlayer)
        {
            var list = new List<LiveCombatantState>();
            if (cards == null) return list;
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                if (card == null || card.cardEntity == null || !card.gameObject.activeSelf)
                    continue;
                var copies = ListDeepCopyUtil.DeepCopyViaJson(new List<CardEntity> { card.cardEntity });
                var entity = copies != null && copies.Count > 0 ? copies[0] : card.cardEntity;
                list.Add(new LiveCombatantState
                {
                    cardId = card.cardEntity.id ?? "",
                    slotIndex = i,
                    isPlayer = isPlayer,
                    currentHp = card.currentHealth,
                    maxHp = card.cardEntity.Health,
                    currentEnergy = card.currentEnergy,
                    maxEnergy = card.cardEntity.maxEnergy,
                    entity = entity
                });
            }

            return list;
        }

        private void EnsureMainCombatOccupation()
        {
            if (PendingSpectateAutoCombat)
                return;

            if (!DeckService.IsLoaded)
                return;

            var deck = DeckService.GetActiveCombatDeck();
            if (deck == null)
                return;

            if (deck.IsActionBusy && deck.action.actionType == DeckActionType.MainCombat)
                return;

            // BattleScene has no CardListManager; an empty owned set would reject every deck card.
            var cards = CardListManager.Instance != null
                ? CardListManager.Instance.cardEntities
                : DataUtil.Instance?.LoadCardData();
            var result = DeckService.TryStart(
                deck.deckId,
                DeckActionType.MainCombat,
                PendingBattleTargetId ?? "",
                cards);
            if (!result.Success)
                Debug.LogWarning("[DECK] MainCombat start: " + result.Message + " (" + result.Error + ")");
        }

        private void BeginSeededBattle()
        {
            if (battleSeedOverride != 0)
                BattleSeed = battleSeedOverride;
            else if (PendingBattleSeed.HasValue)
            {
                BattleSeed = PendingBattleSeed.Value;
                PendingBattleSeed = null;
            }
            else
                BattleSeed = DateTime.UtcNow.Ticks;
            // Screenshot/verify mode only: per-encounter constant seed (normal play keeps the seed above).
            if (battleSeedOverride == 0)
                BattleSeed = CaptureDeterminismRules.ResolveBattleSeed(
                    CaptureDeterminism.Active, PendingEncounterId, BattleSeed);

            battleRng = new BattleRng(BattleSeed);
            Debug.Log($"[BATTLE] Seed={BattleSeed}");
        }

        private void EnsureBattleRng()
        {
            if (battleRng != null)
                return;
            BeginSeededBattle();
        }

        /// <summary>
        /// Runs the battle state machine until one side is defeated or MaxRound is reached.
        /// Initiative is rebuilt every round from living cards and ordered by speed.
        /// </summary>
        private IEnumerator BattleRoutine(bool resume = false)
        {
            bool fromResume = resume;

            // No opposing party (e.g. encounter table not ready): resolve immediately so the report/return path works.
            if (!HasAliveCards(enemyCards) || !HasAliveCards(playerCards))
            {
                LastOutcome = BattleOutcomeRules.Resolve(
                    HasAliveCards(playerCards),
                    HasAliveCards(enemyCards),
                    reachedRoundCap: false);
                BattleInfo.Instance?.PlayBattleInfoAnimation(
                    LastOutcome == BattleOutcome.Victory ? "Victory" : "Defeated");
                GameStatusManager.Instance.IsBattle = false;
                if (BattleInfo.Instance != null)
                {
                    BattleInfo.Instance.PlayBattleInfoAnimation("Battle End");
                    yield return new WaitUntil(() => !BattleInfo.Instance.isBattleInfoActive);
                }
                yield return new WaitForSeconds(0.5f);
                LiveBattleSession.MarkFinished(LastOutcome);
                BattleWinRateTracker.Ensure(gameObject).NotifyBattleEnded(LastOutcome, currentRound);
                ShowBattleReport();
                yield break;
            }

            while (currentRound < MaxRound && GameStatusManager.Instance.IsBattle)
            {
                bool startedNewRound = !resume;
                if (!resume)
                    currentRound++;
                else
                {
                    resume = false;
                    if (currentRound < 1)
                        currentRound = 1;
                }

                CaptureLiveSession();

                if (currentRound == 1 && !fromResume && BattleInfo.Instance != null)
                {
                    var enc = EncounterCatalog.Get(PendingEncounterId);
                    if (enc != null && enc.isBoss)
                    {
                        BattleInfo.Instance.PlayBattleInfoAnimation("BOSS");
                        PlayBossWarningFeedback();
                        yield return new WaitUntil(() => !BattleInfo.Instance.isBattleInfoActive);
                    }
                    BattleInfo.Instance.PlayBattleInfoAnimation("Battle Start");
                    yield return new WaitUntil(() => !BattleInfo.Instance.isBattleInfoActive);
                }

                Debug.Log($"[BATTLE] Round {currentRound} encounter={PendingEncounterId}");
                BattleLog.Round(currentRound);
                if (BattleInfo.Instance != null)
                {
                    BattleInfo.Instance.PlayBattleInfoAnimation($"Round {currentRound}");
                    yield return new WaitUntil(() => !BattleInfo.Instance.isBattleInfoActive);
                }
                // Screenshot/verify mode only: hold before the first action so every capture shows the same frame.
                if (CaptureDeterminismRules.HoldBeforeFirstAction(CaptureDeterminism.Active, currentRound))
                    yield return new WaitWhile(() => CaptureDeterminism.Active);

                // Tick statuses once per newly begun round so burn/stun expire naturally.
                // UpdateDebuffs already SyncStatusVfx (1cff50e); skip the in-progress resumed round.
                if (startedNewRound)
                {
                    TickRoundDebuffs(playerCards);
                    TickRoundDebuffs(enemyCards);
                }

                var allCards = playerCards.Concat(enemyCards)
                    .Where(card => card != null && card.IsAlive())
                    .OrderByDescending(card => card.cardEntity.Speed)
                    .ToList();

                foreach (var card in allCards)
                {
                    Debug.Log($"Card: {card.name} isAlive: {card.IsAlive()}");
                    if (!card.IsAlive()) continue;

                    var targets = GetAliveTargets(card);
                    Debug.Log("target count: " + targets.Count);
                    if (targets.Count == 0)
                    {
                        LastOutcome = BattleOutcomeRules.Resolve(
                            HasAliveCards(playerCards),
                            HasAliveCards(enemyCards),
                            reachedRoundCap: false);
                        GameStatusManager.Instance.IsBattle = false;
                        break;
                    }

                    var character = CharacterSkillController.GetCharacter(card.cardEntity.characterName);
                    if (character == null)
                    {
                        Debug.LogError($"character not found for character: {card.cardEntity.characterName}");
                        continue;
                    }

                    card.Highlight(BattleLayoutRules.ActiveCardScale);

                    if (card.IsMaxEnergy())
                    {
                        Debug.Log("Max energy, using special attack.");
                        card.ResetEnergyBar();
                        BattleLog.BeginAction(card, special: true);
                        yield return character.SpecialAttack(card, targets);
                    }
                    else
                    {
                        Debug.Log("Using normal attack.");
                        card.UpdateEnergyBar(30f);
                        BattleLog.BeginAction(card, special: false);
                        yield return character.NormalAttack(card, targets);
                    }

                    BattleLog.EndAction();
                    card.Unhighlight(BattleLayoutRules.RestCardScale);
                    CaptureLiveSession();
                    BattleWinRateTracker.Ensure(gameObject).NotifyActionSettled(WinRateSide(playerCards), WinRateSide(enemyCards), BattleSeed, currentRound);

                    if (!HasAliveCards(playerCards) || !HasAliveCards(enemyCards))
                    {
                        LastOutcome = BattleOutcomeRules.Resolve(
                            HasAliveCards(playerCards),
                            HasAliveCards(enemyCards),
                            reachedRoundCap: false);
                        BattleInfo.Instance?.PlayBattleInfoAnimation(
                            LastOutcome == BattleOutcome.Victory ? "Victory" : "Defeated");
                        GameStatusManager.Instance.IsBattle = false;
                        break;
                    }
                }

                yield return new WaitForSeconds(0.5f);

                if (!GameStatusManager.Instance.IsBattle) break;
            }

            if (GameStatusManager.Instance.IsBattle)
            {
                LastOutcome = BattleOutcomeRules.Resolve(
                    HasAliveCards(playerCards),
                    HasAliveCards(enemyCards),
                    reachedRoundCap: true);
                BattleLog.RoundCapReached(MaxRound);
                BattleInfo.Instance?.PlayBattleInfoAnimation("Max Rounds Reached");
            }

            if (BattleInfo.Instance != null)
            {
                BattleInfo.Instance.PlayBattleInfoAnimation("Battle End");
                yield return new WaitUntil(() => !BattleInfo.Instance.isBattleInfoActive);
            }
            GameStatusManager.Instance.IsBattle = false;
            yield return new WaitForSeconds(0.5f);

            // Keep accrued XP on the session until settlement tops up / clears.
            LiveBattleSession.MarkFinished(LastOutcome);
            BattleWinRateTracker.Ensure(gameObject).NotifyBattleEnded(LastOutcome, currentRound);
            ShowBattleReport();
        }

        private static List<BattleSimulator.Fighter> WinRateSide(List<Card> cards)
        {
            var result = new List<BattleSimulator.Fighter>();
            if (cards == null) return result;
            for (var i = 0; i < cards.Count; i++) { var f = BattleWinRateTracker.Snapshot(cards[i], i); if (f != null) result.Add(f); }
            return result;
        }

        /// <summary>Advance each card's DebuffManager by one round (expiry + CardStatusVfx sync).</summary>
        private static void TickRoundDebuffs(List<Card> cards)
        {
            if (cards == null) return;
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                if (card == null || card.debuffManager == null) continue;
                card.debuffManager.UpdateDebuffs();
            }
        }

        /// <summary>
        /// Checks if any card in list is alive.
        /// </summary>
        private bool HasAliveCards(List<Card> cards)
        {
            return cards != null && cards.Any(card => card != null && card.IsAlive());
        }

        /// <summary>
        /// Gets all alive enemy targets for a given card.
        /// </summary>
        public List<Card> GetAliveTargets(Card card)
        {
            if (card == null || !card.IsAlive())
                return new List<Card>();

            var targets = card.isPlayerCard ? enemyCards : playerCards;
            if (targets == null)
                return new List<Card>();

            var alive = targets.Where(t => t != null && t.IsAlive()).ToList();
            if (!card.isPlayerCard || alive.Count <= 1)
                return alive;

            // P2.5: reorder so preferred target is first (attackers typically hit targets[0]).
            var snaps = new List<CombatantSnapshot>();
            foreach (var t in alive)
            {
                snaps.Add(new CombatantSnapshot
                {
                    Id = t.cardEntity?.id,
                    CurrentHp = t.cardEntity?.Health ?? 0f,
                    MaxHp = t.cardEntity?.Health ?? 1f,
                    Power = t.cardEntity?.power ?? 0f,
                    IsPlayer = false
                });
            }

            var pick = CombatStrategyRules.PickEnemyTargetIndex(activeStrategy, snaps);
            if (pick > 0 && pick < alive.Count)
            {
                var preferred = alive[pick];
                alive.RemoveAt(pick);
                alive.Insert(0, preferred);
            }

            return alive;
        }

        /// <summary>
        /// Shows the battle report. Confirm button returns to MainScene Explore.
        /// </summary>
        private void ShowBattleReport()
        {
            Debug.Log($"{GetType().Name} ShowBattleReport outcome={LastOutcome} rounds={currentRound}");
            BattleLog.Outcome(LastOutcome, currentRound, CountAlive(playerCards), CountAlive(enemyCards));
            ApplyWorldProgressOnVictory();
            WireReportConfirm();

            if (reportPanel != null)
                reportPanel.SetActive(true);

            ApplyReportTitle();

            if (BattleReportManager.Instance != null)
            {
                BattleReportManager.Instance.RefreshChart(ChartType.pDamageChart, playerCards);
                BattleReportManager.Instance.RefreshChart(ChartType.pInjuryChart, playerCards);
                BattleReportManager.Instance.RefreshChart(ChartType.pHealChart, playerCards);
                BattleReportManager.Instance.ShowSummary(BuildReportSummary());
                BattleReportManager.Instance.ShowBreakdown(playerCards);
            }

            BattleReportSkin.Apply(reportPanel, LastOutcome);

            // Idle spectate: keep looping farm fights. Show the report briefly, then auto-start the
            // next battle in-scene. The loop ends only when the player flees or stops the AutoCombat
            // deck (both clear PendingSpectateAutoCombat / the running deck).
            if (ShouldContinueSpectate())
            {
                if (reportTitle != null)
                    reportTitle.text = $"{reportTitle.text}  ·  {UiText.BattleSpectateNext}";
                if (spectateLoopRoutine != null)
                    StopCoroutine(spectateLoopRoutine);
                spectateLoopRoutine = StartCoroutine(SpectateAutoLoop());
            }
        }

        /// <summary>
        /// Idle-spectate auto-advance: after a short report delay, resets the arena and starts a fresh
        /// farm fight. Repeats every fight until the player flees or stops the AutoCombat deck.
        /// </summary>
        private IEnumerator SpectateAutoLoop()
        {
            yield return new WaitForSecondsRealtime(SpectateReportSeconds);
            spectateLoopRoutine = null;

            // Re-check: the player may have fled, returned, or stopped the deck during the delay.
            if (!ShouldContinueSpectate())
                yield break;

            if (reportPanel != null)
                reportPanel.SetActive(false);

            // Fresh arena: rebuild both parties (full HP, new enemy roll) and start a new seeded fight.
            Init(false);
            continuingSpectate = true;
            StartBattle();
        }

        /// <summary>
        /// True while an idle-spectate battle should keep looping — i.e. we are still spectating in
        /// BattleScene and the active combat deck is still running AutoCombat.
        /// </summary>
        private bool ShouldContinueSpectate()
        {
            if (!PendingSpectateAutoCombat)
                return false;
            if (GameStatusManager.Instance != null
                && GameStatusManager.Instance.CurrentScene != CurrentScene.BATTLE_SCENE)
                return false;
            if (!DeckService.IsLoaded)
                return false;
            var deck = DeckService.GetActiveCombatDeck();
            return deck != null
                && deck.action != null
                && deck.action.status == DeckActionStatus.Running
                && deck.action.actionType == DeckActionType.AutoCombat;
        }

        private void ApplyWorldProgressOnVictory()
        {
            if (progressApplied)
                return;
            lastGrant = null;
            bool suppressRegion = PendingSuppressRegionProgression;

            if (PendingSpectateAutoCombat)
            {
                progressApplied = true;
                ApplyAutoCombatSpectateSettlement(LastOutcome == BattleOutcome.Victory);
                ClearPendingSuppressFlags();
                LiveBattleSession.Clear();
                return;
            }

            if (LastOutcome != BattleOutcome.Victory)
            {
                ClearPendingSuppressFlags();
                LiveBattleSession.Clear();
                return;
            }
            progressApplied = true;
            GrantCombatProgression();

            if (PendingIsChapterPrologue)
            {
                ChapterQuestService.NotifyPrologueWon();
                PendingIsChapterPrologue = false;
                PendingBattleTargetId = null;
                PendingEncounterId = null;
                ClearPendingSuppressFlags();
                LiveBattleSession.Clear();
                return;
            }

            var regionId = PendingBattleTargetId;
            var encounterId = PendingEncounterId;
            if (string.IsNullOrEmpty(regionId))
            {
                ClearPendingSuppressFlags();
                LiveBattleSession.Clear();
                return;
            }

            if (DataUtil.Instance != null)
            {
                WorldService.EnsureLoaded(DataUtil.Instance);
                ShipService.EnsureLoaded(DataUtil.Instance);
            }

            if (string.IsNullOrEmpty(encounterId))
            {
                var cfg = RegionCatalog.Get(regionId);
                encounterId = cfg?.mainEncounterId;
            }

            if (suppressRegion)
            {
                // R7: quest mid-encounters — encounter notify + wear only; no region clear / region rewards.
                QuestService.NotifyEncounterVictory(encounterId);
                Debug.Log($"[WORLD] Quest encounter victory enc={encounterId} (region progression suppressed)");
            }
            else
            {
                var result = WorldService.RegisterBattleVictory(regionId, encounterId);
                Debug.Log($"[WORLD] Victory registered region={regionId} enc={encounterId} ok={result.Success} first={result.WasFirstClear} {result.Message}");
                if (result.Success)
                {
                    QuestService.NotifyRegionVictory(regionId);
                    QuestService.NotifyEncounterVictory(encounterId);
                    lastGrant = RewardService.GrantForRegionVictory(regionId, result);
                    if (regionId == WorldConstants.OuterBeltId)
                        ChapterQuestService.NotifyOuterCleanupWon();
                    else if (regionId == WorldConstants.MiningSpurId)
                        ChapterQuestService.NotifyMiningSpurWon();
                }
            }
            Assets.Resources.Scripts.Economy.DurabilityService.ApplyCombatWearToEquipped(
                CardListManager.Instance?.cardEntities);
            ClearPendingSuppressFlags();
            LiveBattleSession.Clear();
        }

        private static void ClearPendingSuppressFlags()
        {
            PendingSuppressRegionProgression = false;
            PendingQuestId = null;
        }

        /// <summary>
        /// Spectate settlement mirrors one online farm cycle so AutoCombat keeps running
        /// and the ticker does not double-grant the same window.
        /// </summary>
        private void ApplyAutoCombatSpectateSettlement(bool victory)
        {
            var regionId = PendingBattleTargetId;
            var cards = CardListManager.Instance?.cardEntities;
            var deck = DeckService.GetActiveCombatDeck();
            var members = deck != null
                ? DeckService.GetOrderedMembers(deck.deckId, cards)
                : null;

            if (members != null)
            {
                foreach (var m in members)
                {
                    if (m != null)
                        m.farmWear += WorldConstants.FarmWearPerCycle;
                }
            }

            if (victory)
            {
                Assets.Resources.Scripts.Economy.DurabilityService.ApplyCombatWearToEquipped(cards);
                if (!string.IsNullOrEmpty(regionId))
                {
                    RewardService.GrantForFarmCycle(regionId);
                    QuestService.NotifyFarmVictory(regionId);
                }
            }

            if (!string.IsNullOrEmpty(regionId))
                WorldService.MarkFarmTick(regionId);

            var ko = new List<bool>();
            var grantMembers = new List<CardEntity>();
            if (playerCards != null && cards != null)
            {
                foreach (var view in playerCards)
                {
                    if (view?.cardEntity == null || !view.gameObject.activeSelf) continue;
                    CardEntity match = null;
                    foreach (var card in cards)
                    {
                        if (card != null && card.id == view.cardEntity.id)
                        {
                            match = card;
                            break;
                        }
                    }

                    if (match == null) continue;
                    grantMembers.Add(match);
                    ko.Add(!view.IsAlive());
                }
            }

            ProgressionService.BeginGrant();
            ProgressionService.GrantCombatToParty(
                grantMembers, ko, ProgressionCatalog.FarmCombatXpPerCycle, regionId);
            ProgressionService.GrantCommander(ProgressionCatalog.CommanderFarmXp);
            ProgressionService.EndGrant(presentUi: true);
            RefreshLivePlayerSnapshots(cards);

            if (deck?.action != null)
            {
                deck.action.lastSettledAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                DeckService.Save();
            }

            DataUtil.Instance?.SaveCardData(cards);
        }

        private void GrantCombatProgression()
        {
            var originals = CardListManager.Instance?.cardEntities;
            if (originals == null) return;
            var members = new List<CardEntity>();
            var ko = new List<bool>();
            if (playerCards != null)
            {
                foreach (var view in playerCards)
                {
                    if (view?.cardEntity == null || !view.gameObject.activeSelf) continue;
                    CardEntity match = null;
                    foreach (var card in originals)
                    {
                        if (card != null && card.id == view.cardEntity.id)
                        {
                            match = card;
                            break;
                        }
                    }

                    if (match == null) continue;
                    members.Add(match);
                    ko.Add(!view.IsAlive());
                }
            }

            float combatLeft = Mathf.Max(
                0f, ProgressionCatalog.MainBattleCombatXp - LiveBattleSession.CombatXpGranted);
            float cmdLeft = Mathf.Max(
                0f, ProgressionCatalog.CommanderBattleXp - LiveBattleSession.CommanderXpGranted);
            if (combatLeft <= 0f && cmdLeft <= 0f)
                return;

            ProgressionService.BeginGrant();
            if (combatLeft > 0f)
                ProgressionService.GrantCombatToParty(members, ko, combatLeft, PendingBattleTargetId);
            if (cmdLeft > 0f)
                ProgressionService.GrantCommander(cmdLeft);
            ProgressionService.EndGrant(presentUi: true);
            RefreshLivePlayerSnapshots(originals);
            LiveBattleSession.AddXpGranted(cmdLeft, combatLeft);
        }

        private void RefreshLivePlayerSnapshots(IList<CardEntity> originals)
        {
            if (playerCards == null || originals == null) return;
            foreach (var view in playerCards)
            {
                if (view?.cardEntity == null) continue;
                CardEntity persistent = null;
                foreach (var card in originals)
                {
                    if (card != null && card.id == view.cardEntity.id)
                    {
                        persistent = card;
                        break;
                    }
                }

                if (persistent == null) continue;
                var hp = view.currentHealth;
                view.cardEntity.ApplyProgressionFrom(persistent);
                view.ApplyBattleRuntime(hp, view.currentEnergy);
            }
        }

        private void WireReportConfirm()
        {
            if (reportConfirmWired)
                return;

            if (confirmButton == null && reportPanel != null)
            {
                var confirmTransform = reportPanel.transform.Find("ConfirmButton");
                if (confirmTransform != null)
                    confirmButton = confirmTransform.GetComponent<Button>();
            }

            if (confirmButton == null)
            {
                Debug.LogWarning($"{GetType().Name}: ConfirmButton missing on report panel.");
                return;
            }

            confirmButton.onClick.RemoveListener(OnReportConfirm);
            confirmButton.onClick.AddListener(OnReportConfirm);
            reportConfirmWired = true;
        }

        private string BuildReportSummary()
        {
            if (PendingSpectateAutoCombat)
                return UiText.T("Idle combat cycle settled.", "挂机战斗本轮已结算。");

            string xpLine = FormatXpLine();

            if (LastOutcome != BattleOutcome.Victory)
            {
                return UiText.T(
                    "Outcome: Defeat\nRewards: none — stage progress unchanged.\n",
                    "结果：失败\n奖励：无 — 攻略进度不变。\n")
                    + xpLine + "\n"
                    + UiText.T(
                        "Next: fill empty slots or level up cards in Adjust Fleet, then press Continue Campaign on the star map to retry.",
                        "下一步：在「调整舰队」补满阵位或升级卡牌，再回星图点「继续攻略」重试。");
            }

            var regionId = PendingBattleTargetId;
            if (string.IsNullOrEmpty(regionId))
            {
                return UiText.T("Outcome: Victory\nRewards: none.\n", "结果：胜利\n奖励：无。\n")
                    + xpLine + "\n"
                    + UiText.T(
                        "Next: confirm to return, then follow the quest on the bridge.",
                        "下一步：确认返回，再按舰桥上的任务继续。");
            }

            string rewards = lastGrant == null || !lastGrant.Success
                ? UiText.T("Rewards: none", "奖励：无")
                : UiText.T("Rewards: ", "奖励：")
                  + (lastGrant.CreditsGranted > 0
                      ? UiText.T($"credits +{lastGrant.CreditsGranted}  ", $"信用点 +{lastGrant.CreditsGranted}  ")
                      : "")
                  + UiText.T($"items x{lastGrant.ItemsGranted}", $"物品 x{lastGrant.ItemsGranted}")
                  + (lastGrant.ItemsPending > 0
                      ? UiText.T($" ({lastGrant.ItemsPending} to Pending Loot)", $"（{lastGrant.ItemsPending} 件转入待领取）")
                      : "");

            var view = WorldService.GetRegionView(regionId);
            string next = view == null
                ? ""
                : view.HighestClearedStage >= view.StageCount
                    ? UiText.T("Next: region cleared — deploy idle to farm it.", "下一步：区域已全部攻略，可部署挂机刷取。")
                    : UiText.T("Next: ", "下一步：") + UiText.ExploreContinueCampaign(view.CurrentStage, view.StageCount);

            return UiText.T("Outcome: Victory\n", "结果：胜利\n")
                   + rewards + "\n" + xpLine
                   + (string.IsNullOrEmpty(next) ? "" : "\n" + next);
        }

        private static string FormatXpLine()
        {
            float combat = LiveBattleSession.CombatXpGranted > 0f
                ? LiveBattleSession.CombatXpGranted
                : ProgressionCatalog.MainBattleCombatXp;
            float cmd = LiveBattleSession.CommanderXpGranted > 0f
                ? LiveBattleSession.CommanderXpGranted
                : ProgressionCatalog.CommanderBattleXp;
            return UiText.T(
                $"XP: commander +{cmd:0} · combat +{combat:0}",
                $"经验：指挥官 +{cmd:0} · 战斗 +{combat:0}");
        }

        private void ApplyReportTitle()
        {
            if (reportTitle == null && reportPanel != null)
            {
                var titleTransform = reportPanel.transform.Find("ReportTitle");
                if (titleTransform != null)
                    reportTitle = titleTransform.GetComponent<TextMeshProUGUI>();
            }

            if (reportTitle == null)
                return;

            reportTitle.text = LastOutcome switch
            {
                BattleOutcome.Victory => UiText.BattleVictory,
                BattleOutcome.Defeat => UiText.BattleDefeat,
                _ => UiText.BattleEnd
            };
        }

        private void OnReportConfirm()
        {
            Debug.Log($"{GetType().Name}: Report confirmed → Main.");
            if (spectateLoopRoutine != null)
            {
                StopCoroutine(spectateLoopRoutine);
                spectateLoopRoutine = null;
            }
            if (reportPanel != null)
                reportPanel.SetActive(false);
            var screen = PendingReturnScreen ?? AppScreen.Battle;
            PendingReturnScreen = null;
            PendingIsChapterPrologue = false;
            if (screen == AppScreen.Bridge)
                BattleSceneExit.ReturnToBridge();
            else
                BattleSceneExit.ReturnToExplore();
        }

    }
}
