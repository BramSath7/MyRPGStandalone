using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Combat_UI : MonoBehaviour
{
    public static Combat_UI instance;
    public Unit runtime;

    [Header("Ability")]
    public Btn_Ability Basic;
    public Btn_Ability Skill;
    public Btn_Ability Spell;
    public Btn_Ability Ultimate;
    public Btn_Ability Extra_1;
    public Btn_Ability Extra_2;

    [Header("Stats")]
    public Image HealthBar;
    public TextMeshProUGUI HealthText;
    public Image EnergyBar;
    public TextMeshProUGUI EnergyText;

    [Header("Feature")]
    public Button Inventory;
    public Button Shop;
    public Button Dialog;
    public Button BtnQuest;
    public Button BtnFacility;
    public Button BtnStat;

    // Aman jika runtime atau Stats null
    private GamePoint Health => runtime?.Stats?.Get<GamePoint>("Health");
    private GamePoint Energy => runtime?.Stats?.Get<GamePoint>("Energy");

    private void Awake()
    {
        instance = this;

        var pnlAbility = transform.Find("PnlAbility");
        Basic = pnlAbility.Find("BtnBasic").GetComponent<Btn_Ability>();
        Skill = pnlAbility.Find("BtnSkill").GetComponent<Btn_Ability>();
        Spell = pnlAbility.Find("BtnSpell").GetComponent<Btn_Ability>();
        Ultimate = pnlAbility.Find("BtnUltimate").GetComponent<Btn_Ability>();
        Extra_1 = pnlAbility.Find("BtnExtra_1").GetComponent<Btn_Ability>();
        Extra_2 = pnlAbility.Find("BtnExtra_2").GetComponent<Btn_Ability>();

        var pnlStat = transform.Find("PnlStat");
        var pnlHealth = pnlStat.Find("PnlHealth");
        var pnlEnergy = pnlStat.Find("PnlEnergy");
        HealthBar = pnlHealth.Find("HealthBar").GetComponent<Image>();
        HealthText = pnlHealth.Find("HealthText").GetComponent<TextMeshProUGUI>();
        EnergyBar = pnlEnergy.Find("EnergyBar").GetComponent<Image>();
        EnergyText = pnlEnergy.Find("EnergyText").GetComponent<TextMeshProUGUI>();

        SetupButton(ref Inventory, "BtnInventory", () => GameNotify.OpenUI("Inventory"));
        SetupButton(ref Shop, "BtnShop", () => GameNotify.OpenUI("Shop"));
        SetupButton(ref Dialog, "BtnDialog", () => GameNotify.OpenUI("Dialog"));
        SetupButton(ref BtnQuest, "BtnQuest", () => GameNotify.OpenUI("Quest"));
        SetupButton(ref BtnFacility, "BtnFacility", () => GameNotify.OpenUI("Facility"));
        SetupButton(ref BtnStat, "BtnStat", () => {
            if (runtime != null) { 
                UI_Stats.Instance?.Toggle(runtime);
                Pnl_Info_Ability.instance?.Toggle(runtime);
            }
        });
    }

    // Helper agar kode Awake lebih bersih dan tidak berulang
    private void SetupButton(ref Button btn, string childName, UnityEngine.Events.UnityAction action) {
        btn = transform.Find(childName).GetComponent<Button>();
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
    }

    public void OnDestroy()
    {
        NotifyTime.OnTick -= OnUpdate;
        Unbind();
    }

    private void Unbind() {
        if (runtime != null) {
            if (Health != null) {
                Health.OnValue -= OnHealthChanged;
                Health.OnCapacity -= OnHealthChanged;
            }
            if (Energy != null) {
                Energy.OnValue -= OnEnergyChanged;
                Energy.OnCapacity -= OnEnergyChanged;
            }
            if (runtime.Abilities != null) {
                runtime.Abilities.OnChanged -= RefreshBindings;
            }
        }
        runtime = null; // Wajib di-reset agar tidak menyimpan referensi lama
    }

    public void Bind(Unit newRuntime) {
        Unbind();
        if (newRuntime == null) {
            NotifyTime.OnTick -= OnUpdate; // Hentikan tick jika tidak ada unit aktif
            return;
        }

        runtime = newRuntime;

        if (Health != null) {
            Health.OnValue += OnHealthChanged;
            Health.OnCapacity += OnHealthChanged;
        }
        if (Energy != null) {
            Energy.OnValue += OnEnergyChanged;
            Energy.OnCapacity += OnEnergyChanged;
        }
        if (runtime.Abilities != null) {
            runtime.Abilities.OnChanged += RefreshBindings;
        }

        RefreshBindings();
        UpdateHealth();
        UpdateEnergy();

        NotifyTime.OnTick -= OnUpdate;
        NotifyTime.OnTick += OnUpdate;
    }

    private void OnHealthChanged(float a, float b) => UpdateHealth();
    private void OnEnergyChanged(float a, float b) => UpdateEnergy();

    private void UpdateHealth()
    {
        if (Health == null) return;
        HealthBar.fillAmount = Health.Ratio;
        HealthText.text = $"Health: {Health.Current:0}/{Health.CurrentTotal:0}";
    }

    private void UpdateEnergy()
    {
        if (Energy == null) return;
        EnergyBar.fillAmount = Energy.Ratio;
        EnergyText.text = $"Energy: {Energy.Current:0}/{Energy.CurrentTotal:0}";
    }

    private void RefreshBindings() {
        if (runtime?.Abilities == null) return;
        var slots = runtime.Abilities.activeSlot;
        Basic.Binding(runtime.Abilities.CurrentBasic);
        Skill.Binding(runtime.Abilities.CurrentSkill);
        Spell.Binding(runtime.Abilities.CurrentSpell);
        Ultimate.Binding(runtime.Abilities.CurrentUltimate);

        Ability ex1 = (slots != null && slots.Count > 0) ? slots[0] : null;
        Ability ex2 = (slots != null && slots.Count > 1) ? slots[1] : null;
        Extra_1.Binding(ex1);
        Extra_2.Binding(ex2);
    }

    public void OnUpdate(float dt) {
        if (runtime == null) return;
        Basic.OnUpdate(dt);
        Skill.OnUpdate(dt);
        Spell.OnUpdate(dt);
        Ultimate.OnUpdate(dt);
        Extra_1.OnUpdate(dt);
        Extra_2.OnUpdate(dt);
    }
}
