using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour {
    public static GameManager instance { get; private set; }
    public GameState CurrentState { get; private set; } = GameState.Bootstrap;
    public event Action<GameState> OnStateChanged;

    [Header("Refs")]
    [SerializeField] private GameObject loadingScreenUI;

    [Header("Core Scene Names")]
    [SerializeField] private string LobbySceneName = "1_Lobby";
    [SerializeField] private string CombatHudSceneName = "2_Combat_HUD";

    private string activeWorldScene;
    private string activeHudScene;
    private bool isTransitioning;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    private void Start()
    {
        Init();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            GameCatalog.Instance.Release();
        }
    }

    // --- Public Navigation API ---

    public void GoToLobby() {
        if (isTransitioning) return;
        StartCoroutine(TransitionRoutine(GameState.Lobby, LobbySceneName, null));
    }
    public void StartCombat(string worldSceneName) {
        if (isTransitioning) return;
        StartCoroutine(TransitionRoutine(GameState.Combat, worldSceneName, CombatHudSceneName));
    }
    public void StartSubMode(string subWorldSceneName, string subHudSceneName = null) {
        if (isTransitioning) return;
        StartCoroutine(TransitionRoutine(GameState.SubMode, subWorldSceneName, subHudSceneName));
    }

    // --- Initialization & Scene Transition ---
    private void Init() {
        SetState(GameState.Loading);
        SetLoadingUI(true);
        GameCatalog.Instance.InitializeFromResources("GameData");

        if (SceneManager.sceneCount == 1)
        {
            GoToLobby();
        }
        else
        {
            SetLoadingUI(false);
        }
    }
    private async Task InitializeGame()
    {
        try
        {
            await GameCatalog.Instance.InitAsync("Prefabs");
        }
        catch (Exception e)
        {
            Debug.LogError($"[GameManager] Gagal memuat GameCatalog: {e}");
        }
        Init();
    }

    private IEnumerator TransitionRoutine(GameState targetState, string targetWorldScene, string targetHudScene) {
        isTransitioning = true;

        // 1. Masuk ke state Loading dulu (JANGAN targetState sebelum scene siap)
        SetState(GameState.Loading);
        SetLoadingUI(true);

        // 2. Unload World / Lobby scene sebelumnya
        if (!string.IsNullOrEmpty(activeWorldScene) && SceneManager.GetSceneByName(activeWorldScene).isLoaded)
        {
            yield return SceneManager.UnloadSceneAsync(activeWorldScene);
            activeWorldScene = null;
        }

        // 3. Kelola HUD secara dinamis (mendukung CombatHUD maupun SubModeHUD)
        if (!string.IsNullOrEmpty(activeHudScene) && activeHudScene != targetHudScene)
        {
            if (SceneManager.GetSceneByName(activeHudScene).isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(activeHudScene);
            }
            activeHudScene = null;
        }

        if (!string.IsNullOrEmpty(targetHudScene) && !SceneManager.GetSceneByName(targetHudScene).isLoaded)
        {
            yield return SceneManager.LoadSceneAsync(targetHudScene, LoadSceneMode.Additive);
            activeHudScene = targetHudScene;
        }

        // 4. Load World / Lobby scene baru secara Additive
        if (!string.IsNullOrEmpty(targetWorldScene))
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync(targetWorldScene, LoadSceneMode.Additive);
            while (loadOp != null && !loadOp.isDone)
            {
                yield return null;
            }

            Scene newScene = SceneManager.GetSceneByName(targetWorldScene);
            if (newScene.IsValid())
            {
                SceneManager.SetActiveScene(newScene);
            }
            activeWorldScene = targetWorldScene;
        }

        // 5. Semua scene sudah siap -> matikan loading UI dan tembakkan targetState
        isTransitioning = false;
        SetLoadingUI(false);
        SetState(targetState);
    }
    private void SetState(GameState newState) {
        if (CurrentState == newState) return;
        CurrentState = newState;
        OnStateChanged?.Invoke(newState);
    }
    private void SetLoadingUI(bool isActive) {
        if (loadingScreenUI != null) loadingScreenUI.SetActive(isActive);
    }
}

public enum GameState
{
    Bootstrap,
    Lobby,
    Combat,
    SubMode,
    Loading
}
