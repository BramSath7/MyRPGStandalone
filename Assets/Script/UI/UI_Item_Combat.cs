using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_Item_Combat : MonoBehaviour {
    public static UI_Item_Combat instance;
    public Image Coin;
    public TextMeshProUGUI CoinTxt;
    //
    public Btn_Slot_Item_Combat Slot_1;
    private void Awake() {
        instance = this;
        var coin = transform.Find("PnlCoin");
        Coin = coin.Find("ImgCoin").GetComponent<Image>();
        CoinTxt = coin.Find("TxtCoin").GetComponent<TextMeshProUGUI>();
        GameNotify.OnGameLoaded += Init;
    }

    private void OnDestroy() {
        GameNotify.OnGameLoaded -= Init;
    }
    public void Init() {
        var coin = A_Inventory.Instance.GetItem("Coin");
        Coin.sprite = coin.Icon;
        CoinTxt.text = coin.Current.ToString();
        coin.OnCurrentChanged += value => { CoinTxt.text = $"Coin: {value}x"; };

        var bread = A_Inventory.Instance.GetItem<Item_Combat>("Bread");
        Slot_1.InitRuntime(bread);
    }
}
