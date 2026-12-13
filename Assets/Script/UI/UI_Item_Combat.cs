using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_Item_Combat : MonoBehaviour
{
    public static UI_Item_Combat instance;
    public Image Coin;
    public TextMeshProUGUI CoinTxt;
    public Btn_Slot_Item_Combat Slot_1;

    private ItemCollection coinEntry;

    private void Awake()
    {
        instance = this;
        var coin = transform.Find("PnlCoin");
        if (coin != null)
        {
            Coin = coin.Find("ImgCoin")?.GetComponent<Image>();
            CoinTxt = coin.Find("TxtCoin")?.GetComponent<TextMeshProUGUI>();
        }
        GameNotify.OnGameLoaded += Init;
    }

    private void OnDestroy()
    {
        GameNotify.OnGameLoaded -= Init;
        UnbindCoin();
    }

    public void Init()
    {
        if (A_Inventory.Instance == null) return;

        UnbindCoin();
        coinEntry = A_Inventory.Instance.Get("Coin");
        if (coinEntry != null)
        {
            if (Coin != null)
            {
                Coin.sprite = coinEntry.Icon;
                Coin.enabled = coinEntry.Icon != null;
            }
            UpdateCoinText(coinEntry.Current);
            coinEntry.OnCurrentChanged += UpdateCoinText;
        }

        if (Slot_1 != null)
        {
            var bread = A_Inventory.Instance.Get<Item_Combat>("Bread");
            Slot_1.InitRuntime(bread);
        }
    }

    private void UnbindCoin()
    {
        if (coinEntry != null)
        {
            coinEntry.OnCurrentChanged -= UpdateCoinText;
            coinEntry = null;
        }
    }

    private void UpdateCoinText(int value)
    {
        if (CoinTxt != null)
        {
            CoinTxt.text = $"Coin: {value}x";
        }
    }
}