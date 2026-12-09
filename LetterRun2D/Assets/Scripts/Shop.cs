using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Shop : MonoBehaviour
{
    public TMP_Text coinText, statusText, coinButtonText, noAdsButtonText;
    public Button coinButton, noAdsButton;
    string pendingProduct;
    bool waitingForConfirmation;

    void Start()
    {
        SetButtons(false);
        if (string.IsNullOrEmpty(AuthManager.IdToken)) return;
        DummyIAP.OnChanged += Refresh;
        DummyIAP.OnPendingFinished += OnPendingFinished;
        DummyIAP.Init(AuthManager.Uid, AuthManager.IdToken, OnReady);
        Invoke(nameof(ShowLoadHint), 8f);
    }

    void ShowLoadHint()
    {
        if (!DummyIAP.IsReady)
            statusText.text = "상점 연결을 확인하세요. 로그인과 Firebase 규칙을 확인해 주세요.";
    }

    void OnDestroy() { DummyIAP.OnChanged -= Refresh; DummyIAP.OnPendingFinished -= OnPendingFinished; }

    void OnPendingFinished(string id, bool success)
    {
        pendingProduct = null;
        statusText.text = success ? "대기 결제 완료" : "대기 결제 실패 · 서버 기록 확인";
        Refresh();
    }

    void OnReady()
    {
        if (this == null) return;
        statusText.text = "결과 화면에서 30코인으로 점수 2배";
        Refresh();
    }

    void SetButtons(bool available)
    {
        coinButton.interactable = noAdsButton.interactable = available;
    }

    void Refresh()
    {
        var coins = DummyIAP.GetProduct("coin_100");
        var removal = DummyIAP.GetProduct("no_ads");
        coinText.text = "보유 코인 " + DummyIAP.Coins;
        coinButtonText.text = coins.title + " " + coins.price;
        noAdsButtonText.text = DummyIAP.IsOwned(removal.id) ? "광고 제거 · 구매 완료" : removal.title + " " + removal.price;
        SetButtons(DummyIAP.IsReady && !waitingForConfirmation && pendingProduct == null);
    }

    public void BuyCoins() { Buy("coin_100"); }
    public void BuyNoAds() { Buy("no_ads"); }

    void Buy(string id)
    {
        if (!DummyIAP.IsReady || waitingForConfirmation || pendingProduct != null) return;
        waitingForConfirmation = true;
        SetButtons(false);
        DummyIAP.Buy(id, result =>
        {
            if (this == null) return;
            waitingForConfirmation = false;
            switch (result.state)
            {
                case PurchaseState.Success: statusText.text = "구매 완료"; break;
                case PurchaseState.Pending:
                    pendingProduct = id;
                    statusText.text = "결제 대기 중"; break;
                case PurchaseState.Cancelled: statusText.text = "구매 취소"; break;
                case PurchaseState.AlreadyOwned: statusText.text = "이미 보유한 상품"; break;
                default: statusText.text = "구매 실패 · " + result.message; break;
            }
            Refresh();
        });
    }
}
