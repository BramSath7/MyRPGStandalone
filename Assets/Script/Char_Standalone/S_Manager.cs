using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public class Standalone_Manager : MonoBehaviour {
    public static Standalone_Manager Instance;
    [Header("Cutscene")]
    public List<CutsceneEntry> Cutscenes = new();
    public PlayableDirector Director;
    private PlayableDirector activeDirector;
    private string currentPlayingID;
    [Header("Players")]
    public Object_Character LoadedObject;
    public Unit LoadedRuntime;
    public A_Inventory Inventory = new();
    [Header("Spawning")]
    public GameObject Prefab;
    public Transform SpawnPos;
    [Header("Audio & Quest")]
    public AudioSource Aud;
    private List<string> discoveredZone = new();
    private void Awake() {
        Instance = this;
        Director = GetComponent<PlayableDirector>();
        Aud = GetComponent<AudioSource>();
    }
    private void OnEnable() {
        GameNotify.OnCutsceneRequested += PlayCutscene;
    }
    private void OnDisable() {
        GameNotify.OnCutsceneRequested -= PlayCutscene;
    }
    public void StartGame(Unit data) {
        Inventory.Init();
        Inventory.AddItem("Coin", new ItemCollection {
            Name = "Coin",
            Icon = GameCatalog.Instance.GetAsset<Sprite>("Icons/Currency_Coin"),
            Current = 500,
            Limit = 5000000
        });
        var prefab = GameCatalog.Instance.GetPrefab("Prop_Item");
        Inventory.AddItem("Bread", new Item_Combat(prefab) {
            Name = "Bread",
            Type = Item_Combat_Type.Bread,
            Icon = GameCatalog.Instance.GetAsset<Sprite>("Icons/Consumable_Bread"),
            Current = 5,
            Limit = 100
        });
        // Create Char Runtime
        LoadedRuntime = data;
        LoadedRuntime.IsPlayer = true;
        GameObject obj = Instantiate(Prefab, SpawnPos.position, Quaternion.identity);
        LoadedObject = obj.GetComponent<Object_Character>();
        GameNotify.LoadGame();
        //
        if (Director != null && Director.playableAsset != null) {
            BindRuntimeObjects(Director);
            GameNotify.OpenUI("Cutscene");
            Director.stopped -= OnIntroDirectorStopped;
            Director.stopped += OnIntroDirectorStopped;
            Director.Play();
        } 
        else { BeginGameplay(); }
    }
    private void OnIntroDirectorStopped(PlayableDirector director) {
        Director.stopped -= OnIntroDirectorStopped;
        BeginGameplay();
    }
    private void BeginGameplay() {
        if (LoadedObject != null) {
            LoadedObject.BindObject(LoadedRuntime);
            Game_Camera.Instance?.SetTarget(LoadedObject.transform);
            LoadedObject.gameObject.SetActive(true);
        }
        GameNotify.OpenUI("Combat");

        Combat_UI.instance?.Bind(LoadedRuntime);
        // 
        LoadedRuntime.OnCombatStart();
        LoadedObject.OnCombatStart();
        //
        //Game_Quest.Instance?.StartQuest(SampleQuest);
    }
    //
    private void OnStarted(Quest q) {
        Debug.Log($"Quest {q.Title} dimulai");
    }
    //
    public void AddDiscoverZone(string id) {
        if (!discoveredZone.Contains(id)) {  discoveredZone.Add(id); }
    }
    public bool HasDiscoverZone(string id) => discoveredZone.Contains(id);
    //
    public void PlayCutscene(string id) {
        PlayableDirector targetDirector = null;
        int index = Cutscenes.FindIndex(c => c.CutsceneID == id);
        if (index != -1 && Cutscenes[index].director != null) {
            targetDirector = Cutscenes[index].director;
        }
        else if (Director != null && GameCatalog.Instance != null) {
            PlayableAsset timeline = GameCatalog.Instance.GetAsset<PlayableAsset>(id);
            if (timeline != null) {
                Director.playableAsset = timeline;
                targetDirector = Director;
            }
        }
        if (targetDirector == null) {
            Debug.LogWarning($"[Standalone_Manager] Cutscene '{id}' tidak ditemukan.");
            GameNotify.EndCutscene(id);
            return;
        }
        if (activeDirector != null && activeDirector.state == PlayState.Playing) {
            activeDirector.stopped -= OnDirectorStopped;
            activeDirector.Stop();
        }
        currentPlayingID = id;
        activeDirector = targetDirector;
        BindRuntimeObjects(targetDirector);
        GameNotify.OpenUI("Cutscene");
        targetDirector.stopped -= OnDirectorStopped;
        targetDirector.stopped += OnDirectorStopped;
        targetDirector.Play();
    }
    private void OnDirectorStopped(PlayableDirector director) {
        Director.stopped -= OnDirectorStopped;
        string finishedID = currentPlayingID;
        currentPlayingID = null;
        activeDirector = null;
        GameNotify.OpenUI("Combat");
        GameNotify.EndCutscene(finishedID);
    }
    private void BindRuntimeObjects(PlayableDirector targetDirector) {
        if (targetDirector == null || targetDirector.playableAsset == null) return;
        foreach (var output in targetDirector.playableAsset.outputs) {
            TrackAsset track = output.sourceObject as TrackAsset;
            if (track == null) continue;
            bool isInsidePlayerGroup = track.parent != null && track.parent.name == "Player Track";
            // 1. Track Activation paling atas (di luar Group Player Track) -> Main Camera
            if (track is ActivationTrack && !isInsidePlayerGroup)            {
                if (Camera.main != null)                {
                    targetDirector.SetGenericBinding(output.sourceObject, Camera.main.gameObject);
                }
            }
            // 2. Track di dalam Group "Player Track" -> LoadedObject (Player)
            else if (isInsidePlayerGroup && LoadedObject != null)            {
                if (track is ActivationTrack)                {
                    targetDirector.SetGenericBinding(output.sourceObject, LoadedObject.gameObject);
                }
                else if (track is AnimationTrack)                {
                    Animator playerAnim = LoadedObject.GetComponentInChildren<Animator>();
                    if (playerAnim != null)                    {
                        targetDirector.SetGenericBinding(output.sourceObject, playerAnim);
                    }
                }
            }
        }
    }
}
[System.Serializable]
public struct CutsceneEntry {
    public string CutsceneID;
    public PlayableDirector director;
}