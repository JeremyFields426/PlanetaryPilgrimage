using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PrototypesEditor : IHaveUniverse
{
    [Header("Prefabs")]
    public GameObject PrototypeItem;
    public GameObject PrototypeTab;

    [Header("Components")]
    public RectTransform PrototypeTabs;
    public TMP_Dropdown PrototypeDropDown;
    public RectTransform PrototypesParent;
    public RectTransform PrototypesList;
    public Button AddPrototypeButton;
    public TMP_InputField PrototypeInput;

    public TMP_Dropdown PropertyDropdown;
    public RectTransform PropertiesParent;
    public RectTransform PropertiesList;
    public Button AddPropertyButton;

    public TextMeshProUGUI ErrorCount;
    public Button SaveButton;

    string SelectedPrototype = "";
    readonly HashSet<string> SelectedProperties = new();
    readonly Dictionary<string, PrototypeItem> PrototypeItems = new();
    readonly Dictionary<string, PrototypeItem> PropertyPrototypeItems = new();
    readonly Dictionary<string, Button> PrototypeTabItems = new();

    void OnEnable()
    {
        Universe = new(new UnityEntityRaycaster())
        {
            LockCursorAfterResumed = false
        };

        System.Diagnostics.Stopwatch Stopwatch = new();
        Stopwatch.Start();

        CacheAnimationAttributeOptions();

        Debug.Log("Prototypes Manager took " + Stopwatch.ElapsedMilliseconds + "ms.");

        AddPrototypes();

        Debug.Log("AddPrototypes() took " + Stopwatch.ElapsedMilliseconds + "ms.");

        AddPrototypeTabs();

        Stopwatch.Stop();
        Debug.Log("Prototypes Editor took " + Stopwatch.ElapsedMilliseconds + "ms.");
    }

    void Update()
    {
        UpdatePrototypeSelections();
        UpdatePropertySelections();

        UpdatePrototypeErrors();

        UpdatePrototypeInput();

        ProcessTabbingBetweenInputFields();
    }

    ///////////////////// PROTOTYPES \\\\\\\\\\\\\\\\\\\\\\

    void CacheAnimationAttributeOptions()
    {
        AssetController assetController = FindAnyObjectByType<AssetController>();
        if (assetController == null) { return; }

        HashSet<string> aAnimationAttributeOptions = new();
        foreach (GameObject prefab in assetController.Prefabs.Values)
        {
            foreach (Animation animation in prefab.GetComponentsInChildren<Animation>())
            {
                foreach (AnimationState state in animation)
                {
                    aAnimationAttributeOptions.Add(state.name);
                }
            }
        }
        PrototypesManager.AnimationAttributeOptions.AddRange(aAnimationAttributeOptions);
        PrototypesManager.AnimationAttributeOptions.Sort();
    }

    void AddPrototypeTabs()
    {
        PrototypeDropDown.AddOptions(PrototypesManager.PrototypeTypes);

        List<string> aTabOptions = new() { "All", "Error" };
        aTabOptions.AddRange(PrototypesManager.PrototypeTypes);
        foreach (string sPrototypeType in aTabOptions)
        {
            GameObject item = Instantiate(PrototypeTab, PrototypeTabs);
            item.GetComponentInChildren<TextMeshProUGUI>().text = sPrototypeType.Replace("Prototype", "").Replace("Building", "");
            item.GetComponentInChildren<Button>().onClick.AddListener(() => UpdateFilter(sPrototypeType));
            item.GetComponentInChildren<Button>().interactable = sPrototypeType != "All";

            if (sPrototypeType == "All")
            {
                RectTransform transform = item.GetComponent<RectTransform>();
                transform.sizeDelta = new(72, transform.sizeDelta.y);
            }

            PrototypeTabItems.Add(sPrototypeType, item.GetComponentInChildren<Button>());
        }
    }

    void AddPrototypes()
    {
        foreach (var (sPrototypeName, prototype) in PrototypesManager.Prototypes)
        {
            AddPrototype(prototype);
        }

        SortPrototypes();
        UpdateAttributeOptions();
        UpdatePrototypeListSize();

        AddPrototypeButton.onClick.RemoveAllListeners();
        AddPrototypeButton.onClick.AddListener(AddPrototype);

        SaveButton.onClick.RemoveAllListeners();
        SaveButton.onClick.AddListener(PrototypesManager.SavePrototypes);
        SaveButton.onClick.AddListener(PrototypesManager.SaveAttributeOptions);
    }

    void AddPrototype()
    {
        string sPrototypeName = PrototypeInput.text;
        string sPrototypeType = PrototypeDropDown.options[PrototypeDropDown.value].text;
        if (PrototypesManager.AddPrototype(sPrototypeName, Type.GetType(sPrototypeType), out Prototype prototype))
        {
            AddPrototype(prototype, true);

            SortPrototypes();
            UpdateAttributeOptions();
            UpdatePrototypeListSize();
        }
    }

    void AddPrototype(Prototype prototype, bool bChangeFilter = false)
    {
        PrototypeItem prototypeItem = Instantiate(PrototypeItem, PrototypesList).GetComponent<PrototypeItem>();
        prototypeItem.Initialize(prototype, null, PrototypesManager);

        prototypeItem.DeleteButton.onClick.AddListener(() => RemovePrototype(prototypeItem));

        PrototypeItems.Add(prototype.Name, prototypeItem);

        if (bChangeFilter)
        {
            UpdateFilter(prototype.GetType().ToString(), false);
        }
    }

    void RemovePrototype(PrototypeItem prototypeItem)
    {
        if (PrototypesManager.RemovePrototype(prototypeItem.Prototype.Name))
        {
            Destroy(prototypeItem.gameObject);
            PrototypeItems.Remove(prototypeItem.Prototype.Name);

            UpdatePropertyOptions();
            UpdateAttributeOptions(); 
            UpdatePrototypeListSize();
        }
    }

    void UpdatePrototypeSelections()
    {
        foreach (var (sPrototypeName, prototypeItem) in PrototypeItems)
        {
            if (prototypeItem.CheckSelected(SelectedPrototype == sPrototypeName))
            {
                if (SelectedPrototype == sPrototypeName)
                {
                    SelectedPrototype = "";
                    AddProperties(null);
                }
                else
                {
                    SelectedPrototype = sPrototypeName;
                    AddProperties(prototypeItem.Prototype);
                }
            }
        }

        foreach (var (sEntityPrototypeName, entityPrototypeItem) in PrototypeItems)
        {
            if (entityPrototypeItem.UpdateSelection(SelectedPrototype == sEntityPrototypeName))
            {
                UpdatePrototypeListSize();
                UpdatePropertyOptions();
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

    ///////////////////// PROPERTIES \\\\\\\\\\\\\\\\\\\\\\
    
    void AddProperties(Prototype prototype)
    {
        foreach (PrototypeItem propertyPrototypeItem in PropertyPrototypeItems.Values)
        {
            Destroy(propertyPrototypeItem.gameObject);
        }

        PropertyPrototypeItems.Clear();

        if (prototype == null)
        {
            return;
        }

        foreach (PropertyPrototype propertyPrototype in prototype.Properties.Values)
        {
            AddProperty(prototype, propertyPrototype);
        }

        UpdatePropertyOptions();
        UpdatePropertyPrototypeListSize();

        AddPropertyButton.onClick.RemoveAllListeners();
        AddPropertyButton.onClick.AddListener(() => AddPropertyPrototype(prototype));
    }

    void AddPropertyPrototype(Prototype prototype)
    {
        string sPropertyType = PropertyDropdown.options[PropertyDropdown.value].text;
        if (PrototypesManager.AddPropertyPrototype(prototype.Name, sPropertyType, out PropertyPrototype propertyPrototype))
        {
            AddProperty(prototype, propertyPrototype);

            UpdatePropertyOptions();
            UpdatePropertyPrototypeListSize();
        }
    }

    void AddProperty(Prototype prototype, PropertyPrototype propertyPrototype)
    {
        PrototypeItem propertyPrototypeItem = Instantiate(PrototypeItem, PropertiesList).GetComponent<PrototypeItem>();
        propertyPrototypeItem.Initialize(
            prototype, propertyPrototype, PrototypesManager
        );

        propertyPrototypeItem.ResetButton.onClick.AddListener(() => ResetProperty(prototype, propertyPrototypeItem));
        propertyPrototypeItem.DeleteButton.onClick.AddListener(() => RemoveProperty(prototype, propertyPrototypeItem));

        PropertyPrototypeItems.Add(propertyPrototype.GetType().ToString(), propertyPrototypeItem);
    }

    void RemoveProperty(Prototype prototype, PrototypeItem propertyPrototypeItem)
    {
        if (PrototypesManager.RemovePropertyPrototype(prototype.Name, propertyPrototypeItem.PropertyPrototype.GetType().ToString()))
        {
            Destroy(propertyPrototypeItem.gameObject);

            PropertyPrototypeItems.Remove(propertyPrototypeItem.PropertyPrototype.GetType().ToString());

            UpdatePropertyOptions();
            UpdatePropertyPrototypeListSize();
        }
    }

    void ResetProperty(Prototype prototype, PrototypeItem propertyPrototypeItem)
    {
        RemoveProperty(prototype, propertyPrototypeItem);

        if (PrototypesManager.AddPropertyPrototype(prototype.Name, propertyPrototypeItem.PropertyPrototype.GetType().ToString(), out PropertyPrototype propertyPrototype))
        {
            AddProperty(prototype, propertyPrototype);
            UpdatePropertyOptions();
        }
    }

    void UpdatePropertySelections()
    {
        foreach (var (sPropertyType, propertyPrototypeItem) in PropertyPrototypeItems)
        {
            if (propertyPrototypeItem.CheckSelected(SelectedProperties.Contains(sPropertyType)))
            {
                if (SelectedProperties.Contains(sPropertyType))
                {
                    SelectedProperties.Remove(sPropertyType);
                }
                else
                {
                    SelectedProperties.Add(sPropertyType);
                }
            }
        }

        foreach (var (sPropertyType, propertyPrototypeItem) in PropertyPrototypeItems)
        {
            if (propertyPrototypeItem.UpdateSelection(SelectedProperties.Contains(sPropertyType)))
            {
                UpdatePropertyPrototypeListSize();
            }
        }
    }

    void UpdatePropertyPrototypeListSize()
    {
        PropertiesParent.gameObject.SetActive(false);

        float fHeight = 0;
        foreach (var (sPropertyPrototypeName, propertyPrototypeItem) in PropertyPrototypeItems)
        {
            fHeight += propertyPrototypeItem.GetHeight(SelectedProperties.Contains(sPropertyPrototypeName));
        }

        PropertiesList.sizeDelta = new(PropertiesList.sizeDelta.x, fHeight);

        PropertiesParent.gameObject.SetActive(true);
    }

    void UpdatePropertyOptions()
    {
        PropertyDropdown.ClearOptions();

        if (SelectedPrototype != "")
        {
            List<string> aOptions = new();
            foreach (string sPropertyType in PrototypesManager.PropertyPrototypeTypes)
            {
                if (!PropertyPrototypeItems.ContainsKey(sPropertyType))
                {
                    aOptions.Add(sPropertyType);
                }
            }

            PropertyDropdown.AddOptions(aOptions);
        }

        AddPropertyButton.interactable = PropertyDropdown.options.Count > 0;
    }

    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\

    void UpdatePrototypeErrors()
    {
        int nTotalErrorCount = 0;

        foreach (var (sPrototypeName, prototypeItem) in PrototypeItems)
        {
            int nPrototypeErrorCount = 0;

            foreach (var (sPropertyType, propertyPrototype) in prototypeItem.Prototype.Properties)
            {
                if (SelectedPrototype == sPrototypeName && PropertyPrototypeItems.TryGetValue(sPropertyType.ToString(), out PrototypeItem propertyPrototypeItem))
                {
                    nPrototypeErrorCount += propertyPrototypeItem.UpdateErrors(SelectedProperties.Contains(sPropertyType.ToString()));
                }
                else
                {
                    TypeUtils.GetAttributes(propertyPrototype, new(), out List<ObjectAttribute> aAttributes);

                    foreach (ObjectAttribute attribute in aAttributes)
                    {
                        bool bIsValid = attribute.Value != null;
                        if (!bIsValid)
                        {
                            nPrototypeErrorCount++;
                        }
                    }
                }
            }

            nPrototypeErrorCount += prototypeItem.UpdateErrors(SelectedPrototype == sPrototypeName, nPrototypeErrorCount > 0);
            nTotalErrorCount += nPrototypeErrorCount;

            prototypeItem.ErrorCount = nPrototypeErrorCount;
        }

        SaveButton.interactable = nTotalErrorCount == 0;
        ErrorCount.gameObject.SetActive(nTotalErrorCount > 0);
        ErrorCount.text = nTotalErrorCount == 1 ? nTotalErrorCount + " Error" : nTotalErrorCount + " Errors";
    }

    void UpdateAttributeOptions()
    {
        foreach (PrototypeItem entityPrototypeItem in PrototypeItems.Values)
        {
            entityPrototypeItem.UpdateAttributeOptions();
        }

        foreach (PrototypeItem propertyPrototypeItem in PropertyPrototypeItems.Values)
        {
            propertyPrototypeItem.UpdateAttributeOptions();
        }
    }

    public void UpdateFilter(string sPrototypeType, bool bChangeFromAll = true)
    {
        string sCurrentSelection = "";
        foreach (var (sKey, prototypeTab) in PrototypeTabItems)
        {
            if (!prototypeTab.interactable)
            {
                sCurrentSelection = sKey;
                break;
            }
        }

        if (!bChangeFromAll && sCurrentSelection == "All")
        {
            return;
        }

        foreach (var (sKey, prototypeTab) in PrototypeTabItems)
        {
            prototypeTab.interactable = sPrototypeType != sKey;
        }

        foreach (PrototypeItem prototypeItem in PrototypeItems.Values)
        {
            bool bIncludePrototype = sPrototypeType == "All" ||
                (sPrototypeType == "Error" && prototypeItem.ErrorCount > 0) ||
                (sPrototypeType != "Error" && prototypeItem.Prototype.GetType().ToString() == sPrototypeType);

            prototypeItem.gameObject.SetActive(bIncludePrototype);
        }

        for (int i = 0; i < PrototypeDropDown.options.Count; i++)
        {
            if (PrototypeDropDown.options[i].text == sPrototypeType)
            {
                PrototypeDropDown.value = i;
                break;
            }
        }

        UpdatePrototypeListSize();

        SelectedPrototype = "";
        AddProperties(null);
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
}
