using UnityEngine;

namespace LetterRun2D
{
    // A marked parcel trolley guards the central shortcut; both outer sidewalks stay open.
    internal sealed class DispatchRush
    {
        readonly DeliveryGame game;
        readonly Mailbox[] targets = new Mailbox[3];
        readonly string[] names = { "꽃집", "북쪽 우체국", "꽃집" };
        readonly int[] starts = { 15, 44, 72 };
        readonly int[] windows = { 18, 18, 14 };
        readonly SpriteRenderer lane, trolley;
        readonly TextMesh flag;
        int next, active = -1;
        float end, sweepTime;
        bool touched;
        public int Wins { get; private set; }

        public DispatchRush(DeliveryGame owner)
        {
            game = owner;
            foreach (var box in game.GetComponentsInChildren<Mailbox>())
            {
                if (box.name == "District mailbox 2") targets[0] = targets[2] = box;
                if (box.name == "District mailbox 1") targets[1] = box;
            }
            lane = Art("Trolley warning lane", "square", new Color32(255, 174, 60, 180), 6);
            lane.transform.localScale = new Vector3(5.2f, .12f, 1);
            trolley = Art("Runaway mail trolley", "square", new Color32(177, 76, 55, 255), 108);
            trolley.transform.localScale = new Vector3(.84f, .46f, 1);
            Part("Parcel", 0, .65f, .64f, .7f, new Color32(228, 181, 108, 255));
            Part("Packing tape", 0, .65f, .12f, .7f, new Color32(255, 228, 168, 255));
            foreach (float x in new[] { -.32f, .32f })
                Part("Wheel", x, -.55f, .18f, .32f, new Color32(46, 56, 64, 255));
            var obj = new GameObject("Priority mailbox marker");
            obj.transform.SetParent(game.transform, false);
            flag = obj.AddComponent<TextMesh>();
            flag.font = Resources.Load<Font>("Fonts/CourierKorean");
            flag.fontSize = 42; flag.characterSize = .055f;
            flag.anchor = TextAnchor.MiddleCenter; flag.color = new Color32(255, 215, 95, 255);
            flag.text = "특급 접수";
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = flag.font.material; renderer.sortingOrder = 260;
            Reset();
        }

        SpriteRenderer Art(string name, string sprite, Color color, int order)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(game.transform, false);
            var art = obj.AddComponent<SpriteRenderer>();
            art.sprite = Resources.Load<Sprite>("Sprites/" + sprite);
            art.color = color; art.sortingOrder = order;
            return art;
        }

        void Part(string name, float x, float y, float w, float h, Color color)
        {
            var art = Art(name, "square", color, 109);
            art.transform.SetParent(trolley.transform, false);
            art.transform.localPosition = new Vector3(x, y);
            art.transform.localScale = new Vector3(w, h, 1);
        }

        void Close()
        {
            active = -1;
            lane.enabled = false;
            trolley.gameObject.SetActive(false);
            flag.gameObject.SetActive(false);
        }

        public void Reset() { next = 0; Wins = 0; Close(); }

        public void Tick(float elapsed, float dt)
        {
            if (active >= 0 && elapsed >= end) Close();
            if (next < starts.Length && elapsed >= starts[next])
            {
                int slot = next++;
                if (targets[slot] == null) return;
                active = slot; end = starts[slot] + windows[slot]; sweepTime = 0; touched = false;
                flag.transform.position = targets[slot].transform.position + Vector3.up * .94f;
                flag.gameObject.SetActive(true);
                game.Audio?.Play(AudioCue.Warning);
            }
            if (active < 0) return;
            float y = active == 1 ? 2f : -4f;
            const float warning = 1.6f;
            float travel = active == 2 ? 1.45f : 1.9f;
            float before = sweepTime;
            sweepTime += dt;
            lane.enabled = sweepTime < warning;
            lane.transform.position = new Vector2(0, y);
            bool running = sweepTime >= warning && before <= warning + travel;
            trolley.gameObject.SetActive(running);
            if (running)
            {
                float sign = active == 1 ? -1 : 1;
                float x0 = sign * Mathf.Lerp(-2.6f, 2.6f, (before - warning) / travel);
                float x1 = sign * Mathf.Lerp(-2.6f, 2.6f, (sweepTime - warning) / travel);
                trolley.transform.position = new Vector2(x1, y);
                Vector2 player = game.player.transform.position;
                float closest = Mathf.Clamp(player.x, Mathf.Min(x0,x1), Mathf.Max(x0,x1));
                if (!touched && Mathf.Abs(player.x - closest) < .58f && Mathf.Abs(player.y - y) < .43f)
                {
                    touched = true;
                    game.Hit();
                }
            }
            if (sweepTime >= warning + travel + 3f) { sweepTime = 0; touched = false; }
        }

        public float SecondsLeft(float elapsed) => active < 0 ? float.PositiveInfinity : end - elapsed;

        public string Hint(float elapsed)
        {
            if (active < 0) return null;
            Vector2 d = targets[active].transform.position - game.player.transform.position;
            string arrow = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? (d.x > 0 ? "→" : "←") : (d.y > 0 ? "↑" : "↓");
            return $"특급 {names[active]} {arrow} · {Mathf.CeilToInt(end - elapsed)}초 · +{Bonus}점";
        }

        int Bonus => active == 2 ? 500 : 350;

        public int Deliver(Vector3 boxPosition, float elapsed)
        {
            if (active < 0 || elapsed >= end || Vector2.Distance(boxPosition, targets[active].transform.position) > .1f) return 0;
            int points = Bonus;
            Wins++;
            Close();
            return points;
        }
    }
}
