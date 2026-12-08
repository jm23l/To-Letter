using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Shop : MonoBehaviour
{
    public TMP_Text coinText, statusText;                  // 가진 코인, 구매 결과 안내
    public TMP_Text coinButtonText, noAdsButtonText;       // 두 버튼 안의 글자
    public Button coinButton, noAdsButton;

    void Start()
    {
        SetButtons(false);                                 // 준비되기 전에는 누르지 못하게
        DummyIAP.OnChanged = Refresh;                      // 코인이나 보유 상품이 바뀌면 화면 갱신
        DummyIAP.Init(AuthManager.Uid, AuthManager.IdToken, OnReady);
    }

    void OnDestroy() { DummyIAP.OnChanged = null; }        // 씬을 떠날 때 연결 해제
    void OnReady() { SetButtons(true); Refresh(); }
    void SetButtons(bool on) { coinButton.interactable = on; noAdsButton.interactable = on; }

    void Refresh()
    {
        DummyProduct coin = DummyIAP.GetProduct("coin_100"), noAds = DummyIAP.GetProduct("no_ads");
        coinText.text = "코인 " + DummyIAP.Coins;
        coinButtonText.text = coin.title + "  " + coin.price;              // 이름과 가격은 모듈에서 받음
        noAdsButtonText.text = DummyIAP.IsOwned("no_ads") ? "광고 제거  구매 완료" : noAds.title + "  " + noAds.price;
    }
    public void BuyCoins() { DummyIAP.Buy("coin_100", OnResult); }         // 코인 버튼의 On Click
    public void BuyNoAds() { DummyIAP.Buy("no_ads", OnResult); }           // 광고 제거 버튼의 On Click


    void OnResult(PurchaseResult result)                   // 결제가 끝나면 모듈이 부름
    {
        if (result.state == PurchaseState.Success) statusText.text = "구매 완료";
        else if (result.state == PurchaseState.Pending) statusText.text = "결제 대기 중. 완료되면 코인이 들어옴";
        else statusText.text = "구매 안 됨: " + result.message;            // 취소, 결제 실패, 이미 보유
        Refresh();
    }
}
