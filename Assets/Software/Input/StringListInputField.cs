using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class StringListInputField : ListInputField
{
    [Header("Game Objects")]
    public TMP_InputField TextInput;
    public TMP_Dropdown AttributeOptionDropdown;

    protected string PreviousValue = "";

    protected override void InitializeSpecificInputField()
    {
        base.InitializeSpecificInputField();

        TextInput.gameObject.SetActive(true);
    }

    public void CreateStringListField()
    {
        AttributeOption eCurrentOptionName = GetAttributeOptionName(Name);
        List<string> aOptionNames = Enum.GetNames(typeof(AttributeOption)).ToList();

        AttributeOptionDropdown.gameObject.SetActive(true);
        AttributeOptionDropdown.AddOptions(aOptionNames);
        AttributeOptionDropdown.value = aOptionNames.IndexOf(Enum.GetName(typeof(AttributeOption), eCurrentOptionName));
        AttributeOptionDropdown.onValueChanged.AddListener((nIndex) => {
            SetOptions(Name, Enum.Parse<AttributeOption>(AttributeOptionDropdown.options[nIndex].text));
        });

        GetItemValue = () => TextInput.text;
    }

    public void CreateIntListField()
    {
        TextInput.onValueChanged.RemoveAllListeners();
        TextInput.onValueChanged.AddListener((sValue) => {
            if (sValue.Length == 0)
            {
                PreviousValue = "";
                return;
            }

            if (sValue != "-" && !int.TryParse(sValue, out int _))
            {
                TextInput.text = PreviousValue;
            }
            else
            {
                PreviousValue = sValue;
            }
        });

        GetItemValue = () => int.TryParse(PreviousValue, out int nValue) ? nValue : 0;
    }

    public void CreateFloatListField()
    {
        TextInput.onValueChanged.RemoveAllListeners();
        TextInput.onValueChanged.AddListener((sValue) => {
            if (sValue.Length == 0)
            {
                PreviousValue = "";
                return;
            }

            if (sValue != "-" && !float.TryParse(sValue, out float _))
            {
                TextInput.text = PreviousValue;
            }
            else
            {
                PreviousValue = sValue;
            }
        });

        GetItemValue = () => float.TryParse(PreviousValue, out float fValue) ? fValue : 0f;
    }

    protected override void AddItem(object value, bool bUpdate)
    {
        base.AddItem(value, bUpdate);

        TextInput.text = "";
    }

    protected override void EditItem(ListInputItem item)
    {
        base.EditItem(item);

        TextInput.text = ItemValues[EditIndex].ToString();
    }
}