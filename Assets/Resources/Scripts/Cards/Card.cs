using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.SceneManagement;
using Assets.Resources.Scripts.Battle;
using Assets.Resources.Scripts.Entity;
using Assets.Resources.Scripts.Utils;
using Assets.Resources.Scripts.Main;
using Assets.Resources.Scripts.UI.Nexus;

namespace Assets.Resources.Scripts.Cards
{
    /// <summary>
    /// Scene view and combat runtime wrapper for a CardEntity.
    /// It renders card identity and bars, owns transient health/energy, plays animations and effects,
    /// and forwards clicks to collection controllers.
    /// </summary>
    /// <remarks>
    /// Call InitCard before combat or collection use. Persistent progression remains on CardEntity;
    /// transient battle report values remain on CardBattleInfoEntity.
    /// </remarks>
    public class Card : MonoBehaviour, IPointerClickHandler
    {
        public Image healthBar;
        public Image energyBar;
        public Image expBar;
        public GameObject healthBarBackground;
        public GameObject energyBarBackground;
        public GameObject expBarBackground;
        public GameObject baseObject;
        public Image baseColorImage;
        public Image characterImage;
        public Image logoImage;
        public Image backImage;
        public TextMeshProUGUI nameText;
        public DamageText[] damageTexts;
        public DebuffManager debuffManager;
        public BuffManager buffManager;
        public bool isPlayerCard;
        private bool isFlipped = false;  // **当前是否翻转**
        public CardEntity cardEntity;
        public CardBattleInfoEntity cardBattleInfoEntity;
        public delegate void CardClicked(Card card);
        public event CardClicked OnCardClicked;
        public float currentHealth = 100f;
        public float currentEnergy = 0f;
        public float currentAttack = 0f;
        public float progress = 0f;
        public int position = 0;
        public float moveDistance = 50f;
        public float forwardTime = 0.2f;
        private readonly float attackTime = 0.3f;
        public float vanishDuration = 1f;
        public float cardScale = 1.0f;
        public float animationDuration = 0.2f;
        private Vector3 startPos;
        // True once startPos holds a real rest pose (Start or board re-parent); (0,0) = slot centre is valid.
        private bool restCaptured;
        private Vector3 originalScale;
        // Damage pops alive on this card: slot start times (unscaled) and same-moment stagger rank.
        private float[] popStartedAt;
        private float lastPopAt = -10f;
        private int popSameMomentRank;
        private bool isHighlighted = false;
        private bool deathLogged;

        /// <summary>
        /// Placed in the current battle (set by BattleController.SetCard, cleared by HideCards). Stays true
        /// after the card dies and hides, so the result breakdown still lists fallen allies.
        /// </summary>
        [System.NonSerialized] public bool InBattleRoster;

        public GameObject currentEffect;
        void Awake()
        {
            // gameObject.SetActive(false);
        }

        void Start()
        {
            if (cardEntity == null) return;
            if (!restCaptured)
            {
                startPos = transform.localPosition;
                restCaptured = true;
            }
            originalScale = transform.localScale;
            energyBar.fillAmount = 0f;
            currentEffect.SetActive(true);
            cardEntity.OnDataChanged += RefreshUI;
            if (IsBattleActive() && GetComponent<GfCardHoverLift>() == null)
                gameObject.AddComponent<GfCardHoverLift>();
            if (IsBattleActive())
                BattleCardReadability.Apply(this);
            ApplyUiEffects();
        }

        void OnDestroy()
        {
            cardEntity.OnDataChanged -= RefreshUI;
        }

        /// <summary>Binds a domain card to this reusable view and configures scene-specific bars.</summary>
        public void InitCard(CardEntity cardEntity)
        {
            this.cardEntity = cardEntity;
            deathLogged = false;
            // A reused card view must not keep the previous unit's status effects.
            // ClearAll also SyncStatusVfx (P0 #2 1cff50e) so feet VFX drop with the list.
            if (debuffManager != null)
                debuffManager.ClearAll();
            var statusVfx = GetComponent<CardStatusVfx>();
            if (statusVfx != null)
                statusVfx.ClearAll();
            SetImage(cardEntity);
            SetName(string.IsNullOrEmpty(cardEntity.cardName)
                ? cardEntity.characterName.ToString()
                : cardEntity.cardName);
            FlipCard(false, false);

            healthBarBackground.SetActive(IsBattleActive());
            energyBarBackground.SetActive(IsBattleActive());
            expBarBackground.SetActive(!IsBattleActive());
            UpdateExpBar();
            if (IsBattleActive() && cardEntity != null)
            {
                currentHealth = cardEntity.Health;
                currentEnergy = 0f;
                if (healthBar != null)
                    healthBar.fillAmount = 1f;
                if (energyBar != null)
                    energyBar.fillAmount = 0f;
                BattleCardReadability.Apply(this);
            }
        }

        /// <summary>Restores mid-fight HP/energy when resuming a live battle session.</summary>
        public void ApplyBattleRuntime(float hp, float energy)
        {
            if (cardEntity == null) return;
            currentHealth = Mathf.Clamp(hp, 0f, Mathf.Max(1f, cardEntity.Health));
            currentEnergy = Mathf.Clamp(energy, 0f, cardEntity.maxEnergy);
            if (healthBar != null)
                healthBar.fillAmount = currentHealth / Mathf.Max(1f, cardEntity.Health);
            BattleCardReadability.RefreshHp(this);
            if (energyBar != null)
                energyBar.fillAmount = cardEntity.maxEnergy > 0f
                    ? currentEnergy / cardEntity.maxEnergy
                    : 0f;
            if (currentHealth <= 0f)
                gameObject.SetActive(false);
        }

        public void UpdateEnergyBar(float energy)
        {
            currentEnergy = Mathf.Min(currentEnergy + energy, cardEntity.maxEnergy);

            if (energyBar != null)
            {
                energyBar.fillAmount = currentEnergy / cardEntity.maxEnergy;
            }
        }

        public void ResetEnergyBar()
        {
            currentEnergy = 0f;
            if (energyBar != null)
            {
                energyBar.fillAmount = 0f;
            }
        }

        public void UpdateExpBar()
        {
            if (IsBattleActive()) return;
            expBar.fillAmount = cardEntity.CurrentExp / cardEntity.ExpToNextLevel;
        }

        /// <summary>Queues damage presentation and applies battle state changes asynchronously.</summary>
        public void TakeDamage(Card player, List<DamageEntity> damage)
        {
            BattleLog.Hits(player, this, damage);
            bool crit = false;
            bool shield = false;
            if (damage != null)
            {
                for (int i = 0; i < damage.Count; i++)
                {
                    var d = damage[i];
                    if (d == null) continue;
                    if (d.criticalMultiplier > 1f) crit = true;
                    if (d.shieldAbsorbed > 0.01f) shield = true;
                }
            }
            if (shield)
                PulseShieldAbsorb();
            else if (crit)
                PulseCriticalHit();
            else
                PulseHit();
            StartCoroutine(ApplyDamage(player, damage));
            if (CardEffectManager.Instance != null)
                CardEffectManager.Instance.SpawnHitEffect(this, damage);
        }

        /// <summary>Lightweight Nexus hit feedback (LitMotion shake + scale pulse).</summary>
        public void PulseHit()
        {
            if (!gameObject.activeInHierarchy)
                return;
            var baseScale = originalScale.sqrMagnitude > 0.001f ? originalScale : transform.localScale;
            var restPos = RestLocalPosition;
            transform.localScale = baseScale;
            GfUiMotion.HitShake(transform, restPos);
            GfUiMotion.HitPulse(transform, baseScale);
            GfUiVfx.PlayCardHitBurst(transform.parent, HitVfxLocalPosition(),
                Economy.Domain.UiFeedbackRules.Kind.NormalAttack);
        }

        /// <summary>Crit amplify: stronger shake/pulse + denser red burst.</summary>
        public void PulseCriticalHit()
        {
            if (!gameObject.activeInHierarchy)
                return;
            var baseScale = originalScale.sqrMagnitude > 0.001f ? originalScale : transform.localScale;
            var restPos = RestLocalPosition;
            transform.localScale = baseScale;
            GfUiFeedback.Shake(transform, Economy.Domain.UiFeedbackRules.Kind.CriticalHit, restPos);
            GfUiFeedback.PulseScale(transform, Economy.Domain.UiFeedbackRules.Kind.CriticalHit, baseScale);
            GfUiVfx.PlayCardHitBurst(transform.parent, HitVfxLocalPosition(),
                Economy.Domain.UiFeedbackRules.Kind.CriticalHit);
            if (baseColorImage != null)
                GfUiFeedback.FlashGraphic(baseColorImage, Economy.Domain.UiFeedbackRules.Kind.CriticalHit);
        }

        /// <summary>Shield absorb: cyan flash, light shake, muted particles.</summary>
        public void PulseShieldAbsorb()
        {
            if (!gameObject.activeInHierarchy)
                return;
            var baseScale = originalScale.sqrMagnitude > 0.001f ? originalScale : transform.localScale;
            var restPos = RestLocalPosition;
            GfUiFeedback.Shake(transform, Economy.Domain.UiFeedbackRules.Kind.ShieldAbsorb, restPos);
            GfUiFeedback.PulseScale(transform, Economy.Domain.UiFeedbackRules.Kind.ShieldAbsorb, baseScale);
            GfUiVfx.PlayCardHitBurst(transform.parent, HitVfxLocalPosition(),
                Economy.Domain.UiFeedbackRules.Kind.ShieldAbsorb);
            if (baseColorImage != null)
                GfUiFeedback.FlashGraphic(baseColorImage, Economy.Domain.UiFeedbackRules.Kind.ShieldAbsorb);
        }

        /// <summary>
        /// Free pop slot on this card (lowest not showing, else oldest) and its start delay; live pops are pushed
        /// up a row, so numbers from overlapping hits (two attackers, multi-hit skills, a cosmetic MISS) never
        /// draw on top of each other.
        /// </summary>
        private int NextPopSlot(out float delay)
        {
            int n = damageTexts.Length;
            if (popStartedAt == null || popStartedAt.Length != n)
                popStartedAt = new float[n];
            var busy = new bool[n];
            for (int i = 0; i < n; i++)
                busy[i] = damageTexts[i] != null && damageTexts[i].IsShowing;
            int slot = Economy.Domain.DamageNumberRules.PickSlot(busy, popStartedAt);
            if (damageTexts[slot] == null)
                slot = 0;
            // Feed stack: every number still showing on this card moves up a row for the new one.
            for (int i = 0; i < n; i++)
                if (busy[i] && i != slot)
                    damageTexts[i].PushUp();

            float now = Time.unscaledTime;
            popSameMomentRank = now - lastPopAt < Economy.Domain.DamageNumberRules.SameMomentSeconds
                ? popSameMomentRank + 1
                : 0;
            lastPopAt = now;
            popStartedAt[slot] = now;

            var theme = GfUiMotion.Theme;
            float stagger = theme != null ? theme.DamagePopStaggerSeconds : Economy.Domain.UiMotionRules.DamagePopStaggerSeconds;
            delay = Economy.Domain.DamageNumberRules.StartDelay(popSameMomentRank, stagger);
            return slot;
        }

        private IEnumerator ApplyDamage(Card player, List<DamageEntity> damage)
        {
            Debug.Log("ApplyDamage: " + damage.Count);
            if (damageTexts == null || damageTexts.Length == 0)
            {
                Debug.LogWarning("DamageTextManager: damageTexts is null");
                yield break;
            }
            foreach (var d in damage)
            {
                if (d == null)
                    continue;
                bool blocked = d.blocked && d.damageType == DamageType.DAMAGE;
                if (d.damageAmount == 0f && !blocked && d.damageType != DamageType.MISS && d.damageType != DamageType.CURE)
                    continue;
                int slot = NextPopSlot(out float popDelay);
                DamageText dt = damageTexts[slot];
                bool heal = d.damageType == DamageType.CURE;
                var kind = Economy.Domain.DamageNumberRules.ClassifyHit(
                    d.damageType == DamageType.MISS, blocked, heal, d.criticalMultiplier);
                string text = Economy.Domain.DamageNumberRules.Label(kind, d.damageAmount);
                if (!ColorUtility.TryParseHtmlString(Economy.Domain.DamageNumberRules.Hex(kind), out var textColor))
                    textColor = Color.white;
                if (d.damageType == DamageType.DAMAGE)
                {
                    cardBattleInfoEntity.injury += d.damageAmount;
                    player.cardBattleInfoEntity.damage += d.damageAmount;
                }
                else if (d.damageType == DamageType.SPECIAL_DAMAGE)
                {
                    cardBattleInfoEntity.injury += d.damageAmount;
                }

                float popScale = Economy.Domain.DamageNumberRules.PopScale(kind);
                if (UI.Nexus.GfGameSettings.DamageNumbers)
                    dt.SetDamageText(text, textColor, popScale, slot, popDelay);
                if (heal)
                    currentHealth = Mathf.Min(cardEntity.Health, currentHealth + Mathf.Abs(d.damageAmount));
                else
                    currentHealth -= d.damageAmount;
                if (healthBar != null)
                    healthBar.fillAmount = Mathf.Clamp01(currentHealth / Mathf.Max(1f, cardEntity.Health));
                BattleCardReadability.RefreshHp(this);
                yield return new WaitForSeconds(attackTime);
            }
            if (currentHealth <= 0f && BossPhaseDirector.TryAdvance(this))
                yield break;

            if (healthBar != null)
                healthBar.fillAmount = currentHealth / Mathf.Max(1f, cardEntity.Health);
            BattleCardReadability.RefreshHp(this);
            if (currentHealth <= 0)
            {
                Die();
            }
        }

        public void Die()
        {
            Debug.Log("Die: " + cardEntity.characterName.ToString());
            // Overlapping hit coroutines can both finish below 0 HP.
            if (!deathLogged)
            {
                deathLogged = true;
                BattleLog.Defeated(this);
            }
            Sequence seq = DOTween.Sequence();
            seq.Join(transform.DOScale(Vector3.zero, vanishDuration).SetEase(Ease.InBack));
            seq.OnComplete(() => HideCard());
        }

        public void HideCard()
        {
            gameObject.SetActive(false);
        }

        public void PlayAttackAnimation()
        {
            Vector3 attackPos = isPlayerCard ? startPos + new Vector3(moveDistance, 0, 0) : startPos - new Vector3(moveDistance, 0, 0);
            // LitMotion flight out, then return — presentation only.
            GfUiMotion.PlayFlight(transform, startPos, attackPos);
            GfUiVfx.PlayTrailThenHit(transform.parent, startPos, attackPos,
                Economy.Domain.UiFeedbackRules.Kind.NormalAttack);
            var theme = GfUiMotion.Theme;
            float outSec = theme != null ? theme.PlayFlightSeconds : 0.28f;
            DOVirtual.DelayedCall(outSec, () =>
            {
                if (this == null || transform == null) return;
                GfUiMotion.PlayFlight(transform, attackPos, startPos);
            });
        }

        public void FlipCard(bool isFlipped, bool isAnimated)
        {
            this.isFlipped = isFlipped;
            transform.DORotate(new Vector3(0, 90, 0), isAnimated ? 0.2f : 0f).OnComplete(() =>
            {
                baseObject.SetActive(!isFlipped);
                baseColorImage.gameObject.SetActive(!isFlipped);
                backImage.gameObject.SetActive(isFlipped);
                transform.DORotate(new Vector3(0, 180 * (isFlipped ? 1 : 0), 0), isAnimated ? 0.2f : 0f);
            });
        }

        public void Highlight(float cardScale)
        {
            Debug.Log(isHighlighted + " Highlight Card: " + cardEntity.characterName + " Tier: " + cardEntity.CharacterTier);
            if (isHighlighted)
            {
                return;
            }
            if (GameStatusManager.Instance.CurrentScene == CurrentScene.CARDS_MENU)
            {
                // Unhighlight all cards currently in Card Menu
                CardListManager.Instance.UnhighlightAllCards();
            }
            isHighlighted = true;
            transform.DOScale(new Vector3(cardScale, cardScale, 1), animationDuration).SetEase(Ease.OutBack);
            ApplyUiEffects(selected: true);
        }

        public void Unhighlight(float cardScale)
        {
            Debug.Log(isHighlighted + " Unhighlight Card: " + cardEntity.characterName + " Tier: " + cardEntity.CharacterTier);
            if (!isHighlighted)
                return;

            isHighlighted = false;
            // 恢复原始缩放
            transform.DOScale(new Vector3(cardScale, cardScale, 1f), animationDuration).SetEase(Ease.InBack);
            ApplyUiEffects(selected: false);
        }
        /// <summary>
        /// Re-reads the rest pose after the battle board re-parents this card into a layout slot,
        /// so attack flights, shakes, and hit pulses return to the slot centre at rest scale.
        /// </summary>
        public void ResetRestPose()
        {
            startPos = transform.localPosition;
            restCaptured = true;
            originalScale = transform.localScale.sqrMagnitude > 0.001f ? transform.localScale : Vector3.one;
            var hover = GetComponent<GfCardHoverLift>();
            if (hover != null)
                hover.Recapture();
        }

        /// <summary>Local rest position (slot centre after layout); see <see cref="Economy.Domain.CardRestPoseRules"/>.</summary>
        public Vector3 RestLocalPosition
        {
            get
            {
                var live = transform.localPosition;
                Economy.Domain.CardRestPoseRules.RestPosition(restCaptured, startPos.x, startPos.y, live.x, live.y,
                    out float x, out float y);
                return new Vector3(x, y, restCaptured ? startPos.z : live.z);
            }
        }

        /// <summary>Local rest scale (falls back to the live scale before capture).</summary>
        public Vector3 RestLocalScale => originalScale.sqrMagnitude > 0.001f ? originalScale : transform.localScale;

        /// <summary>
        /// Boss entrance / phase warning: scale pulse, shake and flash around the live rest pose, so a
        /// warning that starts before (or during) the board re-parent still ends at the slot centre.
        /// </summary>
        public void PlayBossWarning()
        {
            if (!gameObject.activeInHierarchy)
                return;
            GfUiFeedback.PulseScale(transform, Economy.Domain.UiFeedbackRules.Kind.BossWarning, RestLocalScale);
            GfUiFeedback.ShakeAroundRest(transform, Economy.Domain.UiFeedbackRules.Kind.BossWarning,
                () => RestLocalPosition);
            if (baseColorImage != null)
                GfUiFeedback.FlashGraphic(baseColorImage, Economy.Domain.UiFeedbackRules.Kind.BossWarning);
        }

        /// <summary>
        /// World point for a card-local offset measured from the card's rest pose, so pops and labels
        /// stay put while the card is mid-flight, shaking, or pulsing.
        /// </summary>
        public Vector3 RestWorldPoint(Vector3 localOffset)
        {
            var scale = originalScale.sqrMagnitude > 0.001f ? originalScale : Vector3.one;
            var local = startPos + Vector3.Scale(localOffset, scale);
            return transform.parent != null ? transform.parent.TransformPoint(local) : transform.TransformPoint(localOffset);
        }

        public void SetCardScale(float scale)
        {
            cardScale = scale;
            transform.localScale = new Vector3(cardScale, cardScale, 1f);
        }

        public void SetImage(CardEntity cardEntity)
        {
            if (cardEntity != null && !string.IsNullOrEmpty(cardEntity.portraitKey))
            {
                SetEnemyImage(cardEntity);
                return;
            }

            Debug.Log("Tier Image: " + cardEntity.CharacterTier.ToString());
            var portraitKey = Assets.Resources.Scripts.Economy.OutfitService.ResolvePortraitKey(cardEntity.characterName.ToString());
            Sprite characterSprite = ImageUtil.GetSpriteByName(ImageUtil.characterImagePath, portraitKey)
                ?? ImageUtil.GetSpriteByName(ImageUtil.characterImagePath, cardEntity.characterName.ToString() + "_01");
            Sprite baseColorSprite = ImageUtil.GetSpriteByName(ImageUtil.cardBkImagePath, cardEntity.CharacterTier.ToString() + "_Default");
            // Hand-made Tier*_Default backgrounds are the card base; no AI card-art override.

            if (logoImage != null)
                logoImage.enabled = true;
            characterImage.sprite = characterSprite;
            baseColorImage.sprite = baseColorSprite;
            // TierS / TierSS have no coin art: draw one instead of the blank default sprite.
            GfTierBadge.Apply(logoImage, cardEntity.CharacterTier.ToString(), ImageUtil.badgeImagePath);
            ApplyUiEffects();
        }

        /// <summary>
        /// Enemy art, player-card scheme: Tier*_Default (enemy tier) under a transparent
        /// <c>&lt;portraitKey&gt;_01</c>; enemies with only the old opaque plate keep it on both layers.
        /// </summary>
        void SetEnemyImage(CardEntity enemy)
        {
            Sprite transparent = UnityEngine.Resources.Load<Sprite>(
                ImageUtil.characterImagePath + Economy.Domain.EnemyCardArtRules.TransparentKey(enemy.portraitKey));
            Sprite baked = transparent == null
                ? UnityEngine.Resources.Load<Sprite>(ImageUtil.characterImagePath + enemy.portraitKey)
                : null;
            var layering = Economy.Domain.EnemyCardArtRules.Choose(transparent != null, baked != null);
            string tier = enemy.CharacterTier.ToString();

            Sprite character;
            Sprite baseColor;
            if (Economy.Domain.EnemyCardArtRules.ShowsTierBackground(layering))
            {
                character = transparent;
                baseColor = ImageUtil.GetSpriteByName(
                    ImageUtil.cardBkImagePath, Economy.Domain.EnemyCardArtRules.TierBackgroundKey(tier));
            }
            else
            {
                character = baked != null ? baked : ImageUtil.GetSpriteByName(ImageUtil.characterImagePath, enemy.portraitKey);
                baseColor = character;
            }

            if (characterImage != null)
            {
                characterImage.sprite = character;
                characterImage.color = Color.white;
            }

            if (baseColorImage != null)
            {
                baseColorImage.sprite = baseColor;
                baseColorImage.color = Color.white;
            }

            if (logoImage != null)
            {
                bool badge = Economy.Domain.EnemyCardArtRules.ShowsBadge(layering);
                logoImage.enabled = badge;
                if (badge)
                    GfTierBadge.Apply(logoImage, tier, ImageUtil.badgeImagePath);
            }
            ApplyUiEffects();
        }

        /// <summary>Rarity glow / selection outline via UIEffect — presentation only.</summary>
        public void ApplyUiEffects(bool selected = false, bool unavailable = false)
        {
            var target = baseColorImage != null ? baseColorImage : characterImage;
            if (target == null || cardEntity == null)
                return;
            if (unavailable)
            {
                GfUiEffect.ApplyGrayscale(target, true);
                GfUiEffect.ApplySelectedOutline(target, false);
                return;
            }

            GfUiEffect.ApplyRarityGlow(target, cardEntity.CharacterTier);
            GfUiEffect.ApplySelectedOutline(target, selected);
        }

        /// <summary>Hit VFX anchor in world space: the card edge facing the attacker, upper half.</summary>
        public Vector3 HitVfxWorldPosition()
        {
            var rt = transform as RectTransform;
            if (rt == null)
                return transform.position;
            Economy.Domain.CardReadabilityRules.HitAnchor(
                isPlayerCard, rt.rect.width, rt.rect.height, out float x, out float y);
            return rt.TransformPoint(rt.rect.center + new Vector2(x, y));
        }

        /// <summary>Status VFX anchor in world space: centred at the feet, just above the HP bar.</summary>
        public Vector3 FeetVfxWorldPosition()
        {
            var rt = transform as RectTransform;
            if (rt == null)
                return transform.position;
            Economy.Domain.CardReadabilityRules.FeetAnchor(rt.rect.width, rt.rect.height, out float x, out float y);
            return rt.TransformPoint(rt.rect.center + new Vector2(x, y));
        }

        /// <summary>Same anchor as <see cref="FeetVfxWorldPosition"/>, in the parent's local space.</summary>
        public Vector3 FeetVfxLocalPosition()
        {
            if (transform.parent == null)
                return transform.localPosition;
            return transform.parent.InverseTransformPoint(FeetVfxWorldPosition());
        }

        /// <summary>Same anchor as <see cref="HitVfxWorldPosition"/>, in the parent's local space.</summary>
        public Vector3 HitVfxLocalPosition()
        {
            if (transform.parent == null)
                return transform.localPosition;
            return transform.parent.InverseTransformPoint(HitVfxWorldPosition());
        }

        public void SetName(string name)
        {
            if (nameText != null)
                nameText.text = name;
        }

        public bool IsAlive()
        {
            return currentHealth > 0 && gameObject.activeSelf;
        }

        public bool IsMaxEnergy()
        {
            return currentEnergy >= cardEntity.maxEnergy;
        }

        public bool IsBattleActive()
        {
            return SceneManager.GetActiveScene().name == "BattleScene";
        }

        public void RefreshUI()
        {
            expBar.fillAmount = cardEntity.CurrentExp / cardEntity.ExpToNextLevel;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!IsBattleActive() && OnCardClicked != null)
            {
                OnCardClicked(this);
            }
        }
    }
}
