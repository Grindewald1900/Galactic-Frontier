using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.UI.Nexus;
using UnityEngine;
using DG.Tweening;

namespace Assets.Resources.Scripts.Battle
{
    // Information shows up at center of screen, e.g. "Battle Start" "Round 1"
    public class BattleInfo : MonoBehaviour
    {
        [SerializeField] private TMPro.TextMeshProUGUI battleInfoText; // Reference to UI text
        [SerializeField] private float animationDuration = 1.0f;
        public bool isBattleInfoActive = false;
        private Vector3 originalScale;
        private BattleStartBanner startBanner;
        public static BattleInfo Instance { get; private set; }

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            if (battleInfoText != null)
            {
                originalScale = battleInfoText.transform.localScale;
                battleInfoText.gameObject.SetActive(false);
            }
        }

        public void Hide()
        {
            if (battleInfoText == null)
                return;
            battleInfoText.DOKill();
            battleInfoText.gameObject.SetActive(false);
            if (startBanner != null)
                startBanner.Stop();
            isBattleInfoActive = false;
        }

        void OnDestroy()
        {
            if (startBanner != null)
                Destroy(startBanner.gameObject);
        }

        /// <summary>
        /// 「战斗开始」 banner (P0 #1). Holds <see cref="isBattleInfoActive"/> while it plays so BattleController's
        /// WaitUntil keeps working unchanged.
        /// </summary>
        public bool PlayBattleStart()
        {
            if (isBattleInfoActive)
                return true;
            var banner = EnsureStartBanner();
            if (banner == null)
                return false;
            isBattleInfoActive = true;
            banner.Play(() => isBattleInfoActive = false);
            return true;
        }

        /// <summary>Freeze the start banner at <paramref name="seconds"/> (captures). Pass a negative value to hide it.</summary>
        public void PreviewBattleStart(float seconds)
        {
            var banner = EnsureStartBanner();
            if (banner == null)
                return;
            if (seconds < 0f)
                banner.Stop();
            else
                banner.Preview(seconds);
        }

        private BattleStartBanner EnsureStartBanner()
        {
            if (startBanner == null)
                startBanner = BattleStartBanner.Create();
            return startBanner;
        }

        public void PlayBattleInfoAnimation(string info)
        {
            if (isBattleInfoActive) return;
            if (info == BattleBannerRules.LegacyCue && PlayBattleStart()) return;
            if (battleInfoText == null) return;
            isBattleInfoActive = true;
            battleInfoText.text = info;
            battleInfoText.gameObject.SetActive(true);
            battleInfoText.transform.localScale = Vector3.zero;

            // Scale up with bounce
            battleInfoText.transform.DOScale(originalScale, animationDuration)
                .SetEase(Ease.OutBounce)
                .OnComplete(() =>
                {
                    // Wait and scale down
                    battleInfoText.transform.DOScale(Vector3.zero, animationDuration * 0.5f)
                        .SetEase(Ease.InBack)
                        .SetDelay(0.5f)
                        .OnComplete(() =>
                        {
                            battleInfoText.gameObject.SetActive(false);
                            isBattleInfoActive = false;
                        });
                });
        }
    }
}