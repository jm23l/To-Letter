using UnityEngine;

namespace LetterRun2D
{
    internal sealed class RushHour
    {
        const float RoadY = -2.6f;
        const float Edge = 8.3f;
        const float WarningTime = 1.8f;
        readonly DeliveryGame game;
        readonly MovingObstacle regularCar;
        readonly SpriteRenderer lane;
        readonly SpriteRenderer[] cars = new SpriteRenderer[4];
        readonly bool[] contacted = new bool[4];
        readonly float[] starts = { 33, 62 };
        int next;
        float elapsed, direction;
        int count;
        public bool Active => count != 0;
        public string Hint => elapsed < WarningTime ? "차량 행렬 접근! 남쪽 도로 밖으로" : "차량 행렬 통과 중 · 마지막 차를 기다려요";

        public RushHour(DeliveryGame game, MovingObstacle regularCar)
        {
            this.game = game;
            this.regularCar = regularCar;
            lane = Create("Convoy warning", "square", -7);
            lane.transform.position = new Vector2(0, RoadY);
            lane.transform.localScale = new Vector3(15.5f, 1.25f, 1);
            for (int i = 0; i < cars.Length; i++)
                cars[i] = Create("Convoy vehicle", i % 2 == 0 ? "car_yellow" : "car_red", 126);
            Reset();
        }

        SpriteRenderer Create(string name, string resource, int order)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(game.transform, false);
            var sprite = obj.AddComponent<SpriteRenderer>();
            sprite.sprite = Resources.Load<Sprite>("Sprites/" + resource);
            sprite.sortingOrder = order;
            return sprite;
        }

        public void Reset()
        {
            next = 0;
            EndConvoy();
        }

        void EndConvoy()
        {
            count = 0;
            lane.enabled = false;
            foreach (var car in cars) car.enabled = false;
            regularCar.SetTrafficSuspended(false);
        }

        public void Tick(float roundTime, float dt, bool magpieOnRoad)
        {
            if (!Active)
            {
                if (next == starts.Length || roundTime < starts[next] || magpieOnRoad) return;
                direction = next == 0 ? 1 : -1;
                count = next == 0 ? 3 : 4;
                next++;
                elapsed = 0;
                System.Array.Clear(contacted, 0, contacted.Length);
                regularCar.SetTrafficSuspended(true);
                lane.enabled = true;
                lane.color = new Color(1f, .35f, .14f, .45f);
                game.Audio?.Play(AudioCue.Warning);
                return;
            }

            float previous = elapsed;
            elapsed += dt;
            lane.color = new Color(1f, .35f, .14f, .28f + .25f * Mathf.PingPong(elapsed * 3, 1));
            lane.enabled = elapsed < WarningTime;
            if (lane.enabled) return;

            float travel = Edge * 2 / 5.8f;
            const float gap = .68f;
            Vector2 player = game.player.transform.position;
            for (int i = 0; i < count; i++)
            {
                float age = elapsed - WarningTime - i * gap;
                if (age < 0) continue;
                float oldAge = previous - WarningTime - i * gap;
                float startX = direction * Mathf.Lerp(-Edge, Edge, oldAge / travel);
                float x = direction * Mathf.Lerp(-Edge, Edge, age / travel);
                var car = cars[i];
                car.transform.position = new Vector2(x, RoadY);
                car.flipX = direction < 0;
                car.enabled = age < travel && Mathf.Abs(x) <= 7.75f;
                if (contacted[i] || oldAge >= travel || Mathf.Abs(player.y - RoadY) > .43f) continue;
                float nearest = Mathf.Clamp(player.x, Mathf.Min(startX, x), Mathf.Max(startX, x));
                if (Mathf.Abs(player.x - nearest) > .7f) continue;
                contacted[i] = true;
                game.Hit();
                if (!game.IsPlaying) return;
            }

            if (elapsed >= WarningTime + travel + (count - 1) * gap) EndConvoy();
        }
    }
}
