using UnityEngine;
using UnityEngine.UI;
namespace LetterRun2D
{
    public static class CourierControlsUI
    {
        static readonly Color Teal=new Color32(43,111,113,255), Paper=new Color32(250,242,219,255), Ink=new Color32(35,64,70,255), Coral=new Color32(207,105,77,255);
        static void Box(RectTransform r,Vector2 anchor,Vector2 position,Vector2 size)
        {r.anchorMin=r.anchorMax=anchor;r.pivot=Vector2.one*.5f;r.anchoredPosition=position;r.sizeDelta=size;}
        public static void Style(Button b,Color fill,int font=18)
        {
            var image=b.GetComponent<Image>();if(image==null)return;
            image.sprite=null;image.color=fill;b.targetGraphic=image;
            var edge=b.GetComponent<Outline>();if(edge==null)edge=b.gameObject.AddComponent<Outline>();edge.effectColor=Ink;edge.effectDistance=new Vector2(2,-2);
            var c=b.colors;c.normalColor=Color.white;c.highlightedColor=new Color(1,.96f,.86f);c.pressedColor=new Color(.72f,.8f,.8f);c.disabledColor=new Color(.55f,.6f,.6f,.65f);c.fadeDuration=.08f;b.colors=c;
            b.transition=Selectable.Transition.ColorTint;var navigation=b.navigation;navigation.mode=Navigation.Mode.None;b.navigation=navigation;
            var t=b.GetComponentInChildren<Text>(true);if(t!=null){t.fontSize=font;t.color=Paper;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;t.rectTransform.anchorMin=Vector2.zero;t.rectTransform.anchorMax=Vector2.one;t.rectTransform.offsetMin=new Vector2(6,4);t.rectTransform.offsetMax=new Vector2(-6,-4);}
        }
        static void RoundButton(Button button, string spriteName, Vector2 anchor, Vector2 center, float diameter)
        {
            Style(button, Color.white);
            var image = button.GetComponent<Image>();
            image.type = Image.Type.Simple;
            image.sprite = Resources.Load<Sprite>("Sprites/" + spriteName);
            button.GetComponent<Outline>().enabled = false;
            Box((RectTransform)button.transform, anchor, center, Vector2.one * diameter);

            foreach (var label in button.GetComponentsInChildren<Text>(true))
                label.enabled = false;
        }

        public static void Apply(DeliveryGame game)
        {
            // Same safe-area canvas as the HUD. Keep both thumb zones below the map.
            Box((RectTransform)game.stick.transform,Vector2.zero,new Vector2(84,80),new Vector2(120,120));
            game.stick.GetComponent<Image>().color=new Color32(52,85,87,255);
            game.stick.handle.GetComponent<Image>().color=Paper;
            RoundButton(game.collectButton, "control_collect", new Vector2(1, 0), new Vector2(-72, 80), 100);
            RoundButton(game.holdButton.GetComponent<Button>(), "control_dash", new Vector2(1, 0), new Vector2(-181, 80), 78);
            var pickupLabel = PostalFrontEnd.Label(game.controlsPanel.transform, "편지 줍기", 0, 15);
            pickupLabel.color = Paper;
            Box(pickupLabel.rectTransform, new Vector2(1, 0), new Vector2(-72, 18), new Vector2(104, 24));
            var move=game.controlsPanel.transform.Find("Move label");if(move!=null){Box((RectTransform)move,Vector2.zero,new Vector2(84,14),new Vector2(130,24));move.GetComponent<Text>().text="이동";move.GetComponent<Text>().color=Paper;}
            RoundButton(game.pauseButton, "control_pause", Vector2.one * .5f, new Vector2(169, 12), 52);
            Box(game.timerLabel.rectTransform,Vector2.one*.5f,new Vector2(-151,13),new Vector2(120,42));
            Box(game.bagLabel.rectTransform,Vector2.one*.5f,new Vector2(-11,13),new Vector2(144,42));game.bagLabel.fontSize=22;
            Box(game.deliveryLabel.rectTransform,Vector2.one*.5f,new Vector2(-48,-24),new Vector2(330,26));
            Style(game.retryButton,Teal,20);Style(game.menuButton,new Color32(116,103,83,255),18);
            game.menuButton.GetComponentInChildren<Text>(true).text="우체국 로비";
            var reward=game.resultPanel.transform.GetComponentsInChildren<Button>(true);
            foreach(var b in reward)if(b.name=="DoubleButton")Style(b,Coral,19);
            Style(game.resumeButton,Teal,21);
        }
    }
}
