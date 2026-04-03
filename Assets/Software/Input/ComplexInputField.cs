using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

public class ComplexInputField : AnyInputField
{
    [Header("Prefabs")]
    public AttributeItemData AttributeItemData;

    [Header("Game Objects")]
    public Button EditComplexButton;
    public GameObject ObjectDropdown;
    public GameObject ObjectContent;

    protected readonly Dictionary<AnyInputField, GameObject> AttributeItems = new();
    public List<ObjectAttribute> ComplexFieldAttributes = new();

    protected override void InitializeSpecificInputField()
    {
        EditComplexButton.gameObject.SetActive(true);

        AddInputFields();

        EditComplexButton.onClick.RemoveAllListeners();
        EditComplexButton.onClick.AddListener(() => {
            ObjectDropdown.SetActive(!ObjectDropdown.activeSelf);
        });
    }

    void AddInputFields()
    {
        if (ComplexFieldAttributes.Count == 0)
        {
            TypeUtils.GetAttributes(StartingValue, InputFieldType, new(), out ComplexFieldAttributes);
        }

        foreach (ObjectAttribute attribute in ComplexFieldAttributes)
        {
            if (StartingValue != null)
            {
                attribute.Value = InputFieldType.GetField(attribute.VariableName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(StartingValue);
            }
            
            GameObject AttributeObj = Instantiate(AttributeItemData.Prefab, ObjectContent.transform);
            AnyInputField inputField = null;
            inputField = Create(attribute.DisplayName, attribute.Value, attribute.Type, (value) => UpdateFieldValue(inputField, value), GetOptions, SetOptions, GetAttributeOptionName, AttributeObj);

            AttributeItems.Add(inputField, AttributeObj);
        }
    }

    public override void ClearInputs()
    {
        foreach (AnyInputField inputField in AttributeItems.Keys.ToList())
        {
            inputField.ClearInputs();
        }

        foreach (ObjectAttribute attribute in ComplexFieldAttributes)
        {
            attribute.Value = null;
        }
    }

    public override void UpdateFieldOptions()
    {
        foreach (AnyInputField inputField in AttributeItems.Keys)
        {
            inputField.UpdateFieldOptions();
        }
    }

    void UpdateFieldValue(AnyInputField inputField, object value)
    {
        foreach (ObjectAttribute attribute in ComplexFieldAttributes)
        {
            if (inputField.Name == attribute.DisplayName)
            {
                attribute.Value = value;
            }
        }

        if (ComplexFieldAttributes.Any((attribute) => attribute.Value == null)) { return; }

        object obj = Activator.CreateInstance(InputFieldType);
        foreach (ObjectAttribute attribute in ComplexFieldAttributes)
        {
            InputFieldType.GetField(attribute.VariableName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(obj, attribute.Value);
        }

        UpdateValue(obj);
    }
}