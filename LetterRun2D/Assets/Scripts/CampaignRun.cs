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
        public const int DeliveryQuota = 24;
        public int TotalScore { get; private set; }
        public string ResultSummary { get; private set; }
        DeliveryGame game;
        TownEscapades escapades;
        DispatchRush dispatch;
        MagpieRaid magpie;
        RushHour rushHour;
        DeliveryCoach coach;
        Text mission, prompt, dashText;
        Button dash;
        RectTransform orderCard;
        Image orderStripe;
        Text orderTitle;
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
            dashText = PostalFrontEnd.Label(game.controlsPanel.transform, "", 0, 15);
            dashText.color = PostalFrontEnd.Paper;
            dashText.rectTransform.anchorMin = dashText.rectTransform.anchorMax = new Vector2(1, 0);
            dashText.rectTransform.anchoredPosition = new Vector2(-181, 26);
            dashText.rectTransform.sizeDelta = new Vector2(78, 24);
            BuildOrderCard();
            AdventureTown.Build(game);
            if (game.obstacles.Length > 1) rushHour = new RushHour(game, game.obstacles[1]);
            dispatch = new DispatchRush(game);magpie = new MagpieRaid(game);escapades=new TownEscapades(game);game.gameObject.AddComponent<TownActionExtras>().Initialize(game);game.gameObject.AddComponent<TownMusic>();
            var obj=new GameObject("Express marker");obj.transform.SetParent(game.transform,false);
            marker=obj.AddComponent<TextMesh>();marker.font=Resources.Load<Font>("Fonts/CourierKorean");marker.fontSize=42;marker.characterSize=.06f;marker.anchor=TextAnchor.MiddleCenter;marker.color=Color.yellow;marker.text="속달 ▼";
            obj.GetComponent<MeshRenderer>().sharedMaterial=marker.font.material;obj.GetComponent<MeshRenderer>().sortingOrder=260;obj.SetActive(false);
            foreach(var t in game.menuPanel.GetComponentsInChildren<Text>(true))
            {
                if(t.name=="Description")t.text="90초 안에 편지 24통을 배달하세요.\n충돌하면 3초 감소 · 시작 60초 후에는 5초 감소";
                if(t.name=="Rules")t.text="가방 3개 · 가까운 우체통에 자동 배달\n8초 안에 연속 배달하면 최대 4배";
                if(t.name=="Instructions"){t.gameObject.SetActive(true);t.text="이동: 스틱 / WASD / 방향키\n줍기: 오른쪽 버튼 / E · 대시: Space\n차·자전거·순찰견·오리·카트는 피하세요\n가속 편지: 이동 속도 증가 / 보호 편지: 충돌 방어";}
            }
            game.startButton.GetComponentInChildren<Text>(true).text="90초 배달 시작";
            game.retryButton.GetComponentInChildren<Text>(true).text="다시 도전";
            respawn=new float[game.letters.Length];game.showGameplayHints=false;
            CourierControlsUI.Apply(game);
            coach = new DeliveryCoach(game);
        }
        void BuildOrderCard()
        {
            orderCard = PostalFrontEnd.Box(game.controlsPanel.transform, "Delivery orders", Vector2.zero, Vector2.zero);
            orderCard.anchorMin = orderCard.anchorMax = orderCard.pivot = Vector2.up;
            var paper = orderCard.gameObject.AddComponent<Image>();
            paper.color = new Color32(23, 47, 54, 245);
            paper.raycastTarget = false;
            var edge = orderCard.gameObject.AddComponent<Shadow>();
            edge.effectColor = new Color32(10, 28, 32, 140);
            edge.effectDistance = new Vector2(2, -3);
            var rail = PostalFrontEnd.Box(orderCard, "Priority stripe", Vector2.zero, Vector2.zero);
            rail.anchorMin = Vector2.zero; rail.anchorMax = Vector2.up;
            rail.offsetMin = Vector2.zero; rail.offsetMax = new Vector2(5, 0);
            orderStripe = rail.gameObject.AddComponent<Image>();
            orderStripe.raycastTarget = false;
            orderTitle = OrderLine(14);
            mission = OrderLine(20);
            prompt = OrderLine(16);
            var band = game.controlsPanel.transform.Find("Bottom band") as RectTransform;
            if (band != null)
            {
                band.sizeDelta = new Vector2(band.sizeDelta.x, 146);
                band.anchoredPosition = new Vector2(band.anchoredPosition.x, 73);
            }
        }

        Text OrderLine(int size)
        {
            var label = PostalFrontEnd.Label(orderCard, "", 0, size);
            label.alignment = TextAnchor.MiddleLeft;
            label.color = PostalFrontEnd.Paper;
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = Vector2.up;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        static float LayoutLine(Text label, float width, float top)
        {
            var rect = label.rectTransform;
            rect.anchoredPosition = new Vector2(13, -top);
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            float height = Mathf.Ceil(label.preferredHeight);
            rect.sizeDelta = new Vector2(width, height);
            return top + height;
        }

        void LayoutOrderCard(bool priority, bool urgent, bool roadAlert)
        {
            orderCard.gameObject.SetActive(game.IsPlaying);
            if (!game.IsPlaying) return;
            var controls = (RectTransform)game.controlsPanel.transform;
            var hud = (RectTransform)game.timerLabel.transform.parent;
            var hudBottom = controls.InverseTransformPoint(hud.TransformPoint(new Vector3(0, hud.rect.yMin)));
            orderCard.anchoredPosition = new Vector2(12, hudBottom.y - controls.rect.yMax - 6);
            float width = Mathf.Min(310, controls.rect.width * .74f);
            bool learning = game.Delivered == 0;
            orderTitle.text = roadAlert ? "남쪽 도로 경보" : learning ? "첫 배달" : priority ? "특급 접수" : express != null ? "속달 접수" : "배달 지시";
            Color accent = roadAlert || (!learning && urgent) ? new Color32(255, 153, 118, 255) :
                priority || express != null ? new Color32(255, 210, 120, 255) : new Color32(130, 221, 208, 255);
            orderStripe.color = orderTitle.color = accent;
            float inner = width - 24;
            float y = LayoutLine(orderTitle, inner, 5);
            y = LayoutLine(mission, inner, y + 1);
            y = LayoutLine(prompt, inner, y + 2);
            orderCard.sizeDelta = new Vector2(width, y + 7);
        }

        public void PrepareRound()
        {
            rushHour?.Reset();magpie.Reset();dispatch.Reset();escapades.Reset();ClearExpress();TotalScore=combo=bestCombo=expressWins=eventIndex=0;elapsed=comboLeft=0;
            System.Array.Clear(respawn,0,respawn.Length);
            game.timeLimit=90;game.targetDeliveries=int.MaxValue;game.carryCapacity=3;game.collisionPenalty=3;game.stunDuration=.45f;
            game.player.moveSpeed=3.2f;ResultSummary="";
        }
        public void SetupStage()
        {
            Vector2[] points={new Vector2(-2f,-8.8f),new Vector2(2f,-8f),new Vector2(-5.8f,-7.2f),new Vector2(-6.6f,-5.2f),new Vector2(-1.7f,-4.2f),new Vector2(1.8f,-6.5f),new Vector2(5.8f,-6.8f),new Vector2(6.7f,-4.4f),new Vector2(3f,-1.3f),new Vector2(5.8f,-1.4f),new Vector2(2f,-0.7f),new Vector2(-5.8f,-0.6f),new Vector2(-4f,6.1f),new Vector2(1.7f,5.9f),new Vector2(6.4f,7.4f)};
            for(int i=0;i<game.letters.Length;i++){var l=game.letters[i];l.destination=0;l.transform.position=points[i%points.Length];l.ResetLetter();}
            foreach(var h in game.GetComponentsInChildren<TimedHazard>(true))h.gameObject.SetActive(false);
            game.Conveyor.gameObject.SetActive(false);
            game.GetComponent<TownActionExtras>().ResetRound();
            // Cycle traffic stays off the three delivery stops and the starter block.
            var bike = game.Bicycle;
            bike.laneHeights = new[] { -1.58f, 5.82f };
            bike.minimumInterval = 8;
            bike.maximumInterval = 11;
            bike.speed = 6;
            bike.warningDuration = 1.5f;
            bike.ResetPass();

            for (int i = 0; i < game.obstacles.Length; i++)
            {
                var car = game.obstacles[i];
                bool northRoad = i == 0;
                car.rushEnabled = northRoad;
                car.stopAndGoEnabled = !northRoad;
                car.moveSpeed = northRoad ? 1.5f : 1.15f;
                car.normalSpeedMultiplier = 2;
                car.stopDuration = 1.6f;
                car.departureWarningDuration = 1;
                car.cruiseDuration = 5;
                car.warningDuration = 1.4f;
                car.rushDuration = 1.5f;
                car.rushMultiplier = 1.7f;
                car.ResetObstacle(1);
            }
            Physics2D.SyncTransforms();
        }
        void Update()
        {
            if(game==null||!game.IsPlaying)return;
            float dt=Time.unscaledDeltaTime;elapsed+=dt;comboLeft=Mathf.Max(0,comboLeft-dt);if(comboLeft<=0)combo=0;
            game.collisionPenalty = elapsed >= 60 ? 5 : 3;
            for(int i=0;i<game.letters.Length;i++)
            {
                var l=game.letters[i];if(!l.Collected)continue;
                respawn[i]+=dt;
                // A carried express letter cannot duplicate itself before resolution.
                if(respawn[i]>=7 && l!=express && Vector2.Distance(game.player.transform.position,l.transform.position)>1){l.ResetLetter();respawn[i]=0;}
            }
            rushHour?.Tick(elapsed, dt, magpie.UsesSouthRoad);
            if (!game.IsPlaying) return;
            magpie.Tick(elapsed, dt, escapades.DucksCrossing, rushHour?.Active ?? false);
            if (!game.IsPlaying) return;
            dispatch.Tick(elapsed, dt);
            if (!game.IsPlaying) return;
            escapades.Tick(dt,express,magpie.UsesDuckLane);
            if(!game.IsPlaying)return;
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
                if(!l.Collected && !escapades.IsCarrying(l) && l.kind==LetterKind.Normal && d<best){express=l;best=d;}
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
            if(escapades.Recover(letter))
            {
                TotalScore+=100;
                game.Feedback.Popup("도둑 청소기 검거! +100점",game.player.transform.position+Vector3.up,Color.yellow);
            }
        }
        public void OnDelivery(int amount, Vector3 mailboxPosition)
        {
            combo=comboLeft>0?Mathf.Min(4,combo+1):1;comboLeft=8;bestCombo=Mathf.Max(bestCombo,combo);
            int gain=amount*100*combo+(amount==3?50:0);
            if(expressInBag && expressLeft>0){gain+=200;expressWins++;ClearExpress();}
            int bonus = dispatch.Deliver(mailboxPosition, elapsed);
            gain += bonus;
            TotalScore+=gain;
            game.Feedback.Popup($"+{gain}점 · {combo}배"+(bonus > 0 ? $" · 특급 +{bonus}" : "")+(amount==3?" · 묶음 보너스!":""),game.player.transform.position+Vector3.up,new Color32(255,219,130,255));
        }
        public void OnHit(){combo=0;comboLeft=0;}
        public void OnMenu(){rushHour?.Reset();magpie?.Reset();dispatch?.Reset();escapades?.Reset();ClearExpress();}
        public void TryInteract(){} // Compatibility with old scene scripts.
        public bool CompleteStage(bool won)
        {
            ResultSummary=$"{(won ? "목표 달성!" : "목표 미달")}\n배달 {game.Delivered}통 · 최고 콤보 {bestCombo}배\n속달 {expressWins}회 · 특급 접수 {dispatch.Wins}회";
            rushHour?.Reset();magpie.Reset();dispatch.Reset();escapades.Reset();ClearExpress();return false;
        }
        void LateUpdate()
        {
            if(game==null)return;
            game.deliveryLabel.text=$"점수 {TotalScore} · 배달 {game.Delivered}/{DeliveryQuota}통";game.deliveryLabel.fontSize=15;
            mission.text=combo>0?$"연속 배달 {combo}배 · {comboLeft:0.0}초 안에 다음 배달":"우체통에 배달 · 3통 묶음 +50점";
            if(escapades.Hint!=null && express!=null)mission.text=escapades.Hint;
            prompt.text=express!=null?$"속달 {Mathf.CeilToInt(expressLeft)}초! "+(expressInBag?"우체통으로 +200점":"노란 편지 배달 +200점"):(escapades.Hint ?? game.GetComponent<TownActionExtras>().NavigationText());
            string dispatchHint = dispatch.Hint(elapsed);
            if (dispatchHint != null) mission.text = dispatchHint;
            bool ready=game.player.DashCooldown<=0;dashText.text = ready ? "대시" : $"{game.player.DashCooldown:0.0}초";dash.interactable=game.IsPlaying&&ready&&!game.player.IsStunned;
            marker.gameObject.SetActive(game.IsPlaying&&express!=null&&!expressInBag);
            if(express!=null)marker.transform.position=express.transform.position+Vector3.up*.65f;
            coach.Draw(mission, prompt);
            if (magpie.Warning != null && game.IsPlaying) prompt.text = magpie.Warning;
            bool roadAlert = rushHour?.Active ?? false;
            if (roadAlert) prompt.text = rushHour.Hint;
            LayoutOrderCard(dispatchHint != null, dispatch.SecondsLeft(elapsed) <= 5 || (express != null && expressLeft <= 5), roadAlert);
        }
    }
}
