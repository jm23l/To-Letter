using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;

public class AdStats : MonoBehaviour
{
    public string dbUrl;
    public static AdStats Instance;
    struct Entry { public string uid, token, kind, url; public int count; }
    readonly Queue<Entry> pending = new Queue<Entry>();
    bool sending;
    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }
    public void Count(string kind)
    {
        if (kind != "interstitial" && kind != "rewarded") return;
        string uid = AuthManager.Uid;
        string key = "ad_" + (string.IsNullOrEmpty(uid) ? "offline" : uid) + "_" + kind;
        int n = PlayerPrefs.GetInt(key, 0) + 1;
        PlayerPrefs.SetInt(key, n); PlayerPrefs.Save();
        if (string.IsNullOrEmpty(dbUrl) && ScoreSaver.Instance != null) dbUrl = ScoreSaver.Instance.dbUrl;
        if (string.IsNullOrEmpty(uid) || string.IsNullOrEmpty(dbUrl))
        { Debug.LogWarning("광고 횟수는 기기에 저장됨. Firebase 기록은 Login 씬에서 로그인 후 확인하세요."); return; }
        pending.Enqueue(new Entry { uid = uid, token = AuthManager.IdToken, kind = kind, count = n, url = dbUrl });
        if (!sending) StartCoroutine(Flush());
    }
    IEnumerator Flush()
    {
        sending = true;
        while (pending.Count > 0)
        {
            Entry e = pending.Dequeue();
            string url = e.url.TrimEnd('/') + "/adstats/" + e.uid + "/" + e.kind + ".json?auth=" + e.token;
            using (UnityWebRequest req = UnityWebRequest.Put(url, e.count.ToString()))
            {
                req.SetRequestHeader("Content-Type", "application/json");
                yield return req.SendWebRequest();
                Debug.Log(req.result == UnityWebRequest.Result.Success ? "adstats " + e.kind + " = " + e.count : "adstats failed " + req.error);
            }
        }
        sending = false;
    }
}
