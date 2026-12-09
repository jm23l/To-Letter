using UnityEngine;
using UnityEngine.UI;

namespace LetterRun2D
{
    public class LetterRunAds : MonoBehaviour
    {
        [Tooltip("실습 2~3에서만 켜기. 실습 4 이후에는 끄기")]
        public bool practiceEveryThirdRestart;
        [Min(0)] public float adCooldown = 30f;
        static int playCount;
        static float lastAdTime = -999f;
        DeliveryGame game;
        DummyAds ads;
        AdStats stats;
        Button rewardButton, coinButton;
        bool paidWithCoins;
        const int DoubleCost = 30;
        bool busy, rewarded;
        int roundId;
        public int ResultScore { get; private set; }
        string resultHeading;

        public void Initialize(DeliveryGame owner)
        {
            game = owner;
            ads = GetComponent<DummyAds>();
            if (ads == null) ads = gameObject.AddComponent<DummyAds>();
            stats = GetComponent<AdStats>();
            if (stats == null) stats = gameObject.AddComponent<AdStats>();
            ads.AdShown += OnAdShown;
            // Clone the styled retry button, then replace its event rather than copying handlers.
            rewardButton = Instantiate(game.retryButton, game.retryButton.transform.parent);
            rewardButton.name = "DoubleButton";
            rewardButton.onClick = new Button.ButtonClickedEvent();
            rewardButton.onClick.AddListener(WatchAdForDouble);
            rewardButton.GetComponentInChildren<Text>(true).text = "광고 보고 점수 2배";
            coinButton = Instantiate(game.retryButton, game.retryButton.transform.parent);
            coinButton.name = "CoinDoubleButton";
            coinButton.onClick = new Button.ButtonClickedEvent();
            coinButton.onClick.AddListener(SpendCoinsForDouble);
            coinButton.GetComponentInChildren<Text>(true).text = "30코인으로 점수 2배";
            coinButton.gameObject.SetActive(false);
            Place(game.retryButton, -80f);
            Place(coinButton, -200f);
            Place(rewardButton, -140f);
            Place(game.menuButton, -260f);
            var label = game.resultLabel;
            label.fontSize = 21;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 16;
            label.resizeTextMaxSize = 21;
            label.rectTransform.anchoredPosition = new Vector2(0, 32);
            label.rectTransform.sizeDelta = new Vector2(370, 180);
            rewardButton.gameObject.SetActive(false);
        }
        void Place(Button button, float y)
        {
            var r = (RectTransform)button.transform;
            r.anchoredPosition = new Vector2(0, y);
            r.sizeDelta = new Vector2(324, 50);
            var text = button.GetComponentInChildren<Text>(true);
            text.rectTransform.sizeDelta = new Vector2(308, 46);
            text.fontSize = 20;
        }
        void OnAdShown(bool isRewarded)
        {
            // The lesson's rewarded count means completed, rewarded views, not all impressions.
            if (!isRewarded) { lastAdTime = Time.realtimeSinceStartup; stats.Count("interstitial"); }
        }
        public void ResetRound()
        {
            roundId++; paidWithCoins = false; rewarded = false; busy = false; ResultScore = 0;
            if (rewardButton != null) rewardButton.gameObject.SetActive(false);
        }
        public void ShowResult(bool won)
        {
            ResultScore = game.Campaign != null ? game.Campaign.TotalScore : game.Delivered;
            resultHeading = won ? "배달 성공!" : "시간 종료!";
            RefreshResult();
            ScoreSaver.Instance?.Save(ResultScore);
        }
        void RefreshResult()
        {
            if (game.Campaign != null)
            {
                game.resultLabel.text = game.Campaign.ResultSummary + $"\n최종 점수 {ResultScore}" + (paidWithCoins ? " · 코인 보상 적용" : rewarded ? " · 광고 보상 적용" : "");
                return;
            }
            game.resultLabel.text = resultHeading +
                $"\n배달한 편지 {game.Delivered}/{game.targetDeliveries}\n남은 시간 {Mathf.CeilToInt(game.RemainingTime)}초" +
                $"\n점수 {ResultScore}" + (paidWithCoins ? " · 코인 보상 적용" : rewarded ? " · 광고 보상 적용" : "");
        }
        void Update()
        {
            if (rewardButton == null) return;
            bool result = game.State == RoundState.Result;
            rewardButton.gameObject.SetActive(result && !rewarded && ads.IsRewardedReady());
            coinButton.gameObject.SetActive(result && !rewarded && DummyIAP.IsReady && DummyIAP.Coins >= DoubleCost);
            coinButton.interactable = !busy;
            rewardButton.interactable = !busy;
            game.retryButton.interactable = !busy;
            game.menuButton.interactable = !busy;
        }
        public void Restart()
        {
            if (busy || game.State != RoundState.Result) return;
            busy = true; playCount++;
            bool eligible = practiceEveryThirdRestart ? playCount % 3 == 0 :
                playCount >= 2 && Time.realtimeSinceStartup - lastAdTime >= adCooldown;
            if (eligible && !DummyIAP.IsOwned("no_ads") && ads.IsInterstitialReady()) ads.ShowInterstitial(Reload);
            else Reload();
        }
        void Reload()
        {
            busy = false;
            // LetterRun resets the round without loading the Login/Menu scenes again.
            game.BeginRound();
            game.Audio?.Play(AudioCue.Button);
        }
        public void SpendCoinsForDouble()
        {
            if (busy || rewarded || game.State != RoundState.Result || !DummyIAP.IsReady || DummyIAP.Coins < DoubleCost) return;
            busy = true;
            int requestRound = roundId;
            DummyIAP.Spend(DoubleCost, success =>
            {
                if (this == null || requestRound != roundId) return;
                busy = false;
                if (!success) { RefreshResult(); game.resultLabel.text += "\n코인 차감 실패"; return; }
                paidWithCoins = rewarded = true;
                ResultScore *= 2;
                RefreshResult();
                ScoreSaver.Instance?.Save(ResultScore);
            });
        }

        public void WatchAdForDouble()
        {
            if (busy || rewarded || game.State != RoundState.Result || !ads.IsRewardedReady()) return;
            busy = true;
            int requestRound = roundId;
            ads.ShowRewarded(earned =>
            {
                busy = false;
                if (!earned || rewarded || requestRound != roundId || game.State != RoundState.Result) return;
                rewarded = true;
                ResultScore *= 2;
                stats.Count("rewarded");
                RefreshResult();
                ScoreSaver.Instance?.Save(ResultScore);
                Debug.Log("광고 보상 지급: 결과 점수 " + ResultScore);
            });
        }
        void OnDestroy() { if (ads != null) ads.AdShown -= OnAdShown; }
        [ContextMenu("실습용 광고 빈도 초기화")]
        void ResetFrequency() { playCount = 0; lastAdTime = -999f; Debug.Log("광고 빈도 초기화 완료"); }
    }
}
