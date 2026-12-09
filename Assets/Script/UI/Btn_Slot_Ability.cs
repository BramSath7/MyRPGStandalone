using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Btn_Ability : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public Ability ability;

    [Header("UI References")]
    [SerializeField] private Image Icon;
    [SerializeField] private TextMeshProUGUI cooldown;
    [SerializeField] private TextMeshProUGUI chargeText; // Opsional: untuk menampilkan angka charge (misal: "2") jika Max > 1
    [SerializeField] private Image cooldownFill;        // Opsional: radial fill image untuk visual cooldown/recharge
    [SerializeField] private CanvasGroup canvasGroup;   // Opsional: meredupkan tombol saat !CanCast

    [Header("Drag")]
    [SerializeField] private float dragRadius = 50f;
    [SerializeField] private RectTransform dragHandle;

    private Vector2 startPos;
    public Sprite currentIcon;
    private bool isPressed;

    public bool dragging { get; private set; }
    private bool canAIM => ability != null && ability.Aim != null && ability.Aim.Enabled;

    public void Binding(Ability newAbility) {
        UnbindEvents();

        this.ability = newAbility;
        isPressed = false;
        dragging = false;

        if (this.ability == null) {
            currentIcon = null;
            if (Icon != null) { Icon.sprite = null; Icon.enabled = false; }
            if (cooldown != null) cooldown.text = string.Empty;
            if (chargeText != null) chargeText.text = string.Empty;
            if (cooldownFill != null) cooldownFill.fillAmount = 0f;
            ResetDragHandle();
            return;
        }

        // Pasang event dari Ability dan GameStock
        this.ability.OnCancel += HandleAbilityCancel;
        if (this.ability.Stock != null) {
            this.ability.Stock.OnChanged += HandleStockChanged;
        }

        if (Icon != null) Icon.enabled = true;
        RefreshVisuals(forceIconUpdate: true);
        UpdateChargeDisplay();
        ResetDragHandle();
    }

    private void OnDestroy() {
        UnbindEvents();
    }

    private void UnbindEvents()
    {
        if (ability != null)
        {
            ability.OnCancel -= HandleAbilityCancel;
            if (ability.Stock != null)
            {
                ability.Stock.OnChanged -= HandleStockChanged;
            }
        }
    }

    public void OnPointerDown(PointerEventData eventData) {
        if (ability == null || !ability.CanCast) return;

        isPressed = true;
        dragging = false;
        startPos = eventData.position;

        ability.Press();

        if (canAIM && dragHandle != null) {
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

    public void OnUpdate(float dt) {
        if (ability == null) return;
        RefreshVisuals(forceIconUpdate: false);
    }

    private void RefreshVisuals(bool forceIconUpdate) {
        var stock = ability.Stock;

        // 1. Sinkronisasi Teks Cooldown & Radial Fill dari GameStock
        if (stock != null && stock.IsEnabled && !stock.IsFull) {
            // Tampilkan teks countdown hanya saat charge habis (0) agar tidak mengganggu saat multi-charge masih bisa dipakai
            if (cooldown != null) {
                cooldown.text = stock.IsEmpty ? stock.RemainingTime.ToString("0.0") : string.Empty;
            }
            if (cooldownFill != null) {
                cooldownFill.fillAmount = 1f - stock.RechargeProgress;
            }
        }
        else {
            if (cooldown != null) cooldown.text = string.Empty;
            if (cooldownFill != null) cooldownFill.fillAmount = 0f;
        }

        // 2. Sinkronisasi Ikon Combo / Phase
        Sprite targetIcon = ability.CurrentIcon;
        if (forceIconUpdate || currentIcon != targetIcon) {
            currentIcon = targetIcon;
            if (Icon != null) {
                Icon.sprite = currentIcon;
                Icon.enabled = currentIcon != null;
            }
        }

        // 3. Sinkronisasi Status CanCast (Pastikan ability.CanCast sudah mengecek Stock.HasEnough(1))
        if (canvasGroup != null) {
            canvasGroup.alpha = ability.CanCast ? 1f : 0.5f;
        }
    }

    private void UpdateChargeDisplay() {
        if (chargeText == null || ability == null || ability.Stock == null) return;
        // Hanya tampilkan angka stok jika skill bertipe multi-charge (Max > 1)
        if (ability.Stock.Max > 1) {
            chargeText.text = ability.Stock.Current.ToString();
        }
        else {
            chargeText.text = string.Empty;
        }
    }

    private void HandleStockChanged(int oldVal, int newVal) {
        UpdateChargeDisplay();
    }

    private void HandleAbilityCancel(Ability ab) {
        isPressed = false;
        dragging = false;
        ResetDragHandle();
    }

    private void ResetDragHandle() {
        if (dragHandle != null) {
            dragHandle.gameObject.SetActive(false);
            dragHandle.anchoredPosition = Vector2.zero;
        }
    }
}
