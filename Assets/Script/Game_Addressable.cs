using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class Game_Addressable : MonoBehaviour {
    public static Game_Addressable Instance;
    private Dictionary<AssetReference, AsyncOperationHandle> _loadedHandles = new();
    private void Awake() {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }
    public async Task<Char_Runtime> Initialize(Char_Data data) {
        var runtime = new Char_Runtime();
        runtime.Data = data;
        runtime.Stats = new Char_Stats();
        runtime.Stats.Initialize(data.Base);
        // Jika karakter punya banyak ability, load secara paralel agar lebih cepat
        var loadTasks = new List<Task<AbilityData>>();
        foreach (var abilityRef in data.Abilities) {
            loadTasks.Add(LoadAbility(abilityRef));
        }
        // Tunggu semua ability selesai di-load bersamaan
        AbilityData[] loadedAbilities = await Task.WhenAll(loadTasks);
        for (int i = 0; i < loadedAbilities.Length; i++) {
            if (loadedAbilities[i] != null){
                runtime.Ability.Abilities[i] = new AbilityRuntime(loadedAbilities[i], runtime);
            }
        }
        return runtime;
    }
    public async Task<AbilityData> LoadAbility(AssetReferenceT<AbilityData> reference) {
        // Cek apakah asset ini sudah pernah di-load sebelumnya
        if (_loadedHandles.TryGetValue(reference, out var existingHandle)) {
            // Jika masih proses loading, tunggu sampai selesai
            if (!existingHandle.IsDone)
                await existingHandle.Task;
            return existingHandle.Result as AbilityData;
        }
        // Jika belum pernah di-load, mulai proses load
        var handle = reference.LoadAssetAsync();
        _loadedHandles[reference] = handle;
        await handle.Task;
        if (handle.Status == AsyncOperationStatus.Succeeded) {
            return handle.Result;
        }
        Debug.LogError($"Gagal memuat AbilityData: {reference.RuntimeKey}");
        return null;
    }
    // Panggil fungsi ini saat ganti level / karakter tidak lagi dipakai
    public void ReleaseAbility(AssetReferenceT<AbilityData> reference) {
        if (_loadedHandles.TryGetValue(reference, out var handle)) {
            Addressables.Release(handle);
            _loadedHandles.Remove(reference);
        }
    }
}

public class GameAsset {
    Dictionary<object, object> cache = new();
    public async Task<T> Load<T>(AssetReferenceT<T> reference) where T : Object
    {
        if (cache.TryGetValue(reference.RuntimeKey, out var obj)) {
            return (T)obj;
        }
        var handle = reference.LoadAssetAsync();
        var result = await handle.Task;
        cache[reference.RuntimeKey] = result;
        return result;
    }
}