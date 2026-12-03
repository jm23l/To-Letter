using UnityEngine;
using UnityEngine.UI;
using TMPro;
namespace LetterRun2D
{
    // Reuses the original scene buttons and their persistent authentication/navigation events.
    public static class PostalFrontEnd
    {
        public static readonly Color Ink=new Color32(35,64,70,255),Paper=new Color32(250,242,219,255),Teal=new Color32(43,111,113,255);
        public static RectTransform Box(Transform p,string n,Vector2 pos,Vector2 size)
        {var r=new GameObject(n,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=pos;r.sizeDelta=size;return r;}
        public static Text Label(Transform p,string value,float y,int size=20)
        {var t=Box(p,"Caption",new Vector2(0,y),new Vector2(370,76)).gameObject.AddComponent<Text>();t.font=Resources.Load<Font>("Fonts/CourierKorean");t.fontSize=size;t.text=value;t.color=Ink;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;}
        public static void Icon(Transform p,string sprite,float x,float y,Vector2 size)
        {var i=Box(p,sprite,new Vector2(x,y),size).gameObject.AddComponent<Image>();i.sprite=Resources.Load<Sprite>("Sprites/"+sprite);i.preserveAspect=true;i.raycastTarget=false;}
        public static RectTransform Card(Transform parent,string name)
        {
            var card=Box(parent,name,Vector2.zero,new Vector2(420,670));card.gameObject.AddComponent<Image>().color=Paper;
            var edge=card.gameObject.AddComponent<Outline>();edge.effectColor=Teal;edge.effectDistance=new Vector2(2,-2);
            for(int j=0;j<2;j++)for(int i=0;i<12;i++)
            {var stripe=Box(card,"Postal border",new Vector2(-192+i*384f/11,(j==0?1:-1)*322),new Vector2(20,5)).gameObject.AddComponent<Image>();stripe.color=i%2==0?Teal:new Color32(207,105,77,255);stripe.raycastTarget=false;}
            card.gameObject.AddComponent<PostalCardFit>();return card;
        }
        public static Button Button(Transform p,string title,float y,UnityEngine.Events.UnityAction action)
        {
            var r=Box(p,title,new Vector2(0,y),new Vector2(324,56));r.gameObject.AddComponent<Image>().color=Teal;
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Image>();b.onClick.AddListener(action);
            var t=Label(r,title,0,20);t.rectTransform.sizeDelta=new Vector2(310,52);t.color=Paper;CourierControlsUI.Style(b,Teal,20);return b;
        }
        static Button Find(string method, Component owner)
        {
            foreach(var b in Object.FindObjectsByType<Button>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if (b.gameObject.scene == owner.gameObject.scene)
                for(int i=0;i<b.onClick.GetPersistentEventCount();i++)if(b.onClick.GetPersistentMethodName(i)==method)return b;
            return null;
        }
        static void Style(Button b,Transform card,string title,float y)
        {
            b.transform.SetParent(card,false);b.gameObject.SetActive(true);
            var r=(RectTransform)b.transform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=new Vector2(0,y);r.sizeDelta=new Vector2(324,56);
            var image=b.GetComponent<Image>();if(image!=null){image.sprite=null;image.color=Teal;}b.targetGraphic=image;CourierControlsUI.Style(b,Teal,22);
            // The scene's TMP font atlas does not cover these Korean button labels.
            foreach (var legacyLabel in b.GetComponentsInChildren<TMP_Text>(true))
                legacyLabel.enabled = false;

            var label = b.GetComponentInChildren<Text>();
            if (label == null)
                label = Label(b.transform, title, 0, 22);

            label.font = Resources.Load<Font>("Fonts/CourierKorean");
            label.text = title;
            label.fontSize = 22;
            label.color = Paper;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            var labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(6, 4);
            labelRect.offsetMax = new Vector2(-6, -4);
        }
        static RectTransform Build(bool lobby)
        {
            var obj=new GameObject("Postal front end",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            obj.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;obj.GetComponent<Canvas>().sortingOrder=20;
            var scaler=obj.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(480,854);scaler.matchWidthOrHeight=.5f;
            var bg=Box(obj.transform,"Background",Vector2.zero,Vector2.zero);bg.anchorMin=Vector2.zero;bg.anchorMax=Vector2.one;bg.offsetMin=bg.offsetMax=Vector2.zero;
            bg.gameObject.AddComponent<Image>().color=lobby?new Color32(34,65,59,255):new Color32(21,43,51,255);
            var card=Card(bg,lobby?"Post office lobby":"Courier registration");
            Label(card,lobby?"우체국 로비":"배달부 등록",274,20).color=Teal;
            Label(card,"레터런",219,43).color=Teal;
            if(lobby)
            {
                card.GetComponent<Image>().color=new Color32(231,215,180,255);
                var board=Box(card,"Village map",new Vector2(0,99),new Vector2(356,158));board.gameObject.AddComponent<Image>().color=new Color32(115,150,119,255);
                var path=Box(board,"Village path",new Vector2(0,-14),new Vector2(330,16));path.gameObject.AddComponent<Image>().color=new Color32(225,207,160,255);
                Icon(board,"post_office",-112,24,new Vector2(90,58));Icon(board,"florist",0,24,new Vector2(90,58));Icon(board,"tree",112,24,new Vector2(57,70));
                for(int i=0;i<3;i++)
                {
                    var label=Label(board,new[]{"우체국","꽃집","공원"}[i],-55,14);label.rectTransform.anchoredPosition=new Vector2(-112+112*i,-55);label.rectTransform.sizeDelta=new Vector2(100,30);
                }
                Label(card,"오늘의 도전 · 90초 배달 액션",-7,18);
            }
            else
            {
                var badge=Box(card,"Courier ID",new Vector2(0,93),new Vector2(224,164));badge.gameObject.AddComponent<Image>().color=new Color32(224,231,212,255);
                Icon(badge,"courier_down",-45,9,new Vector2(60,92));Icon(badge,"letter",52,18,new Vector2(56,40));
                var caption=Label(badge,"신입 배달부",-57,16);caption.rectTransform.sizeDelta=new Vector2(210,28);
                Label(card,"첫 배달을 위한 이름표를 준비합니다.",-12,17);
            }
            return card;
        }
        static void MoveText(TMP_Text t,Transform card,float y)
        {t.transform.SetParent(card,false);t.gameObject.SetActive(true);var r=t.rectTransform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=new Vector2(0,y);r.sizeDelta=new Vector2(370,65);t.fontSize=20;t.color=Ink;t.alignment=TextAlignmentOptions.Center;t.textWrappingMode=TextWrappingModes.Normal;}
        public static void Login(AuthManager auth)
        {
            if (auth.statusText.GetComponentInParent<PostalCardFit>(true) != null) return;
            var button=Find("GuestLogin", auth);if(button==null)return;
            var card=Build(false);Style(button,card,"손님으로 등록하고 입장",-100);MoveText(auth.statusText,card,-177);auth.statusText.text="배달부님, 환영합니다.";
            Label(card,"손님 로그인으로 배달 기록을 이어갑니다.",-270,14);
        }
        public static void Menu(MenuUI menu)
        {
            if (menu.uidText.GetComponentInParent<PostalCardFit>(true) != null) return;
            var start=Find("StartGame", menu);var logout=Find("Logout", menu);if(start==null||logout==null)return;
            var card=Build(true);MoveText(menu.uidText,card,-59);Style(start,card,"배달 가방 챙기고 출발",-125);Style(logout,card,"로그아웃",-200);
            ((RectTransform)logout.transform).sizeDelta=new Vector2(180,42);logout.GetComponent<Image>().color=new Color32(117,103,82,255);
            Label(card,"연속 배달 콤보 · 속달 보너스 · 최고 점수 도전",-275,14);
        }
    }
}
