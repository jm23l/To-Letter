using UnityEngine;
using UnityEngine.InputSystem;

namespace LetterRun2D
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class CourierPlayer : MonoBehaviour
    {
        public DeliveryGame game;
        public MobileStick stick;
        public Transform visual;
        public float moveSpeed = 3.2f;
        [Min(0.1f)] public float speedDuration = 5;
        [Min(0.1f)] public float shieldDuration = 6;
        [Min(1)] public float speedMultiplier = 1.5f;
        public float pickupRadius = 0.85f;
        public Vector2 spawnPoint = new Vector2(0, -4.2f);
        public int Carried { get; private set; }
        public bool KeyboardSlowHeld => slowAction != null && slowAction.IsPressed();
        private Rigidbody2D body;
        TownActionExtras extras;
        private InputAction moveAction, collectAction, slowAction;
        private Vector2 movement;
        private Vector2 facing = Vector2.up, dashDirection;
        private float dashTime;
        public float DashCooldown { get; private set; }
        private readonly int[] mailBag = new int[3];
        public int MailCount(int destination) => destination >= 0 && destination < 3 ? mailBag[destination] : 0;
        public void GrantShield(float seconds) { ShieldRemaining = seconds; }
        public void Dash()
        {
            if (game == null || !game.IsPlaying || IsStunned || DashCooldown > 0) return;
            dashDirection = movement.sqrMagnitude > .01f ? movement.normalized : facing;
            dashTime = .18f; DashCooldown = 2.5f;
            game.Audio?.Play(AudioCue.Speed);
        }
        public float StunRemaining { get; private set; }
        public float SpeedRemaining { get; private set; }
        public float ShieldRemaining { get; private set; }
        public float GraceRemaining { get; private set; }
        public bool IsStunned => StunRemaining > 0;
        public bool IsProtected => ShieldRemaining > 0 || GraceRemaining > 0;
        public string StatusText => IsStunned ? $"기절 {StunRemaining:0.0}초" :
            (SpeedRemaining > 0 ? $"가속 {SpeedRemaining:0.0}초  " : "") +
            (ShieldRemaining > 0 ? $"보호 {ShieldRemaining:0.0}초" :
            (GraceRemaining > 0 ? $"피격 방지 {GraceRemaining:0.0}초" : ""));

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            moveAction.AddBinding("<Gamepad>/leftStick");
            collectAction = new InputAction("Collect", InputActionType.Button, "<Keyboard>/e");
            slowAction = new InputAction("Slow", InputActionType.Button, "<Keyboard>/space");
        }
        private void OnEnable()
        { moveAction?.Enable(); collectAction?.Enable(); slowAction?.Enable(); }
        private void OnDisable()
        { moveAction?.Disable(); collectAction?.Disable(); slowAction?.Disable(); StopMoving(); }
        private void OnDestroy()
        { moveAction?.Dispose(); collectAction?.Dispose(); slowAction?.Dispose(); }
        private void Update()
        {
            if (game == null || !game.IsPlaying) { StopMoving(); return; }
            if(extras==null)extras=game.GetComponent<TownActionExtras>();
            float dt = Time.unscaledDeltaTime;
            DashCooldown = Mathf.Max(0, DashCooldown - dt);
            dashTime = Mathf.Max(0, dashTime - dt);
            bool hadSpeed = SpeedRemaining > 0, hadShield = ShieldRemaining > 0;
            StunRemaining = Mathf.Max(0, StunRemaining - dt);
            GraceRemaining = Mathf.Max(0, GraceRemaining - dt);
            SpeedRemaining = Mathf.Max(0, SpeedRemaining - dt);
            ShieldRemaining = Mathf.Max(0, ShieldRemaining - dt);
            if (hadSpeed && SpeedRemaining <= 0) game.Feedback?.AbilityEnded(true);
            if (hadShield && ShieldRemaining <= 0) game.Feedback?.AbilityEnded(false);
            if (IsStunned) { StopMoving(); return; }
            Vector2 keyboard = moveAction.ReadValue<Vector2>();
            Vector2 touch = stick != null ? stick.Value : Vector2.zero;
            movement = Vector2.ClampMagnitude(touch.sqrMagnitude > 0 ? touch : keyboard, 1);
            if (movement.sqrMagnitude > .01f) facing = movement.normalized;
            if (game.Campaign != null && slowAction.WasPressedThisFrame()) Dash();
            if (collectAction.WasPressedThisFrame()) Collect();
        }
        private void FixedUpdate()
        {
            if (body != null)
                {
                    Vector2 velocity = movement * moveSpeed * (SpeedRemaining > 0 ? speedMultiplier : 1f);
                    if (dashTime > 0) velocity = dashDirection * moveSpeed * 2.4f;
                    velocity *= extras!=null?extras.GroundFactor:1f;
                    body.linearVelocity = game != null && game.IsPlaying && !IsStunned ? velocity : Vector2.zero;
                }
        }
        public void Collect()
        {
            if (game == null || !game.IsPlaying || IsStunned || !game.CanCollect) return;
            if (game.Campaign != null && game.Campaign.IsAdventure) { game.Campaign.TryInteract(); return; }
            if (Carried >= game.carryCapacity) { game.Feedback?.BagFull(); return; }
            LetterItem nearest = null;
            float radius=extras!=null && extras.MagnetRemaining>0?2.2f:pickupRadius;
            float best = radius * radius;
            foreach (var letter in game.letters)
            {
                if (letter == null || !letter.gameObject.activeInHierarchy || letter.Collected) continue;
                if (game.Conveyor != null && game.Conveyor.BlocksPickup(transform.position, letter.transform.position)) continue;
                float distance = new Vector2(letter.transform.position.x - transform.position.x, letter.transform.position.y - transform.position.y).sqrMagnitude;
                if (distance <= best) { nearest = letter; best = distance; }
            }
            if (nearest == null) { game.Notify("편지에 조금 더 가까이 가세요."); return; }
            if (nearest.TryCollect())
            {
                Carried++;
                mailBag[Mathf.Clamp(nearest.destination, 0, 2)]++;
                game.Feedback?.Collected(nearest.kind, nearest.transform.position, transform);
                game.Campaign?.OnCollected(nearest);
                game.Tutorial?.OnCollected();
                if (Carried >= game.carryCapacity) game.Feedback?.BagFull(.65f);
                if (nearest.kind == LetterKind.Speed)
                { ShieldRemaining = 0; SpeedRemaining = speedDuration; game.Notify("가속 편지를 주웠어요!"); }
                else if (nearest.kind == LetterKind.Shield)
                { SpeedRemaining = 0; ShieldRemaining = shieldDuration; game.Notify("보호 편지를 주웠어요!"); }
                else
                {
                    game.Notify(Carried == game.carryCapacity ? "가방이 가득 찼어요. 우체통으로!" : "편지를 주웠어요!");
                }
            }
        }
        public int TakeLetters(int destination)
        {
            if (destination < 0 || destination > 2) return 0;
            int count = mailBag[destination]; mailBag[destination] = 0; Carried -= count; return count;
        }
        public int TakeAllLetters() { int count = Carried; Carried = 0; System.Array.Clear(mailBag, 0, 3); return count; }
        public void ApplyStun(float seconds, float recoverySeconds)
        {
            StunRemaining = Mathf.Max(0, seconds);
            GraceRemaining = StunRemaining + Mathf.Max(0, recoverySeconds);
            StopMoving();
        }
        public void ResetPlayer()
        {
            Carried = 0;
            System.Array.Clear(mailBag, 0, 3);
            dashTime = 0; DashCooldown = 0; facing = Vector2.up;
            StunRemaining = SpeedRemaining = ShieldRemaining = GraceRemaining = 0;
            ReturnToSpawn();
        }
        public void ReturnToSpawn()
        {
            StopMoving();
            if (body == null) body = GetComponent<Rigidbody2D>();
            body.position = spawnPoint;
            transform.position = body.position;
        }
        public void StopMoving()
        { dashTime = 0; movement = Vector2.zero; if (body != null) body.linearVelocity = Vector2.zero; }
        private void OnDrawGizmosSelected()
        { Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, pickupRadius); }
    }
}
