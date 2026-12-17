using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController2D : MonoBehaviour {
    [Header("Parameter Pergerakan")]
    [SerializeField] private float _baseMoveSpeed = 5.0f;
    [SerializeField] private float _sneakSpeedMultiplier = 0.35f; // Kecepatan mengendap (aman dari jamur spora)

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

    private Rigidbody2D _rb;
    private Vector2 _moveInput;
    private Vector2 _facingDirection = Vector2.down;
    private bool _isSneaking;

    // Timer Efek Status Lingkungan
    private float _slowMultiplier = 1f;
    private float _slowTimer;
    private float _stunTimer;
    private float _knockbackTimer;

    public bool IsStunned => _stunTimer > 0f;

    private void Awake() {
        _rb = GetComponent<Rigidbody2D>();
        _rb.gravityScale = 0f;
        _rb.freezeRotation = true;
    }

    private void OnEnable() {
        _moveAction.EnableAction();
        _sneakAction.EnableAction();
        _attackAction.EnableAction();
        _ability1Action.EnableAction();
        _ability2Action.EnableAction();
        _ability3Action.EnableAction();
        _ability4Action.EnableAction();

        if (_attackAction != null) _attackAction.action.performed += OnAttackPerformed;
        if (_ability1Action != null) _ability1Action.action.performed += OnAbility1Performed;
        if (_ability2Action != null) _ability2Action.action.performed += OnAbility2Performed;
        if (_ability3Action != null) _ability3Action.action.performed += OnAbility3Performed;
        if (_ability4Action != null) _ability4Action.action.performed += OnAbility4Performed;
    }

    private void OnDisable() {
        if (_attackAction != null) _attackAction.action.performed -= OnAttackPerformed;
        if (_ability1Action != null) _ability1Action.action.performed -= OnAbility1Performed;
        if (_ability2Action != null) _ability2Action.action.performed -= OnAbility2Performed;
        if (_ability3Action != null) _ability3Action.action.performed -= OnAbility3Performed;
        if (_ability4Action != null) _ability4Action.action.performed -= OnAbility4Performed;

        _moveAction.DisableAction();
        _sneakAction.DisableAction();
        _attackAction.DisableAction();
        _ability1Action.DisableAction();
        _ability2Action.DisableAction();
        _ability3Action.DisableAction();
        _ability4Action.DisableAction();
    }

    private void Update() {
        UpdateStatusTimers(Time.deltaTime);

        if (IsStunned || _knockbackTimer > 0f) {
            _moveInput = Vector2.zero;
            return;
        }

        // Membaca nilai Vector2 dari New Input System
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

        // Tahan tombol Sneak untuk mengendap melewati Jamur Spora Mutan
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

    private void OnAttackPerformed(InputAction.CallbackContext ctx) {
        if (IsStunned || _knockbackTimer > 0f) return;
        if (_swordHitbox != null) {
            _swordHitbox.TriggerAttack();
        }
    }

    private void OnAbility1Performed(InputAction.CallbackContext ctx) => ExecuteAbilitySlot(0);
    private void OnAbility2Performed(InputAction.CallbackContext ctx) => ExecuteAbilitySlot(1);
    private void OnAbility3Performed(InputAction.CallbackContext ctx) => ExecuteAbilitySlot(2);
    private void OnAbility4Performed(InputAction.CallbackContext ctx) => ExecuteAbilitySlot(3);

    private void ExecuteAbilitySlot(int slotIndex) {
        if (IsStunned || SamsaraCycleManager.Instance == null) return;

        var slots = SamsaraCycleManager.Instance.CurrentPlayerData.ActiveAbilitySlots;
        if (slotIndex >= 0 && slotIndex < slots.Count && slots[slotIndex] != null) {
            slots[slotIndex].TryExecute(gameObject);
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
