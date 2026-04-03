using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using GLTFast;
using System;
using System.Threading.Tasks;
using UnityEngine.SceneManagement;

public class AssetController : MonoBehaviour
{
    public bool IsModelsLoaded { get; protected set; }
    public float PercentComplete { get; protected set; }

    private readonly string[] SupportedModelExtensions = new string[] { "*.gltf", "*.glb" };
    public Dictionary<string, GltfImport> Models { get; protected set; } = new();

    private readonly string[] SupportedSoundExtensions = new string[] { "*.mp3", "*.wav" };
    public Dictionary<string, AudioClip> Sounds { get; protected set; } = new();

    private readonly string[] SupportedImageExtensions = new string[] { "*.jpg", "*.png", "*.jpeg" };
    public Dictionary<string, Texture2D> Images { get; protected set; } = new();

    public Dictionary<string, GameObject> Prefabs { get; protected set; } = new();

    async void OnEnable()
    {
        if (IsModelsLoaded) { return; }

        DontDestroyOnLoad(gameObject);
        DontDestroyOnLoad(this);

        LoadImages();
        LoadSounds();
        await LoadModels();

        Debug.Log("Assets Loaded.");

        SceneManager.LoadScene("MainScene");
    }

    async Task LoadModels()
    {
        string sPath = Path.Combine(Application.streamingAssetsPath, "Models");

        List<string> aModelPaths = new();
        foreach (string sExtension in SupportedModelExtensions)
        {
            aModelPaths.AddRange(Directory.GetFiles(sPath, sExtension, SearchOption.AllDirectories));
        }

        foreach (string sModelPath in aModelPaths)
        {
            string sModelName = Path.GetFileNameWithoutExtension(sModelPath);
            await LoadModel(sModelName, sModelPath);

            PercentComplete = 0.5f * Models.Count / aModelPaths.Count;
        }

        foreach (string sModelName in Models.Keys)
        {
            await InstantiatePrefabModel(sModelName);

            PercentComplete = 0.5f + 0.5f * Prefabs.Count / Models.Count;
        }

        await Task.Delay(100);

        IsModelsLoaded = true;
    }

    async Task<bool> LoadModel(string sModelName, string sModelPath)
    {
        GltfImport gltf = new();

        if (await gltf.Load(sModelPath))
        {
            Models.Add(sModelName, gltf);
            return true;
        }

        return false;
    }

    async Task InstantiatePrefabModel(string sModelName)
    {
        if (!Models.TryGetValue(sModelName, out GltfImport gltf)) { return; }
        
        GameObject obj = new(sModelName + " Prefab");
        obj.transform.SetParent(transform);

        if (!await gltf.InstantiateMainSceneAsync(obj.transform)) { return; }
        
        Prefabs.Add(sModelName, obj);

        obj.SetActive(false);
    }

    public GameObject InstantiateModel(string sDisplayName, string sModelName)
    {
        if (Prefabs.TryGetValue(sModelName, out GameObject prefab))
        {
            GameObject obj = Instantiate(prefab);
            obj.name = sDisplayName;
            obj.SetActive(true);

            return obj;
        }

        return null;
    }

    void LoadImages()
    {
        string sPath = Path.Combine(Application.streamingAssetsPath, "Images");

        List<string> aImagesPaths = new();
        foreach (string sExtension in SupportedImageExtensions)
        {
            aImagesPaths.AddRange(Directory.GetFiles(sPath, sExtension, SearchOption.AllDirectories));
        }

        foreach (string sImagePath in aImagesPaths)
        {
            string sImageName = Path.GetFileNameWithoutExtension(sImagePath);
            LoadImage(sImageName, sImagePath);
        }
    }

    public void LoadImage(string sImageName, string sImagePath, bool bOverwrite = false)
    {
        if (Images.ContainsKey(sImageName))
        {
            if (!bOverwrite)
            {
                return;
            }

            Images.Remove(sImageName);
        }

        byte[] aImageBytes = File.ReadAllBytes(sImagePath);

        Texture2D texture = new(2, 2);
        texture.LoadImage(aImageBytes);

        Images.Add(sImageName, texture);
    }

    void LoadSounds()
    {
        string sPath = Path.Combine(Application.streamingAssetsPath, "Sounds");

        List<string> aSoundPaths = new();
        foreach (string sExtension in SupportedSoundExtensions)
        {
            aSoundPaths.AddRange(Directory.GetFiles(sPath, sExtension, SearchOption.AllDirectories));
        }

        foreach (string sSoundPath in aSoundPaths)
        {
            string sSoundName = Path.GetFileNameWithoutExtension(sSoundPath);
            string sExtension = Path.GetExtension(sSoundPath);
            StartCoroutine(LoadSound(sSoundName, sSoundPath, sExtension));
        }
    }

    IEnumerator LoadSound(string sSoundName, string sPath, string sExtension)
    {
        UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(sPath, GetAudioTypeFromExtension(sExtension));

        yield return request.SendWebRequest();

        AudioClip clip = DownloadHandlerAudioClip.GetContent(request);

        Sounds.Add(sSoundName, clip);
    }

    AudioType GetAudioTypeFromExtension(string sExtension)
    {
        return sExtension switch
        {
            "mp4" => AudioType.MPEG,
            "mp3" => AudioType.MPEG,
            "wav" => AudioType.WAV,
            _ => AudioType.UNKNOWN,
        };
    }
}