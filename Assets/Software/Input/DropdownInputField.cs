using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class DropdownInputField : AnyInputField
{
    [Header("Game Objects")]
    public TMP_Dropdown DropdownInput;
    public TMP_Dropdown AttributeOptionDropdown;

    protected override void InitializeSpecificInputField()
    {
        List<string> aAttributeOptions = GetOptions(Name);
        AttributeOption eCurrentOptionName = GetAttributeOptionName(Name);
        List<string> aOptionNames = Enum.GetNames(typeof(AttributeOption)).ToList();

        AttributeOptionDropdown.gameObject.SetActive(true);
        AttributeOptionDropdown.AddOptions(aOptionNames);
        AttributeOptionDropdown.value = aOptionNames.IndexOf(Enum.GetName(typeof(AttributeOption), eCurrentOptionName));
        AttributeOptionDropdown.onValueChanged.AddListener((nIndex) => {
            SetOptions(Name, Enum.Parse<AttributeOption>(AttributeOptionDropdown.options[nIndex].text));
        });

        DropdownInput.gameObject.SetActive(true);

        if (StartingValue is string sValue)
        {
            DropdownInput.value = 0;
            for (int i = 0; i < DropdownInput.options.Count; i++)
            {
                if (DropdownInput.options[i].text == sValue)
                {
                    DropdownInput.value = i;
                    break;
                }
            }
        }

        DropdownInput.onValueChanged.RemoveAllListeners();
        DropdownInput.onValueChanged.AddListener((nIndex) =>  {
            UpdateValue(DropdownInput.options[nIndex].text);
        });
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

    public override void ClearInputs()
    {
        DropdownInput.value = 0;
    }
}