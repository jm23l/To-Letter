using UnityEngine;
using UnityEngine.UI;
namespace LetterRun2D
{
    public sealed class TownMusic:MonoBehaviour
    {
        AudioSource music;
        DeliveryGame game;
        Text label;
        bool muted,started;
        void Start()
        {
            game=GetComponent<DeliveryGame>();music=gameObject.AddComponent<AudioSource>();
            music.clip=Resources.Load<AudioClip>("Audio/town_walk");music.loop=true;music.playOnAwake=false;music.spatialBlend=0;music.volume=0;
            muted=PlayerPrefs.GetInt("letterrun_music_off",0)==1;
            var parent=game.resumeButton.transform.parent;
            foreach(var t in parent.GetComponentsInChildren<Text>(true))if(t.text.Contains("잠깐 쉬어"))t.gameObject.SetActive(false);
            var button=PostalFrontEnd.Button(parent,"",-114,Toggle);((RectTransform)button.transform).sizeDelta=new Vector2(280,42);
            CourierControlsUI.Style(button,new Color32(116,103,83,255),17);
            label=button.GetComponentInChildren<Text>();label.rectTransform.offsetMin=new Vector2(5,1);label.rectTransform.offsetMax=new Vector2(-5,-1);label.fontSize=17;RefreshLabel();
        }
        void Toggle(){muted=!muted;PlayerPrefs.SetInt("letterrun_music_off",muted?1:0);PlayerPrefs.Save();RefreshLabel();}
        void RefreshLabel(){label.text=muted?"배경음악: 꺼짐 · 켜기":"배경음악: 켜짐 · 끄기";}
        void Update()
        {
            if(music==null||game==null)return;
            if(!started && (game.State==RoundState.Playing||game.State==RoundState.Upgrade))
            {started=true;if(music.clip!=null)music.Play();}
            bool ad=DummyAds.Instance!=null&&DummyAds.Instance.IsShowing;
            float target=muted||ad?0:game.State==RoundState.Paused?.035f:game.State==RoundState.Upgrade?.11f:.19f;
            music.volume=Mathf.MoveTowards(music.volume,target,Time.unscaledDeltaTime*.3f);
        }
    }
}
