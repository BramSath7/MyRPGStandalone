using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController2D : MonoBehaviour
{
    [Header("Parameter Pergerakan")]
    [SerializeField] private float _baseMoveSpeed = 5.0f;
    [SerializeField] private float _sneakSpeedMultiplier = 0.35f;

    [Header("Referensi Komponen")]
    [SerializeField] private BoneSwordHitbox _swordHitbox;

    [Header("New Input System Actions")]
    [SerializeField] private InputActionReference _moveAction;      // Value (Vector2): WASD / Arrow / Left Stick
    [SerializeField] private InputActionReference _sneakAction;     // Button: Left Shift / Gamepad East
    [SerializeField] private InputActionReference _attackAction;    // Button: Left Mouse / Space / Gamepad West
    [SerializeField] private InputActionReference _ability1Action;  // Button: Key 1
    [SerializeField] private InputActionReference _ability2Action;  // Button: Key 2
    [SerializeField] private InputActionReference _ability3Action;  // Button: Key 3
    [SerializeField] private InputActionReference _ability4Action;  // Button: Key 4

    [Header("Ability Input Settings")]
    [SerializeField] private float _holdThreshold = 0.3f;

    private Rigidbody2D _rb;
    private Vector2 _moveInput;
    private Vector2 _facingDirection = Vector2.down;
    private bool _isSneaking;

    // Pelacak state Tap vs Hold untuk 4 slot ability
    private InputActionReference[] _abilityActions;
    private readonly bool[] _slotHeld = new bool[4];
    private readonly bool[] _slotHoldTriggered = new bool[4];
    private readonly float[] _slotPressStartTime = new float[4];

    // Timer Efek Status Lingkungan
    private float _slowMultiplier = 1f;
    private float _slowTimer;
    private float _stunTimer;
    private float _knockbackTimer;

    public bool IsStunned => _stunTimer > 0f;
    private bool _isPointerOverUI;
    private void Awake() {
        _rb = GetComponent<Rigidbody2D>();
        _rb.gravityScale = 0f;
        _rb.freezeRotation = true;

        _abilityActions = new[] {
            _ability1Action,
            _ability2Action,
            _ability3Action,
            _ability4Action
        };
    }

    private void OnEnable() {
        _moveAction.EnableAction();
        _sneakAction.EnableAction();
        _attackAction.EnableAction();

        if (_attackAction != null)
            _attackAction.action.performed += OnAttackPerformed;

        for (int i = 0; i < _abilityActions.Length; i++) {
            var actionRef = _abilityActions[i];
            if (actionRef == null) continue;

            actionRef.EnableAction();
            int slotIndex = i;
            actionRef.action.started += ctx => OnAbilityStarted(slotIndex);
            actionRef.action.canceled += ctx => OnAbilityCanceled(slotIndex);
        }
    }

    private void OnDisable() {
        if (_attackAction != null)
            _attackAction.action.performed -= OnAttackPerformed;

        _moveAction.DisableAction();
        _sneakAction.DisableAction();
        _attackAction.DisableAction();

        for (int i = 0; i < _abilityActions.Length; i++) {
            var actionRef = _abilityActions[i];
            if (actionRef == null) continue;
            actionRef.DisableAction();
        }
    }

    private void Update() {
        _isPointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        UpdateStatusTimers(Time.deltaTime);
        UpdateAbilityHoldTimers();

        if (IsStunned || _knockbackTimer > 0f) {
            _moveInput = Vector2.zero;
            return;
        }

        if (_moveAction != null) {
            _moveInput = _moveAction.action.ReadValue<Vector2>().normalized;
        }

        if (_sneakAction != null) {
            _isSneaking = _sneakAction.action.IsPressed();
        }

        if (_moveInput.sqrMagnitude > 0.01f) {
            _facingDirection = _moveInput;
            UpdateWeaponOrientation();
        }
    }

    private void FixedUpdate() {
        if (IsStunned || _knockbackTimer > 0f) return;

        float currentSpeed = _baseMoveSpeed * _slowMultiplier;
        if (_isSneaking) {
            currentSpeed *= _sneakSpeedMultiplier;
        }

        _rb.linearVelocity = _moveInput * currentSpeed;
    }

    private void UpdateStatusTimers(float dt) {
        if (_slowTimer > 0f) {
            _slowTimer -= dt;
            if (_slowTimer <= 0f) _slowMultiplier = 1f;
        }

        if (_stunTimer > 0f) {
            _stunTimer -= dt;
            if (_stunTimer <= 0f) _rb.linearVelocity = Vector2.zero;
        }

        if (_knockbackTimer > 0f) {
            _knockbackTimer -= dt;
            if (_knockbackTimer <= 0f) _rb.linearVelocity = Vector2.zero;
        }
    }

    // --- PENANGANAN TAP VS HOLD ABILITY ---

    private void OnAbilityStarted(int slotIndex) {
        if (IsStunned) return;

        _slotHeld[slotIndex] = true;
        _slotHoldTriggered[slotIndex] = false;
        _slotPressStartTime[slotIndex] = Time.unscaledTime;
    }

    private void UpdateAbilityHoldTimers() {
        if (IsStunned) return;

        for (int i = 0; i < _slotHeld.Length; i++) {
            if (_slotHeld[i] && !_slotHoldTriggered[i]) {
                if (Time.unscaledTime - _slotPressStartTime[i] >= _holdThreshold) {
                    _slotHoldTriggered[i] = true;
                    GetSlotAbility(i)?.OnHoldStart(gameObject);
                }
            }
        }
    }

    private void OnAbilityCanceled(int slotIndex) {
        if (!_slotHeld[slotIndex]) return;
        _slotHeld[slotIndex] = false;

        var ability = GetSlotAbility(slotIndex);
        if (ability == null || IsStunned) return;

        if (_slotHoldTriggered[slotIndex]) {
            ability.OnHoldRelease(gameObject);
        }
        else {
            ability.TryExecute(gameObject);
        }
    }

    private S_Ability GetSlotAbility(int slotIndex) {
        if (SamsaraCycleManager.Instance == null) return null;
        var slots = SamsaraCycleManager.Instance.CurrentPlayerData.ActiveAbilitySlots;
        return (slotIndex >= 0 && slotIndex < slots.Count) ? slots[slotIndex] : null;
    }

    // --- SERANGAN & EFEK LINGKUNGAN ---

    private void OnAttackPerformed(InputAction.CallbackContext ctx) {
        if (IsStunned || _knockbackTimer > 0f) return;

        if (_isPointerOverUI) return;
        if (_swordHitbox != null) {
            _swordHitbox.TriggerAttack();
        }
    }

    private void UpdateWeaponOrientation() {
        if (_swordHitbox == null) return;
        float angle = Mathf.Atan2(_facingDirection.y, _facingDirection.x) * Mathf.Rad2Deg;
        _swordHitbox.transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    public void ApplyTemporarySlow(float multiplier, float duration) {
        _slowMultiplier = Mathf.Clamp(multiplier, 0.1f, 1f);
        _slowTimer = duration;
    }

    public void ApplyStun(float duration) {
        _stunTimer = Mathf.Max(_stunTimer, duration);
        _rb.linearVelocity = Vector2.zero;
    }

    public void ApplyKnockback(Vector2 impulseForce, float recoveryTime = 0.25f) {
        _knockbackTimer = recoveryTime;
        _rb.linearVelocity = Vector2.zero;
        _rb.AddForce(impulseForce, ForceMode2D.Impulse);
    }
}
