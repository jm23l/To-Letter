using UnityEngine;

namespace LetterRun2D
{
    public sealed class TownEscapades
    {
        readonly DeliveryGame game;
        readonly SpriteRenderer[] flock = new SpriteRenderer[4];
        readonly SpriteRenderer vacuum;
        bool flockHit;
        static readonly Vector2 DuckCrossing = new Vector2(-3.2f, -.62f);
        public bool DucksCrossing => crossing;
        static readonly Vector2 Shop = new Vector2(4.5f, -1);
        LetterItem passenger;
        Vector3 letterHome;
        int letterOrder;
        float gooseWait, vacuumWait, age;
        bool crossing;
        public string Hint { get; private set; }
        public bool IsCarrying(LetterItem letter) => passenger == letter;

        public TownEscapades(DeliveryGame owner)
        {
            game = owner;
            for (int i = 0; i < flock.Length; i++)
            {
                flock[i] = Actor("park_goose");
                if (i > 0) flock[i].transform.localScale = Vector3.one * .78f;
            }
            vacuum = Actor("flower_vacuum");
            Reset();
        }

        SpriteRenderer Actor(string sprite)
        {
            var actor = new GameObject(sprite);
            actor.transform.SetParent(game.transform, false);
            var renderer = actor.AddComponent<SpriteRenderer>();
            renderer.sprite = Resources.Load<Sprite>("Sprites/" + sprite);
            renderer.sortingOrder = 105;
            actor.SetActive(false);
            return renderer;
        }

        public void Reset()
        {
            ReturnLetter();
            foreach (var bird in flock) bird.gameObject.SetActive(false);
            crossing = false;
            gooseWait = 8;
            vacuumWait = 6;
            Hint = null;
        }

        void ReturnLetter()
        {
            if (passenger != null)
            {
                passenger.transform.position = letterHome;
                passenger.GetComponent<SpriteRenderer>().sortingOrder = letterOrder;
            }
            passenger = null;
            vacuum.gameObject.SetActive(false);
            vacuumWait = 16;
            Hint = null;
        }

        public bool Recover(LetterItem letter)
        {
            if (letter != passenger) return false;
            ReturnLetter();
            return true;
        }

        public void Tick(float dt, LetterItem express, bool magpieInLane)
        {
            Vector2 player = game.player.transform.position;
            gooseWait -= dt;
            vacuumWait -= dt;
            if (!crossing && passenger == null)
            {
                if (!magpieInLane && gooseWait <= 0 && Vector2.Distance(player, DuckCrossing) < 3.8f)
                {
                    crossing = true;
                    age = 0;
                    flockHit = false;
                }
                else if (vacuumWait <= 0 && Vector2.Distance(player, Shop) < 5)
                    StartVacuum(express);
            }
            age += dt;
            if (crossing) MoveFlock(player);
            else if (passenger != null) MoveVacuum();
        }

        void MoveFlock(Vector2 player)
        {
            Hint = age < 1.2f ? "꽥꽥! 서쪽 주택가 골목을 비켜 주세요" : "오리 행렬 · 줄 사이로 지나가세요";
            for (int i = 0; i < flock.Length; i++)
            {
                float t = age - 1.2f - i * .68f;
                var bird = flock[i];
                bool visible = t >= 0 && t <= 4;
                bird.gameObject.SetActive(visible);
                if (!visible) continue;
                Vector2 pos = new Vector2(-5.65f + t * 1.2f, -.62f + Mathf.Sin(t * 13) * .065f);
                bird.transform.position = pos;
                if (!flockHit && Vector2.Distance(player, pos) < .45f)
                {
                    flockHit = true;
                    game.Hit();
                    if (!game.IsPlaying) return;
                }
            }
            if (age > 7.3f)
            {
                crossing = false;
                gooseWait = 12;
                Hint = null;
            }
        }

        void StartVacuum(LetterItem express)
        {
            float best = 3.5f;
            foreach (var letter in game.letters)
            {
                if (letter.Collected || letter == express || letter.kind != LetterKind.Normal) continue;
                Vector2 pickup = letter.transform.position;
                if (pickup.x < 1.8f || pickup.x > 4 || pickup.y < -1.45f || pickup.y > -.65f) continue;
                float distance = Vector2.Distance(pickup, Shop);
                if (distance >= best) continue;
                best = distance;
                passenger = letter;
            }
            if (passenger == null) return;
            letterHome = passenger.transform.position;
            var envelope = passenger.GetComponent<SpriteRenderer>();
            letterOrder = envelope.sortingOrder;
            envelope.sortingOrder = vacuum.sortingOrder + 1;
            age = 0;
            vacuum.gameObject.SetActive(true);
        }

        void MoveVacuum()
        {
            if (age >= 10) { ReturnLetter(); return; }
            // Start and end each circuit at the pickup, on the walkway below the storefront.
            Vector3 offset = new Vector3(Mathf.Sin(age * 1.7f) * 1.4f,
                                         (Mathf.Cos(age * 1.7f) - 1) * .15f, 0);
            Vector3 next = letterHome + offset;
            next.x = Mathf.Clamp(next.x, 1f, 3.55f);
            next.y = Mathf.Clamp(next.y, -1.25f, -.72f);
            vacuum.transform.position = next;
            vacuum.flipX = Mathf.Cos(age * 1.7f) < 0;
            passenger.transform.position = vacuum.transform.position + Vector3.up * .42f;
            Hint = $"편지 도둑 청소기! 가까이서 줍기 +100점 · {Mathf.CeilToInt(10 - age)}초";
        }
    }
}
