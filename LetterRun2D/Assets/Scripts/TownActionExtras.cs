using UnityEngine;
namespace LetterRun2D
{
    // Gameplay-clock objects: pause, results and ads freeze every hazard and item timer.
    public sealed class TownActionExtras : MonoBehaviour
    {
        DeliveryGame game;
        public float MagnetRemaining { get; private set; }
        public float GroundFactor { get; private set; }=1;
        readonly Vector2[] puddles={new Vector2(-6.6f,-4.1f),new Vector2(4.85f,6.5f),new Vector2(-3.1f,-0.6f)};
        readonly Vector2[] items={new Vector2(-1.5f,-7.6f),new Vector2(5.8f,0.4f),new Vector2(-3f,5.4f),new Vector2(2.5f,-5.9f),new Vector2(-5.8f,-1.5f),new Vector2(3f,6.8f)};
        GameObject[] pickups=new GameObject[6];
        Transform[] dogs=new Transform[2];
        readonly Vector2[] dogCenters={new Vector2(3.9f,-6.8f),new Vector2(-3.8f,6.65f)};
        Mailbox[] boxes;
        float elapsed,autoPickup;
        int stamps;
        public void Initialize(DeliveryGame owner)
        {
            game=owner;boxes=game.GetComponentsInChildren<Mailbox>();
            foreach(var p in puddles)
            {
                Draw("Puddle","circle",p,new Vector2(1.5f,.8f),new Color32(91,154,174,255),-12);
                Label(transform,p+Vector2.up*.65f,"웅덩이 · 감속",Color.white);
            }
            for(int i=0;i<items.Length;i++)
            {
                bool magnet=i<3;
                var r=Draw(magnet?"Letter magnet":"Time stamp",magnet?"letter_magnet":"letter_clock",items[i],Vector2.one*.9f,Color.white,110);
                pickups[i]=r.gameObject;Label(r.transform,Vector2.up*.65f,magnet?"자석 · 자동 줍기 5초":"우표 · 시간 +5초",Color.white,true);
            }
            for(int i=0;i<dogs.Length;i++)
            {
                var d=new GameObject("Patrolling dog");d.transform.SetParent(transform,false);dogs[i]=d.transform;
                DogPart(d.transform,new Vector2(0,0),new Vector2(.65f,.3f),new Color32(181,126,73,255));
                DogPart(d.transform,new Vector2(.25f,.18f),new Vector2(.3f,.3f),new Color32(217,169,112,255));
                DogPart(d.transform,new Vector2(.18f,.34f),new Vector2(.13f,.2f),new Color32(113,77,51,255));
                DogPart(d.transform,new Vector2(.41f,.15f),new Vector2(.14f,.1f),new Color32(53,53,49,255));
                DogPart(d.transform,new Vector2(-.38f,.15f),new Vector2(.2f,.1f),new Color32(181,126,73,255));
                foreach(float x in new[]{-.2f,.2f})DogPart(d.transform,new Vector2(x,-.22f),new Vector2(.12f,.23f),new Color32(113,77,51,255));
            }
            ResetRound();
        }
        SpriteRenderer Draw(string name,string sprite,Vector2 p,Vector2 size,Color color,int order)
        {
            var o=new GameObject(name);o.transform.SetParent(transform,false);o.transform.position=p;o.transform.localScale=size;
            var r=o.AddComponent<SpriteRenderer>();r.sprite=Resources.Load<Sprite>("Sprites/"+sprite);r.color=color;r.sortingOrder=order;return r;
        }
        void DogPart(Transform parent,Vector2 p,Vector2 size,Color color)
        {
            var r=Draw("Dog pixel","square",Vector2.zero,size,color,105);r.transform.SetParent(parent,false);r.transform.localPosition=p;
        }
        void Label(Transform parent,Vector2 p,string text,Color color,bool local=false)
        {
            var o=new GameObject("Item label");o.transform.SetParent(parent,false);
            if(local)o.transform.localPosition=p;else o.transform.position=p;
            var t=o.AddComponent<TextMesh>();t.font=Resources.Load<Font>("Fonts/CourierKorean");t.fontSize=38;t.characterSize=.045f;t.anchor=TextAnchor.MiddleCenter;t.text=text;t.color=color;
            var r=o.GetComponent<MeshRenderer>();r.sharedMaterial=t.font.material;r.sortingOrder=260;
        }
        public void ResetRound()
        {
            elapsed=autoPickup=MagnetRemaining=0;stamps=0;GroundFactor=1;
            foreach(var p in pickups)if(p!=null)p.SetActive(true);
            for(int i=0;i<dogs.Length;i++)if(dogs[i]!=null)dogs[i].position=dogCenters[i];
        }
        void Update()
        {
            if(game==null||!game.IsPlaying)return;
            float dt=Time.unscaledDeltaTime;elapsed+=dt;MagnetRemaining=Mathf.Max(0,MagnetRemaining-dt);
            Vector2 player=game.player.transform.position;GroundFactor=1;
            foreach(var p in puddles){Vector2 delta=player-p;if(delta.x*delta.x/(.9f*.9f)+delta.y*delta.y/(.55f*.55f)<1)GroundFactor=.55f;}
            for(int i=0;i<dogs.Length;i++)
            {
                float phase=elapsed*(i==0 ? .95f : 1.3f);
                dogs[i].position=dogCenters[i]+Vector2.right*(Mathf.Sin(phase)*1.15f);
                dogs[i].localScale=new Vector3(Mathf.Cos(phase)>=0?1:-1,1,1);
                if(Vector2.Distance(player,dogs[i].position)<.55f)game.Hit();
            }
            // A collision can end the round during this Update.
            if(!game.IsPlaying)return;
            for(int i=0;i<pickups.Length;i++)
            {
                if(!pickups[i].activeSelf||Vector2.Distance(player,items[i])>.7f)continue;
                pickups[i].SetActive(false);
                if(i<3){MagnetRemaining=5;game.Feedback.Popup("자석 5초!",player+Vector2.up,Color.cyan);}
                else if(stamps<3){stamps++;game.AddTime(5);game.Feedback.Popup("시간 +5초",player+Vector2.up,Color.cyan);}
                game.Audio?.Play(AudioCue.Speed);
            }
            autoPickup-=dt;
            if(MagnetRemaining>0&&autoPickup<=0&&game.player.Carried<game.carryCapacity&&!game.player.IsStunned){autoPickup=.18f;game.player.Collect();}
        }
        public string NavigationText()
        {
            Mailbox nearest=null;float best=float.MaxValue;
            foreach(var box in boxes){float d=Vector2.Distance(game.player.transform.position,box.transform.position);if(d<best){best=d;nearest=box;}}
            string arrow="";
            if(nearest!=null){Vector2 d=nearest.transform.position-game.player.transform.position;arrow=Mathf.Abs(d.x)>Mathf.Abs(d.y)?(d.x>0?"→":"←"):(d.y>0?"↑":"↓");}
            return (MagnetRemaining>0?$"자석 {MagnetRemaining:0.0}초 · ":GroundFactor<1?"웅덩이 감속 · ":"")+$"우체통 {arrow} {best:0}m · 시간 우표 {stamps}/3";
        }
    }
}
