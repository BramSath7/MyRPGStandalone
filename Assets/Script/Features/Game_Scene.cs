using System.Collections.Generic;
using UnityEngine;

public class Game_Scene : MonoBehaviour
{
    public static Game_Scene Instance;
    public List<GridMap> Maps = new();
    public string starting;
    public GridMap CurrentMap { get; private set;  }
    private readonly Dictionary<string, GridMap> mapLookup = new();
    //
    private string LastOutdoorMapID;
    private Vector2 LastOutdoorPos;
    public bool HasSavedOutdoorPos;
    //
    public event System.Action<GridMap> OnMapChanged;
    private void Awake() {
        Instance = this;
        mapLookup.Clear();
        foreach (var map in Maps) {
            if (string.IsNullOrEmpty(map.MapID) || map.GridRoot == null) continue;
            mapLookup[map.MapID] = map;
            map.GridRoot.SetActive(false);
        }
    }
    private void Start() {
        if (!string.IsNullOrEmpty(starting)) {
            ChangeMap(starting);
        } else if (Maps.Count> 0) { ChangeMap(Maps[0].MapID); }
    }
    public void ChangeMap(string target, Transform playerObj = null, Vector2? customPos = null) {
        if (!mapLookup.TryGetValue(target, out var next)) {
            return;
        }
        Transform player = playerObj;
        if (CurrentMap != null && CurrentMap.Environment == MapEnvi.Outdoor && next.Environment == MapEnvi.Indoor) {
            LastOutdoorMapID = CurrentMap.MapID;
            if (player != null)
            {
                LastOutdoorPos = player.position;
                HasSavedOutdoorPos = true;
            }
        }
        if (CurrentMap != null && CurrentMap.GridRoot != null) {
            CurrentMap.GridRoot.SetActive(false);
            if (CurrentMap.EnviLighting != null) CurrentMap.EnviLighting.SetActive(false);
        }
        next.GridRoot.SetActive(true);
        if (CurrentMap.EnviLighting != null) CurrentMap.EnviLighting.SetActive(true);
        CurrentMap = next;
        if (player != null) {
            Vector2 targetPos;
            if (customPos.HasValue) {
                targetPos = customPos.Value;
            }
            else if (next.Environment == MapEnvi.Outdoor) {
                targetPos = LastOutdoorPos;
                HasSavedOutdoorPos = false;
            }
            else {
                targetPos = next.SpawnPoint != null ? (Vector2)next.SpawnPoint.position : Vector2.zero;
            }
            MovePlayerTo(player, targetPos);
        }
        if (Game_Camera.Instance != null) {
            Game_Camera.Instance.SetRange(next.CamMinRange, next.CamMaxRange);
            if (player != null) {
                Game_Camera.Instance.SetTarget(player, true);
            }
        }
        OnMapChanged?.Invoke(CurrentMap);
    }
    public void ExitToLastOutdoor(Transform player = null) {
        if (!string.IsNullOrEmpty(LastOutdoorMapID)) {
            ChangeMap(LastOutdoorMapID, player);
        }
    }
    private Transform GetPlayerTransform(Transform provided) {
        if (provided != null) return provided;
        var charObj = FindFirstObjectByType<Object_Character>();
        return (charObj != null && charObj.IsPlayer) ? charObj.transform : null;
    }
    private void MovePlayerTo(Transform player, Vector2 targetPos) {
        if (player.TryGetComponent<Rigidbody2D>(out var rb)) {
            rb.position = targetPos;
            rb.linearVelocity = Vector2.zero;
        }
        player.position = targetPos;
        if (player.TryGetComponent<Object_Character>(out var u)) {
            u.Runtime.CurrentPos = targetPos;
        }
    }
}

[System.Serializable]
public class GridMap {
    public string MapID;
    public MapEnvi Environment;
    public GameObject GridRoot;
    public Vector2 CamMinRange = new(-10f, -10f);
    public Vector2 CamMaxRange = new(10f, 10f);
    public Transform SpawnPoint;
    public GameObject EnviLighting;
}
public enum MapEnvi { Outdoor, Indoor }