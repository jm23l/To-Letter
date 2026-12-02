using UnityEngine;
using UnityEngine.UI;

namespace LetterRun2D
{
    internal sealed class DeliveryCoach
    {
        readonly DeliveryGame game;
        readonly Mailbox[] boxes;
        readonly TextMesh target;
        readonly TextMesh context;
        readonly Transform[] actors;
        readonly string[] captions;
        static readonly Color Danger = new Color32(255, 214, 135, 255);

        public DeliveryCoach(DeliveryGame owner)
        {
            game = owner;
            boxes = game.GetComponentsInChildren<Mailbox>(true);
            target = Marker("Delivery objective");
            context = Marker("Nearby object");
            var objects = new System.Collections.Generic.List<Transform>();
            var labels = new System.Collections.Generic.List<string>();
            foreach (var actor in game.GetComponentsInChildren<Transform>(true))
            {
                string caption;
                switch (actor.name)
                {
                    case "Patrolling dog": caption = "! 순찰견 피하기"; break;
                    case "park_goose": caption = "! 오리 행렬 피하기"; break;
                    case "Passing bicycle": caption = "! 자전거 피하기"; break;
                    case "Runaway mail trolley": caption = "! 카트 피하기"; break;
                    case "flower_vacuum": caption = "봉투 버튼 · 편지 되찾기"; break;
                    default:
                        if (!actor.TryGetComponent<MovingObstacle>(out _)) continue;
                        caption = "! 차가 지나간 뒤 건너기"; break;
                }
                objects.Add(actor); labels.Add(caption);
            }
            actors = objects.ToArray(); captions = labels.ToArray();
        }

        TextMesh Marker(string name)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(game.transform, false);
            var text = obj.AddComponent<TextMesh>();
            text.font = Resources.Load<Font>("Fonts/CourierKorean");
            text.fontSize = 48; text.characterSize = .065f;
            text.anchor = TextAnchor.MiddleCenter;
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = text.font.material; renderer.sortingOrder = 300;
            obj.SetActive(false);
            return text;
        }

        static void Show(TextMesh label, Transform anchor, string value, Color color)
        {
            label.gameObject.SetActive(anchor != null);
            if (anchor == null) return;
            label.transform.position = anchor.position + Vector3.up * .78f;
            label.text = value; label.color = color;
        }

        public void Draw(Text mission, Text prompt)
        {
            target.gameObject.SetActive(false);
            context.gameObject.SetActive(false);
            if (!game.IsPlaying) return;
            Vector2 pos = game.player.transform.position;
            LetterItem nearest = null;
            float distance = float.PositiveInfinity;
            foreach (var letter in game.letters)
            {
                if (letter == null || !letter.isActiveAndEnabled || letter.Collected) continue;
                float d = Vector2.Distance(pos, letter.transform.position);
                if (d < distance) { nearest = letter; distance = d; }
            }

            if (game.Delivered == 0 && game.player.Carried == 0 && nearest != null)
            {
                Show(target, nearest.transform, "▼ 줍기", Color.white);
                mission.text = "첫 배달 1/2 · 편지 한 통 줍기";
                prompt.text = distance <= game.player.pickupRadius ? "지금 봉투 버튼 또는 E를 눌러!" : "왼쪽 스틱이나 방향키로 표시된 편지에 다가가";
            }
            else if (game.Delivered == 0 && game.player.Carried > 0)
            {
                Mailbox box = null;
                float best = float.PositiveInfinity;
                foreach (var b in boxes)
                {
                    float d = Vector2.Distance(pos, b.transform.position);
                    if (d < best) { best = d; box = b; }
                }
                if (box != null)
                {
                    Show(target, box.transform, "▼ 배달", Color.white);
                    Vector2 offset = (Vector2)box.transform.position - pos;
                    string arrow = Mathf.Abs(offset.x) > Mathf.Abs(offset.y) ? (offset.x > 0 ? "→" : "←") : (offset.y > 0 ? "↑" : "↓");
                    mission.text = "첫 배달 2/2 · 빨간 우체통으로";
                    prompt.text = $"우체통 {arrow} {best:0}m · 닿으면 자동 배달!";
                }
            }

            float closest = 2.1f;
            Transform hazard = null;
            string caption = null;
            for (int i = 0; i < actors.Length; i++)
            {
                var actor = actors[i];
                if (!actor.gameObject.activeInHierarchy) continue;
                if (actor.TryGetComponent<SpriteRenderer>(out var sprite) && !sprite.enabled) continue;
                float d = Vector2.Distance(pos, actor.position);
                if (d < closest) { hazard = actor; closest = d; caption = captions[i]; }
            }
            if (hazard != null) Show(context, hazard, caption, Danger);
            else if (nearest != null && distance < 2.4f && nearest.kind != LetterKind.Normal)
            {
                bool speed = nearest.kind == LetterKind.Speed;
                string effect = speed ? $"가속 · {game.player.speedDuration:0}초 빨라짐" : $"보호 · {game.player.shieldDuration:0}초 충돌 방어";
                if (target.gameObject.activeSelf && game.player.Carried == 0) target.text = "▼ 줍기 · " + effect;
                else Show(context, nearest.transform, effect, Color.white);
            }
        }
    }
}
