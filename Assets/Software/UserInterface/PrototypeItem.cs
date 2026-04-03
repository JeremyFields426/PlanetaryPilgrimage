using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

class PrototypeItem : MonoBehaviour
{
    PrototypesManager PrototypesManager;

    [HideInInspector] public Prototype Prototype;
    [HideInInspector] public PropertyPrototype PropertyPrototype;

    [Header("Prefabs")]
    public GameObject AttributeItem;
    public GameObject ListAttributeItem;

    [Header("Game Objects")]
    public RectTransform PrototypeTransform;
    public GameObject NameObj;
    public RawImage NameBackground;
    public TextMeshProUGUI NameText;
    public HoveredObject NameHovered;
    public GameObject DeleteButtonObj;
    public Button DeleteButton;
    public GameObject ResetButtonObj;
    public Button ResetButton;
    public GameObject ErrorIconObj;
    public GameObject AttributesListObj;

    [Header("Attribute Colors")]
    public Color NormalColor;
    public Color HoveredColor;
    public Color SelectedColor;
    public Color NormalAttributeColor;
    public Color ErrorAttributeColor;

    float StartingHeight;
    float AttributeItemHeight;
    public int ErrorCount = 0;
    readonly Dictionary<string, AnyInputField> AttributesItems = new();

    public void Initialize(
        Prototype prototype, 
        PropertyPrototype propertyPrototype,
        PrototypesManager manager)
    {
        Prototype = prototype;
        PropertyPrototype = propertyPrototype;
        StartingHeight = GetComponent<RectTransform>().sizeDelta.y;
        AttributeItemHeight = AttributeItem.GetComponent<RectTransform>().sizeDelta.y;

        PrototypesManager = manager;

        NameText.text = PropertyPrototype != null ? PropertyPrototype.GetType().ToString() : Prototype.Name;
        ErrorIconObj.SetActive(false);
    }

    public bool CheckSelected(bool bIsSelected)
    {
        bool bSelectionUpdated = NameHovered.IsHovered && Input.GetMouseButtonUp(0);
        if (bSelectionUpdated)
        {
            bIsSelected = !bIsSelected;
        }

        DeleteButtonObj.SetActive(!bIsSelected);
        ResetButtonObj.SetActive(!bIsSelected);

        if (bIsSelected)
        {
            NameBackground.color = SelectedColor;
        }
        else if (NameHovered.IsHovered)
        {
            NameBackground.color = HoveredColor;
        }
        else
        {
            NameBackground.color = NormalColor;
        }

        return bSelectionUpdated;
    }

    public bool UpdateSelection(bool bIsSelected)
    {
        if ((AttributesListObj.activeSelf && !bIsSelected) ||
            (!AttributesListObj.activeSelf && bIsSelected))
        {
            AttributesListObj.SetActive(bIsSelected);

            AddPrototypeAttributes();
            UpdatePrototypeSize(bIsSelected);

            return true;
        }

        return false;
    }

    public int UpdateErrors(bool bIsSelected, bool bAlreadyHasErrors = false)
    {
        int nPrototypeErrorCount = 0;
        foreach (ObjectAttribute attribute in GetAttributes())
        {
            bool bIsValid = attribute.Value != null;
            if (!bIsValid)
            {
                nPrototypeErrorCount++;
            }

            if (!AttributesItems.TryGetValue(attribute.DisplayName, out AnyInputField inputField)) { continue; }

            if (inputField.NameBackground.color != Color.green)
            {
                if (!bIsValid)
                {
                    inputField.NameBackground.color = ErrorAttributeColor;
                }
                else
                {
                    inputField.NameBackground.color = NormalAttributeColor;
                }
            }
        }

        ErrorIconObj.SetActive(!bIsSelected && (bAlreadyHasErrors || nPrototypeErrorCount > 0));

        return nPrototypeErrorCount;
    }

    void AddPrototypeAttributes()
    {
        if (AttributesItems.Count > 0) { return; }

        AttributesItems.Clear();
        foreach (ObjectAttribute attribute in GetAttributes())
        {
            GameObject AttributeObj = Instantiate(AttributeItem, AttributesListObj.transform);
            AnyInputField inputField = AnyInputField.Create(
                attribute.DisplayName, 
                attribute.Value, 
                attribute.Type, 
                (value) => UpdateAttribute(attribute.DisplayName, value),
                PrototypesManager.GetAttributeOptions, 
                PrototypesManager.SetAttributeOptions, 
                PrototypesManager.GetAttributeOptionName, 
                AttributeObj
            );

            AttributesItems.Add(attribute.DisplayName, inputField);
        }
    }

    void UpdateAttribute(string sAttributeName, object value)
    {
        if (PropertyPrototype != null)
        {
            PrototypesManager.UpdatePropertyPrototypeAttribute(Prototype.Name, PropertyPrototype.GetType().ToString(), sAttributeName, value);
        }
        else
        {
            PrototypesManager.UpdatePrototypeAttribute(Prototype.Name, sAttributeName, value);
        }
    }

    public float GetHeight(bool bIsSelected)
    {
        float fHeight = StartingHeight;

        if (bIsSelected)
        {
            fHeight += AttributeItemHeight * GetAttributes().Count;
        }

        return fHeight;
    }

    public void UpdateAttributeOptions()
    {
        foreach (AnyInputField inputField in AttributesItems.Values)
        {
            inputField.UpdateFieldOptions();
        }
    }

    void UpdatePrototypeSize(bool bIsSelected)
    {
        PrototypeTransform.sizeDelta = new(PrototypeTransform.sizeDelta.x, GetHeight(bIsSelected));
    }

    List<ObjectAttribute> GetAttributes()
    {
        List<ObjectAttribute> aAttributes;

        if (PropertyPrototype != null)
        {
            TypeUtils.GetAttributes(PropertyPrototype, new() { "Name", "Properties" }, out aAttributes);
        }
        else
        {
            TypeUtils.GetAttributes(Prototype, new() { "Name", "Properties" }, out aAttributes);
        }

        return aAttributes;
    }
}