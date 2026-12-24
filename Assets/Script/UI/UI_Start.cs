using UnityEngine;
using UnityEngine.UI;

public class UI_Start : MonoBehaviour {
    public Button btnStart;
    public Button btnLoad;
    public Button btnSetting;
    public Button btnExit;
    private void Awake() {
        var pnl = transform.Find("Pnl");
        btnStart = pnl.Find("BtnStart").GetComponent<Button>();
        btnLoad = pnl.Find("BtnLoad").GetComponent<Button>();
        btnSetting = pnl.Find("BtnSetting").GetComponent<Button>();
        btnExit = pnl.Find("BtnExit").GetComponent<Button>();
        OnGameLoaded();
    }
    private void OnGameLoaded() {
        btnStart.onClick.RemoveAllListeners();
        btnLoad.onClick.RemoveAllListeners();
        btnSetting.onClick.RemoveAllListeners();
        btnExit.onClick.RemoveAllListeners();
        //
        btnStart.onClick.AddListener(StartGame);
    }
    public void StartGame() {
        Standalone_Manager.Instance?.StartGame();
    }
}
