using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class DropdownListInputField : ListInputField
{
    [Header("Game Objects")]
    public TMP_Dropdown DropdownInput;
    public TMP_Dropdown AttributeOptionDropdown;

    protected override void InitializeSpecificInputField()
    {
        base.InitializeSpecificInputField();

        AttributeOption eCurrentOptionName = GetAttributeOptionName(Name);
        List<string> aOptionNames = Enum.GetNames(typeof(AttributeOption)).ToList();

        AttributeOptionDropdown.gameObject.SetActive(true);
        AttributeOptionDropdown.AddOptions(aOptionNames);
        AttributeOptionDropdown.value = aOptionNames.IndexOf(Enum.GetName(typeof(AttributeOption), eCurrentOptionName));
        AttributeOptionDropdown.onValueChanged.AddListener((nIndex) => {
            SetOptions(Name, Enum.Parse<AttributeOption>(AttributeOptionDropdown.options[nIndex].text));
        });

        DropdownInput.gameObject.SetActive(true);

        GetItemValue = () => DropdownInput.options[DropdownInput.value].text;
    }

    protected override void AddItem(object value, bool bUpdate)
    {
        base.AddItem(value, bUpdate);

        DropdownInput.value = 0;
    }

    protected override void EditItem(ListInputItem item)
    {
        base.EditItem(item);

        for (int i = 0; i < DropdownInput.options.Count; i++)
        {
            if (DropdownInput.options[i].text == ItemValues[EditIndex].ToString())
            {
                DropdownInput.value = i;
                break;
            }
        }
    }

    public override void UpdateFieldOptions()
    {
        List<string> aAttributeOptions = GetOptions(Name);

        string sPreviousSelectedValue = "";

        if (DropdownInput.options.Count > 0)
        {
            sPreviousSelectedValue = DropdownInput.options[DropdownInput.value].text;
        }

        DropdownInput.ClearOptions();
        DropdownInput.AddOptions(aAttributeOptions);

        DropdownInput.value = 0;
        for (int i = 0; i < aAttributeOptions.Count; i++)
        {
            if (aAttributeOptions[i] == sPreviousSelectedValue)
            {
                DropdownInput.value = i;
                break;
            }
        }
    }
}