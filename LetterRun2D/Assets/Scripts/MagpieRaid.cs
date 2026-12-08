using UnityEngine;

namespace LetterRun2D
{
    // Horizontal flight across open blocks. The second pass returns along the same visible line.
    internal sealed class MagpieRaid
    {
        struct Route
        {
            public Vector2 left, right;
            public Route(float x1, float x2, float y)
            { left = new Vector2(x1, y); right = new Vector2(x2, y); }
        }
        readonly Route[] routes = {
            new Route(-2.4f, 2.5f, -8.9f), new Route(.8f, 6.6f, -6.35f),
            new Route(-6.5f, 2.4f, -.65f), new Route(-6.4f, -1.35f, 6.15f),
            new Route(-6.4f, 6.4f, -2.6f), new Route(-6.4f, 6.4f, 3.6f)
        };
        readonly DeliveryGame game;
        readonly SpriteRenderer warning;
        readonly Transform bird, wing;
        Vector2 from, to, lastPlayer;
        float clock, wait, flight;
        int phase; // 0 resting, 1 telegraphing, 2 diving
        bool returnPass, hit;
        public bool UsesSouthRoad => phase != 0 && Mathf.Abs(from.y + 2.6f) < .01f;
        public bool UsesDuckLane => phase != 0 && Mathf.Abs(from.y + .65f) < .01f;
        public string Warning => phase == 1 ? (returnPass ? "까치가 돌아온다! 경고선 밖으로" : "까치 급강하! 경고선 밖으로") : null;

        public MagpieRaid(DeliveryGame owner)
        {
            game = owner;
            warning = Block(game.transform,"Magpie flight warning", Color.yellow, 65);
            bird = new GameObject("Postal magpie").transform;
            bird.SetParent(game.transform,false);
            Color32 ink = new Color32(34,54,72,255);
            Part("Long tail", -.38f,.01f,.46f,.12f,ink);
            Part("Body",0,0,.48f,.27f,ink);
            Part("White breast",.13f,-.04f,.19f,.16f,new Color32(251,239,209,255));
            Part("Head",.24f,.14f,.25f,.24f,ink);
            Part("Eye",.29f,.17f,.06f,.06f,Color.white);
            Part("Beak",.42f,.12f,.16f,.07f,new Color32(237,173,89,255));
            wing = Part("Blue wing",-.11f,.14f,.3f,.2f,new Color32(64,132,145,255));
            Reset();
        }
        SpriteRenderer Block(Transform parent,string name,Color color,int order)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent,false);
            var art = obj.AddComponent<SpriteRenderer>();
            art.sprite = Resources.Load<Sprite>("Sprites/square"); art.color=color; art.sortingOrder=order;
            return art;
        }
        Transform Part(string name,float x,float y,float w,float h,Color color)
        {
            var part = Block(bird,name,color,180+bird.childCount).transform;
            part.localPosition = new Vector2(x,y); part.localScale = new Vector3(w,h,1);
            return part;
        }
        public void Reset()
        {
            phase=0; wait=12; clock=0; returnPass=false;
            warning.enabled=false; bird.gameObject.SetActive(false);
        }
        void Telegraph()
        {
            phase=1; clock=0; hit=false;
            warning.transform.position=(from+to)*.5f;
            warning.transform.localScale=new Vector3(Mathf.Abs(to.x-from.x),.55f,1);
            warning.enabled=true; bird.gameObject.SetActive(true);
            bird.position=from; bird.localScale=new Vector3(Mathf.Sign(to.x-from.x),1,1);
            game.Audio?.Play(AudioCue.Warning);
        }
        public void Tick(float elapsed,float dt,bool ducksCrossing,bool convoyOnRoad)
        {
            Vector2 player=game.player.transform.position;
            if (phase==0)
            {
                wait-=dt;
                if(wait>0) return;
                float best=2f;
                int index=-1;
                for(int i=0;i<routes.Length;i++)
                {
                    Route r=routes[i];
                    // Reserve road flyovers for the late round.
                    if(i>=4 && elapsed<60) continue;
                    if(i==2 && ducksCrossing) continue;
                    if(i==4 && convoyOnRoad) continue;
                    float x=Mathf.Clamp(player.x,r.left.x,r.right.x);
                    float distance=Vector2.Distance(player,new Vector2(x,r.left.y));
                    if(distance<best){best=distance;index=i;}
                }
                if(index<0)return;
                Route chosen=routes[index];
                bool fromLeft=player.x>(chosen.left.x+chosen.right.x)*.5f;
                from=fromLeft?chosen.left:chosen.right; to=fromLeft?chosen.right:chosen.left;
                returnPass=false;
                Telegraph(); return;
            }
            clock+=dt;
            if(phase==1)
            {
                warning.color=new Color(1,.44f,.17f,.33f+.24f*Mathf.PingPong(clock*3,1));
                if(clock<(returnPass?1f:1.35f))return;
                phase=2; clock=0; lastPlayer=player;
                flight=Vector2.Distance(from,to)/(returnPass?8.5f:7f);
                warning.enabled=false;
            }
            Vector2 previous=bird.position;
            Vector2 current=Vector2.Lerp(from,to,clock/flight);
            bird.position=current;
            wing.localPosition=new Vector2(-.11f,.14f+.11f*Mathf.Sin(clock*24));
            Vector2 a=previous-lastPlayer, delta=(current-player)-a;
            float t=delta.sqrMagnitude>.000001f?Mathf.Clamp01(-Vector2.Dot(a,delta)/delta.sqrMagnitude):0;
            lastPlayer=player;
            if(!hit && (a+delta*t).sqrMagnitude<.42f*.42f)
            {
                hit=true; game.Hit();
                if(!game.IsPlaying)return;
            }
            if(clock<flight)return;
            if(elapsed>=60 && !returnPass)
            {
                Vector2 swap=to; to=from; from=swap; returnPass=true;
                Telegraph(); return;
            }
            bird.gameObject.SetActive(false); phase=0; wait=elapsed>=60?4:7;
        }
    }
}
