using UnityEngine;
using UnityEngine.Networking;
using System.Collections;

public class ScoreSaver : MonoBehaviour
{
    public string dbUrl;
    public static ScoreSaver Instance;
    bool busy;
    int pending = -1;
    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }
    public void Save(int score)
    {
        if (string.IsNullOrEmpty(AuthManager.Uid) || string.IsNullOrEmpty(dbUrl)) return;
        // Do not drop an ad reward if the initial result is still being saved.
        pending = Mathf.Max(pending, score);
        if (!busy) StartCoroutine(Flush());
    }
    IEnumerator Flush()
    {
        busy = true;
        while (pending >= 0)
        {
            int score = pending; pending = -1;
            string url = dbUrl.TrimEnd('/') + "/scores/" + AuthManager.Uid + ".json?auth=" + AuthManager.IdToken;
            int best = 0;
            using (UnityWebRequest get = UnityWebRequest.Get(url))
            {
                yield return get.SendWebRequest();
                if (get.result != UnityWebRequest.Result.Success)
                { Debug.LogWarning("score read failed " + get.error); continue; }
                string old = get.downloadHandler.text.Trim();
                if (old.StartsWith("{"))
                {
                    ScoreData data = null;
                    try { data = JsonUtility.FromJson<ScoreData>(old); }
                    catch (System.Exception) { Debug.LogWarning("score data format invalid"); }
                    if (data == null) continue;
                    best = data.score;
                }
            }
            if (score <= best) { Debug.Log("기존 최고 점수 유지: " + best); continue; }
            string body = JsonUtility.ToJson(new ScoreData { name = AuthManager.Name, score = score });
            using (UnityWebRequest req = UnityWebRequest.Put(url, body))
            {
                req.SetRequestHeader("Content-Type", "application/json");
                yield return req.SendWebRequest();
                Debug.Log(req.result == UnityWebRequest.Result.Success ? "saved score = " + score : "save failed " + req.error);
            }
        }
        busy = false;
    }
    [System.Serializable] public class ScoreData { public string name; public int score; }
}
