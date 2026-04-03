using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SolarSystemEditor : IHaveUniverse
{
    [Header("Prefabs")]
    public GameObject PrototypeItem;

    public RectTransform PrototypesParent;
    public RectTransform PrototypesList;
    public Button AddPrototypeButton;
    public TMP_InputField PrototypeInput;

    public TextMeshProUGUI ErrorCount;
    public Button SaveButton;

    string SelectedPrototype = "";
    readonly Dictionary<string, PrototypeItem> PrototypeItems = new();

    void OnEnable()
    {
        Universe = new(new UnityEntityRaycaster())
        {
            LockCursorAfterResumed = false
        };
        
        Universe.CreateUniverse();

        AddPrototypes();
    }

    void Update()
    {
        UpdateControls();
        Universe.SelectionManager.Update();

        UpdateEditor();
    }

    void UpdateEditor()
    {
        UpdatePrototypeSelections();
        UpdatePrototypeErrors();
        UpdatePrototypeInput();
        ProcessTabbingBetweenInputFields();
    }

    public void SavePrototypes()
    {
        PrototypesManager.SavePrototypes();
        Universe.ReloadUniverse();
    }

    ///////////////////// PROTOTYPES \\\\\\\\\\\\\\\\\\\\\\

    void AddPrototypes()
    {
        foreach (WorldPrototype worldPrototype in PrototypesManager.GetPrototypes<WorldPrototype>())
        {
            AddPrototype(worldPrototype);
        }

        SortPrototypes();
        // UpdateAttributeOptions();
        UpdatePrototypeListSize();
    }

    public void AddPrototype()
    {
        string sPrototypeName = PrototypeInput.text;
        if (PrototypesManager.AddPrototype(sPrototypeName, typeof(WorldPrototype), out Prototype prototype))
        {
            AddPrototype(prototype);

            SortPrototypes();
            // UpdateAttributeOptions();
            UpdatePrototypeListSize();
        }
    }

    void AddPrototype(Prototype prototype)
    {
        PrototypeItem prototypeItem = Instantiate(PrototypeItem, PrototypesList).GetComponent<PrototypeItem>();
        prototypeItem.Initialize(prototype, null, PrototypesManager);

        prototypeItem.DeleteButton.onClick.AddListener(() => RemovePrototype(prototypeItem));

        PrototypeItems.Add(prototype.Name, prototypeItem);
    }

    void RemovePrototype(PrototypeItem prototypeItem)
    {
        if (PrototypesManager.RemovePrototype(prototypeItem.Prototype.Name))
        {
            Destroy(prototypeItem.gameObject);
            PrototypeItems.Remove(prototypeItem.Prototype.Name);

            // UpdateAttributeOptions(); 
            UpdatePrototypeListSize();
        }
    }

    void UpdatePrototypeSelections()
    {
        if (Universe.Worlds.ContainsKey(SelectedPrototype) || SelectedPrototype == "")
        {
            SelectedPrototype = SelectionManager.SelectedBody != null ? SelectionManager.SelectedBody.Name : "";
        }

        foreach (var (sPrototypeName, prototypeItem) in PrototypeItems)
        {
            if (prototypeItem.CheckSelected(SelectedPrototype == sPrototypeName))
            {
                if (SelectedPrototype == sPrototypeName)
                {
                    SelectedPrototype = "";
                    SelectionManager.SetSelectedBody(null);                    
                }
                else
                {
                    SelectedPrototype = sPrototypeName;
                    SelectionManager.SetSelectedBody(Universe.Worlds.TryGetValue(SelectedPrototype, out World world) ? world : null);
                }
            }
        }

        foreach (var (sEntityPrototypeName, entityPrototypeItem) in PrototypeItems)
        {
            if (entityPrototypeItem.UpdateSelection(SelectedPrototype == sEntityPrototypeName))
            {
                UpdatePrototypeListSize();
            }
        }
    }

    void SortPrototypes()
    {
        List<PrototypeItem> aPrototypes = PrototypeItems.Values.ToList();
        aPrototypes.Sort((a, b) => a.Prototype.Name.CompareTo(b.Prototype.Name));

        for (int i = 0; i < aPrototypes.Count; i++)
        {
            aPrototypes[i].transform.SetSiblingIndex(i);
        }
    }

    void UpdatePrototypeInput()
    {
        AddPrototypeButton.interactable = PrototypeInput.text.Length > 0 && !PrototypeItems.ContainsKey(PrototypeInput.text);
    }

    void UpdatePrototypeListSize()
    {
        PrototypesParent.gameObject.SetActive(false);

        float fHeight = 0;
        foreach (var (sEntityPrototypeName, entityPrototypeItem) in PrototypeItems)
        {
            if (!entityPrototypeItem.gameObject.activeSelf) { continue; }

            fHeight += entityPrototypeItem.GetHeight(SelectedPrototype == sEntityPrototypeName);
        }

        PrototypesList.sizeDelta = new(PrototypesList.sizeDelta.x, fHeight);

        PrototypesParent.gameObject.SetActive(true);
    }

    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\

    void UpdatePrototypeErrors()
    {
        int nTotalErrorCount = 0;

        foreach (var (sPrototypeName, prototypeItem) in PrototypeItems)
        {
            int nPrototypeErrorCount = 0;

            nPrototypeErrorCount += prototypeItem.UpdateErrors(SelectedPrototype == sPrototypeName, nPrototypeErrorCount > 0);
            nTotalErrorCount += nPrototypeErrorCount;

            prototypeItem.ErrorCount = nPrototypeErrorCount;
        }

        SaveButton.interactable = nTotalErrorCount == 0;
        ErrorCount.gameObject.SetActive(nTotalErrorCount > 0);
        ErrorCount.text = nTotalErrorCount == 1 ? nTotalErrorCount + " Error" : nTotalErrorCount + " Errors";
    }

    void ProcessTabbingBetweenInputFields()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {       
            Selectable next = EventSystem.current.currentSelectedGameObject?.GetComponent<Selectable>().FindSelectableOnDown();

            if (next != null) {
                            
                if (next.TryGetComponent(out TMP_InputField inputfield)) 
                {
                    inputfield.OnPointerClick(new PointerEventData(EventSystem.current));  //if it's an input field, also set the text caret
                }
                            
                EventSystem.current.SetSelectedGameObject(next.gameObject, new BaseEventData(EventSystem.current));
            }
        }
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    PrototypesManager PrototypesManager => Universe.PrototypesManager;
    SelectionManager SelectionManager => Universe.SelectionManager;
}
