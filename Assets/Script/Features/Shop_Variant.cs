using UnityEngine;

public class Shop_Bread : Shop_Item {
    public Shop_Bread()    {
        ID = "Test_Item_Bread";
        Name = "Bread";
        Desc = "Cuma Roti doang.";
        Icon = Resources.Load<Sprite>("Icons/Bread");
        AvailableStock = 10;
        Stack = 3;

        ReqValue = 1;
        ReqItem = "Gold";
    }
    public override void OnBuy() {
        A_Inventory.Instance.GetItem("Bread").Gain(SelectedValue * Stack);
        GameNotify.BuyItem(this);
    }
}
public class Shop_Milk: Shop_Item {
    public Shop_Milk() {

    }
    public override void OnBuy() {
        
    }
}