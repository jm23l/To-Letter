using UnityEngine;
using UnityEngine.UI;
namespace LetterRun2D
{
    // Preserve the script GUID and public bridge used by existing scenes.
    [DefaultExecutionOrder(200)]
    public sealed class CampaignRun : MonoBehaviour
    {
        public static bool LaunchFromLobby;
        public bool IsAdventure => false;
        public int TotalScore { get; private set; }
        public string ResultSummary { get; private set; }
        DeliveryGame game;
        Text mission, prompt, dashText;
        Button dash;
        int combo, bestCombo, expressWins, eventIndex;
        float comboLeft, elapsed, expressLeft;
        float[] respawn;
        LetterItem express;
        bool expressInBag;
        TextMesh marker;
        readonly float[] eventTimes = { 25, 55 };
        public void Initialize(DeliveryGame owner)
        {
            game=owner;game.Variation.randomizeRounds=false;game.Tutorial.Cancel();
            var layout=game.GetComponent<MobileControlsLayout>();if(layout!=null)layout.enabled=false;
            var slow=game.timerLabel.transform.parent.Find("Slow status");if(slow!=null)slow.gameObject.SetActive(false);
            game.energyFill.transform.parent.gameObject.SetActive(false);game.holdButton.enabled=false;
            dash=game.holdButton.GetComponent<Button>();if(dash==null)dash=game.holdButton.gameObject.AddComponent<Button>();
            dash.targetGraphic=game.holdButton.GetComponent<Image>();dash.onClick.AddListener(game.player.Dash);
            dashText=game.holdButton.GetComponentInChildren<Text>(true);
            game.collectButton.GetComponentInChildren<Text>(true).text="편지 줍기\nE";
            mission=PostalFrontEnd.Label(game.controlsPanel.transform,"",180,15);
            mission.rectTransform.anchorMin=mission.rectTransform.anchorMax=new Vector2(.5f,0);mission.rectTransform.sizeDelta=new Vector2(452,38);mission.color=Color.white;
            prompt=PostalFrontEnd.Label(game.controlsPanel.transform,"",145,13);
            prompt.rectTransform.anchorMin=prompt.rectTransform.anchorMax=new Vector2(.5f,0);prompt.rectTransform.sizeDelta=new Vector2(452,30);prompt.color=new Color32(255,220,155,255);
            AdventureTown.Build(game);game.gameObject.AddComponent<TownActionExtras>().Initialize(game);game.gameObject.AddComponent<TownMusic>();
            var obj=new GameObject("Express marker");obj.transform.SetParent(game.transform,false);
            marker=obj.AddComponent<TextMesh>();marker.font=Resources.Load<Font>("Fonts/CourierKorean");marker.fontSize=42;marker.characterSize=.06f;marker.anchor=TextAnchor.MiddleCenter;marker.color=Color.yellow;marker.text="속달 ▼";
            obj.GetComponent<MeshRenderer>().sharedMaterial=marker.font.material;obj.GetComponent<MeshRenderer>().sortingOrder=260;obj.SetActive(false);
            foreach(var t in game.menuPanel.GetComponentsInChildren<Text>(true))
            {
                if(t.name=="Description")t.text="편지를 모아 차를 피해 배달하세요.\n넓은 마을에서 벌어지는 90초 배달 액션!";
                if(t.name=="Rules")t.text="가방 3개 · 가까운 우체통에 자동 배달\n12초 안에 연속 배달하면 최대 4배";
                if(t.name=="Instructions"){t.gameObject.SetActive(true);t.text="이동: 스틱 / WASD / 방향키\n줍기: 오른쪽 버튼 / E · 대시: Space\n3개 묶음 +50점 · 속달 성공 +200점\n초록 편지: 가속 / 파랑 편지: 보호";}
            }
            game.startButton.GetComponentInChildren<Text>(true).text="90초 배달 시작";
            game.retryButton.GetComponentInChildren<Text>(true).text="다시 도전";
            respawn=new float[game.letters.Length];game.showGameplayHints=false;
        }
        public void PrepareRound()
        {
            ClearExpress();TotalScore=combo=bestCombo=expressWins=eventIndex=0;elapsed=comboLeft=0;
            System.Array.Clear(respawn,0,respawn.Length);
            game.timeLimit=90;game.targetDeliveries=int.MaxValue;game.carryCapacity=3;game.collisionPenalty=2;game.stunDuration=.45f;
            game.player.moveSpeed=3.2f;ResultSummary="";
        }
        public void SetupStage()
        {
            Vector2[] points={new Vector2(-2,-10),new Vector2(2,-10),new Vector2(-5,-8),new Vector2(-8,-10),new Vector2(-5,-5),new Vector2(2,-6),new Vector2(6,-6),new Vector2(8,-5),new Vector2(6,0),new Vector2(8,2),new Vector2(4,2),new Vector2(-6,2),new Vector2(-3,8),new Vector2(2,9),new Vector2(7,8)};
            for(int i=0;i<game.letters.Length;i++){var l=game.letters[i];l.destination=0;l.transform.position=points[i%points.Length];l.ResetLetter();}
            foreach(var h in game.GetComponentsInChildren<TimedHazard>(true))h.gameObject.SetActive(false);
            game.Conveyor.gameObject.SetActive(false);
            game.GetComponent<TownActionExtras>().ResetRound();
            game.Bicycle.laneHeights=new[]{2f,-8f,10f};game.Bicycle.minimumInterval=9;game.Bicycle.maximumInterval=13;game.Bicycle.ResetPass();
            for(int i=0;i<game.obstacles.Length;i++){var c=game.obstacles[i];c.rushEnabled=i==0;c.stopAndGoEnabled=i!=0;c.ResetObstacle(1);}
            Physics2D.SyncTransforms();
        }
        void Update()
        {
            if(game==null||!game.IsPlaying)return;
            float dt=Time.unscaledDeltaTime;elapsed+=dt;comboLeft=Mathf.Max(0,comboLeft-dt);if(comboLeft<=0)combo=0;
            for(int i=0;i<game.letters.Length;i++)
            {
                var l=game.letters[i];if(!l.Collected)continue;
                respawn[i]+=dt;
                // A carried express letter cannot duplicate itself before resolution.
                if(respawn[i]>=7 && l!=express && Vector2.Distance(game.player.transform.position,l.transform.position)>1){l.ResetLetter();respawn[i]=0;}
            }
            if(express!=null)
            {
                expressLeft-=dt;
                if(expressLeft<=0){game.Feedback.Popup("속달 종료 · 일반 편지로 배달 가능",game.player.transform.position+Vector3.up,Color.white);ClearExpress();}
            }
            if(eventIndex<eventTimes.Length && elapsed>=eventTimes[eventIndex]){eventIndex++;StartExpress();}
        }
        void StartExpress()
        {
            float best=float.MaxValue;
            foreach(var l in game.letters)
            {
                float d=Vector2.Distance(l.transform.position,game.player.transform.position);
                if(!l.Collected && l.kind==LetterKind.Normal && d<best){express=l;best=d;}
            }
            if(express!=null){expressLeft=15;expressInBag=false;express.GetComponent<SpriteRenderer>().color=new Color32(255,205,80,255);game.Audio?.Play(AudioCue.Start);}
        }
        void ClearExpress()
        {
            if(express!=null)express.GetComponent<SpriteRenderer>().color=Color.white;
            express=null;expressInBag=false;expressLeft=0;if(marker!=null)marker.gameObject.SetActive(false);
        }
        public void OnCollected(LetterItem letter)
        {
            int i=System.Array.IndexOf(game.letters,letter);if(i>=0)respawn[i]=0;
            if(letter==express)expressInBag=true;
        }
        public void OnDelivery(int amount)
        {
            combo=comboLeft>0?Mathf.Min(4,combo+1):1;comboLeft=12;bestCombo=Mathf.Max(bestCombo,combo);
            int gain=amount*100*combo+(amount==3?50:0);
            if(expressInBag && expressLeft>0){gain+=200;expressWins++;ClearExpress();}
            TotalScore+=gain;
            game.Feedback.Popup($"+{gain}점 · {combo}배"+(amount==3?" · 묶음 보너스!":""),game.player.transform.position+Vector3.up,new Color32(255,219,130,255));
        }
        public void OnHit(){combo=0;comboLeft=0;}
        public void OnMenu(){ClearExpress();}
        public void TryInteract(){} // Compatibility with old scene scripts.
        public bool CompleteStage(bool won)
        {
            ResultSummary=$"90초 배달 종료!\n배달 {game.Delivered}통 · 최고 콤보 {bestCombo}배\n속달 성공 {expressWins}회";
            ClearExpress();return false;
        }
        void LateUpdate()
        {
            if(game==null)return;
            game.deliveryLabel.text=$"점수 {TotalScore} · 배달 {game.Delivered}통";game.deliveryLabel.fontSize=15;
            mission.text=combo>0?$"연속 배달 {combo}배 · {comboLeft:0.0}초 안에 다음 배달":"가까운 우체통으로 배달 · 3개 묶음 +50점";
            prompt.text=express!=null?$"속달 {Mathf.CeilToInt(expressLeft)}초! "+(expressInBag?"가까운 우체통으로! +200점":"노란 편지를 주워 배달하면 +200점"):game.GetComponent<TownActionExtras>().NavigationText();
            bool ready=game.player.DashCooldown<=0;dashText.text=ready?"대시\nSpace":$"대시\n{game.player.DashCooldown:0.0}초";dash.interactable=game.IsPlaying&&ready&&!game.player.IsStunned;
            marker.gameObject.SetActive(game.IsPlaying&&express!=null&&!expressInBag);
            if(express!=null)marker.transform.position=express.transform.position+Vector3.up*.65f;
        }
    }
}
