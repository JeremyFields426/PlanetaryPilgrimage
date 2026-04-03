using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SaveLoadMenu : MonoBehaviour
{
    [Header("Controllers")]
    public IHaveUniverse UniverseController;
    public AssetController AssetController;

    [Header("Prefabs")]
    public GameObject SaveLoadItem;
    public CanvasGroup UIElements;

    [Header("Game Objects")]
    public GameObject SaveLoadPanel;
    public GameObject SaveFileList;

    [Header("Settings")]
    public int SaveFileCount = 3;

    readonly Dictionary<string, GameObject> SaveLoadItems = new();

    void OnEnable()
    {
        AssetController = FindAnyObjectByType<AssetController>();        
    }

    void Start()
    {
        for (int i = 1; i <= SaveFileCount; i++)
        {
            GameObject obj = Instantiate(SaveLoadItem, SaveFileList.transform);
            SaveLoadItems.Add("SaveFile" + i, obj);
        }
    }

    void Update()
    {
        if (SaveLoadPanel.gameObject.activeSelf && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseSaveLoadMenu();

            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    public void OpenSaveMenu()
    {
        OpenSaveLoadMenu(true);
    }

    public void OpenLoadMenu()
    {
        OpenSaveLoadMenu(false);
    }

    void OpenSaveLoadMenu(bool bIsSaving)
    {
        SaveLoadPanel.SetActive(true);

        foreach (var (sSaveFileName, item) in SaveLoadItems)
        {
            string sSaveFileFullName = sSaveFileName + ".json";
            string sSaveFilePath = Path.Combine(Application.streamingAssetsPath, "Saves", sSaveFileFullName);

            bool bSaveFileExists = File.Exists(sSaveFilePath);

            Button saveLoadButton = item.transform.Find("Save Load Button").GetComponentInChildren<Button>();
            Button deleteSaveFileButton = item.transform.Find("Delete Button").GetComponentInChildren<Button>();
            TextMeshProUGUI saveFileText = saveLoadButton.transform.Find("Save File Text").GetComponentInChildren<TextMeshProUGUI>();
            RawImage saveFileImage = saveLoadButton.transform.Find("Save File Image").GetComponentInChildren<RawImage>();

            saveFileText.text = bSaveFileExists ? sSaveFileName : sSaveFileName + " (Empty)";

            saveFileImage.gameObject.SetActive(bSaveFileExists);
            if (bSaveFileExists && AssetController.Images.TryGetValue(sSaveFileName, out Texture2D image))
            {
                saveFileImage.texture = image;
            }

            saveLoadButton.interactable = bIsSaving || bSaveFileExists;
            saveLoadButton.onClick.RemoveAllListeners();
            if (bIsSaving)
            {
                saveLoadButton.onClick.AddListener(() => SaveUniverse(sSaveFileName));
            }
            else
            {
                saveLoadButton.onClick.AddListener(() => LoadUniverse(sSaveFileName));
            }

            deleteSaveFileButton.interactable = bSaveFileExists;
            deleteSaveFileButton.onClick.RemoveAllListeners();
            deleteSaveFileButton.onClick.AddListener(() => RemoveSave(sSaveFileName, bIsSaving));
        }
    }

    public void CloseSaveLoadMenu()
    {
        SaveLoadPanel.SetActive(false);
    }

    public void SaveUniverse(string sSaveFileName)
    {
        Universe.SaveUniverse(sSaveFileName);

        string sSaveFileImagePath = Path.Combine(Application.streamingAssetsPath, "Images", "Saves", sSaveFileName + ".png");
        StartCoroutine(CaptureScreen(sSaveFileName, sSaveFileImagePath));
    }

    public void LoadUniverse(string sSaveFileName)
    {
        IHaveUniverse.SaveFileToLoad = sSaveFileName;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void RemoveSave(string sSaveFileName, bool bIsSaving)
    {
        string sSaveFilePath = Path.Combine(Application.streamingAssetsPath, "Saves", sSaveFileName + ".json");

        File.Delete(sSaveFilePath);

        CloseSaveLoadMenu();
        OpenSaveLoadMenu(bIsSaving);
    }

    IEnumerator CaptureScreen(string sImageName, string sImagePath)
    {
        UIElements.alpha = 0;
        yield return new WaitForEndOfFrame();

        ScreenCapture.CaptureScreenshot(sImagePath);

        yield return null;

        AssetController.LoadImage(sImageName, sImagePath, true);
        OpenSaveLoadMenu(true);

        UIElements.alpha = 1;
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    Universe Universe => UniverseController.Universe;
}
