using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class MenuUI : MonoBehaviour
{
    [SerializeField] private string gameSceneName;

    public void StartGame()
    {
        LetterRun2D.CampaignRun.LaunchFromLobby = true;
        SceneManager.LoadScene(gameSceneName);
    }

    public TMP_Text uidText;

    void Start() { uidText.text = AuthManager.Name; LetterRun2D.PostalFrontEnd.Menu(this); }

    public void Logout() { AuthManager.Logout(); }       // 로그아웃 버튼
}
