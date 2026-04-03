using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class ComplexListInputField : ListInputField
{
    [Header("Prefabs")]
    public AttributeItemData AttributeItemData;

    [Header("Game Objects")]
    public Button EditComplexButton;
    public GameObject ObjectDropdown;
    public GameObject ObjectContent;

    protected Type ItemType;
    protected readonly List<AnyInputField> AttributeItems = new();
    public List<ObjectAttribute> ComplexFieldAttributes = new();

    protected override void InitializeSpecificInputField()
    {
        base.InitializeSpecificInputField();

        EditComplexButton.gameObject.SetActive(true);

        AddInputFields();

        EditComplexButton.onClick.RemoveAllListeners();
        EditComplexButton.onClick.AddListener(() => {
            ListDropdown.SetActive(false);
            ObjectDropdown.SetActive(!ObjectDropdown.activeSelf);
        });

        OpenListButton.onClick.AddListener(() => ObjectDropdown.SetActive(false));

        GetItemValue = () => {
            if (ComplexFieldAttributes.Any((attribute) => attribute.Value == null)) { return null; }

            object obj = Activator.CreateInstance(ItemType);
            foreach (ObjectAttribute attribute in ComplexFieldAttributes)
            {
                ItemType.GetField(attribute.VariableName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(obj, attribute.Value);
            }

            return obj;
        };
    }

    void AddInputFields()
    {
        foreach (AnyInputField inputField in AttributeItems)
        {
            Destroy(inputField.AttributeGameObject);
        }
        AttributeItems.Clear();

        TypeUtils.IsTypeList(InputFieldType, out ItemType);

        if (ComplexFieldAttributes.Count == 0)
        {
            TypeUtils.GetAttributes(null, ItemType, new(), out ComplexFieldAttributes);
        }

        foreach (ObjectAttribute attribute in ComplexFieldAttributes)
        {
            GameObject AttributeObj = Instantiate(AttributeItemData.Prefab, ObjectContent.transform);
            AnyInputField inputField = null;
            inputField = Create(attribute.DisplayName, attribute.Value, attribute.Type, (value) => UpdateFieldValue(inputField, value), GetOptions, SetOptions, GetAttributeOptionName, AttributeObj);

            AttributeItems.Add(inputField);
        }
    }

    protected override void AddItem(object value, bool bUpdate)
    {
        base.AddItem(value, bUpdate);

        ObjectDropdown.SetActive(false);

        foreach (AnyInputField inputField in AttributeItems.ToList())
        {
            inputField.ClearInputs();
        }

        foreach (ObjectAttribute attribute in ComplexFieldAttributes)
        {
            attribute.Value = null;
        }
    }

    protected override void EditItem(ListInputItem item)
    {
        base.EditItem(item);

        ListDropdown.SetActive(false);
        ObjectDropdown.SetActive(true);

        object itemValue = ItemValues[EditIndex];
        foreach (ObjectAttribute attribute in ComplexFieldAttributes)
        {
            attribute.Value = ItemType.GetField(attribute.VariableName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(itemValue);
        }

        AddInputFields();
    }

    void UpdateFieldValue(AnyInputField inputField, object value)
    {
        foreach (ObjectAttribute attribute in ComplexFieldAttributes)
        {
            if (attribute.DisplayName == inputField.Name)
            {
                attribute.Value = value;
            }
        }
    }
}