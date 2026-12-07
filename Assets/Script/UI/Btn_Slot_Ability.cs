using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Btn_Ability : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler {
    public Ability ability;

    [Header("UI References")]
    [SerializeField] private Image Icon;
    [SerializeField] private TextMeshProUGUI cooldown;
    [SerializeField] private CanvasGroup canvasGroup; // Opsional: untuk meredupkan tombol saat !CanCast

    [Header("Drag")]
    [SerializeField] private float dragRadius = 50f;
    [SerializeField] private RectTransform dragHandle;

    private Vector2 startPos;
    public Sprite currentIcon;
    private bool isPressed; // Pengaman agar OnDrag & OnPointerUp hanya jalan jika OnPointerDown valid

    public bool dragging { get; private set; }
    private bool canAIM => ability != null && ability.Aim.Enabled;

    public void Binding(Ability newAbility)
    {
        // Lepas event dari ability lama jika ada
        UnbindEvents();

        this.ability = newAbility;
        isPressed = false;
        dragging = false;

        if (this.ability == null)
        {
            currentIcon = null;
            Icon.sprite = null;
            Icon.enabled = false;
            cooldown.text = string.Empty;
            ResetDragHandle();
            return;
        }

        // Pasang event dari Ability agar UI langsung bereaksi saat status berubah
        this.ability.OnCancel += HandleAbilityCancel;
        this.ability.OnCooldownEnd += HandleCooldownEnd;

        Icon.enabled = true;
        RefreshVisuals(forceIconUpdate: true);
        ResetDragHandle();
    }

    private void OnDestroy()
    {
        UnbindEvents();
    }

    private void UnbindEvents()
    {
        if (ability != null)
        {
            ability.OnCancel -= HandleAbilityCancel;
            ability.OnCooldownEnd -= HandleCooldownEnd;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (ability == null || !ability.CanCast) return;

        isPressed = true;
        dragging = false;
        startPos = eventData.position;

        ability.Press();

        if (canAIM && dragHandle != null)
        {
            dragHandle.gameObject.SetActive(true);
            dragHandle.anchoredPosition = Vector2.zero;
        }
    }

    public void OnDrag(PointerEventData eventData) {
        if (!isPressed || ability == null || !canAIM) return;

        dragging = true;
        Vector2 delta = eventData.position - startPos;
        delta = Vector2.ClampMagnitude(delta, dragRadius);

        ability.UpdateAim(delta);
        if (dragHandle != null) {
            dragHandle.anchoredPosition = delta;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isPressed || ability == null) return;

        isPressed = false;
        dragging = false;
        ability.ReleasePress();
        ResetDragHandle();
    }

    // Dipanggil oleh HUD Manager setiap frame (atau ubah nama menjadi Update() jika berdiri sendiri)
    public void OnUpdate(float dt)
    {
        if (ability == null) return;
        RefreshVisuals(forceIconUpdate: false);
    }

    private void RefreshVisuals(bool forceIconUpdate)
    {
        // 1. Sinkronisasi Teks Cooldown
        cooldown.text = ability.IsCooldown ? ability.Runtime.CooldownTimer.ToString("0.0") : string.Empty;

        // 2. Sinkronisasi Ikon Combo / Phase
        Sprite targetIcon = ability.CurrentIcon;
        if (forceIconUpdate || currentIcon != targetIcon) {
            currentIcon = targetIcon;
            Icon.sprite = currentIcon;
            Icon.enabled = currentIcon != null;
        }

        // 3. Sinkronisasi Status CanCast (Redupkan tombol jika sedang cooldown / mana kurang)
        if (canvasGroup != null) {
            canvasGroup.alpha = ability.CanCast ? 1f : 0.5f;
        }
    }

    private void HandleAbilityCancel(Ability ab)
    {
        // Jika skill dibatalkan paksa (misal terkena stun), reset posisi drag handle
        isPressed = false;
        dragging = false;
        ResetDragHandle();
    }

    private void HandleCooldownEnd(Ability ab)
    {
        cooldown.text = string.Empty;
    }

    private void ResetDragHandle()
    {
        if (dragHandle != null)
        {
            dragHandle.gameObject.SetActive(false);
            dragHandle.anchoredPosition = Vector2.zero;
        }
    }
}
