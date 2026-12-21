using UnityEngine;
using UnityEngine.InputSystem;

public class Input_Ability {
    public string Name;
    private ContentAction inputBinding;
    private bool isHolding;

    // public Ability_Channel channel;
    // public Ability_Aim aim;

    public void BindInput(InputActionReference actionRef) {
        DetachInput();
        inputBinding = new ContentAction(
            reference: actionRef,
            started: _ => TryStart(),
            performed: null,
            canceled: _ => TryRelease()
        );
    }

    public void AttachInput() => inputBinding?.BindingActionable(true);
    public void DetachInput() {
        isHolding = false;
        inputBinding?.BindingActionable(false);
    }

    public bool TryStart() {
        if (isHolding) return false;
        if (!OnStart()) return false;

        //bool needHold = (channel != null && channel.enable) || (aim != null && aim.enable);

        // Jika instan (tanpa channel & tanpa aim), langsung eksekusi
        //if (!needHold)
        //{
        //    OnRelease();
        //    return false;
        //}

        isHolding = true;

        // Jalankan keduanya bersamaan sesuai yang aktif
        //if (channel != null && channel.enable) OnChannelStart();
        //if (aim != null && aim.enable) OnAimStart();

        return true;
    }

    public void TryDrag(Vector2 dragDir)
    {
        if (!isHolding) return;

        // Selama ditahan/channel, arah aim tetap bisa digeser
        //if (aim != null && aim.enable)
        //{
        //    OnAimDrag(dragDir);
        //}
    }

    public void TryRelease()
    {
        if (!isHolding) return;
        isHolding = false;

        // Hentikan channel & sembunyikan indikator aim, lalu tembak
        //if (channel != null && channel.enable) OnChannelEnd();
        //if (aim != null && aim.enable) OnAimEnd();

        OnRelease();
    }

    public void TryCancel()
    {
        if (!isHolding) return;
        isHolding = false;

        //if (channel != null && channel.enable) OnChannelEnd();
        //if (aim != null && aim.enable) OnAimEnd();

        OnCancel();
    }

    // --- HOOK METHOD ---
    public bool OnStart() => true;
    public void OnChannelStart() { }
    public void OnChannelEnd() { }
    public void OnAimStart() { }
    public void OnAimDrag(Vector2 dir) { }
    public void OnAimEnd() { }
    public void OnRelease() { }
    public void OnCancel() { }
}
