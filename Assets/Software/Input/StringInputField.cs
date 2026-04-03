using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class StringInputField : AnyInputField
{
    [Header("Game Objects")]
    public TMP_InputField TextInput;
    public TMP_Dropdown AttributeOptionDropdown;

    protected string PreviousValue = "";

    protected override void InitializeSpecificInputField()
    {
        TextInput.gameObject.SetActive(true);
    }

    public void CreateStringField()
    {
        AttributeOption eCurrentOptionName = GetAttributeOptionName(Name);
        List<string> aOptionNames = Enum.GetNames(typeof(AttributeOption)).ToList();

        AttributeOptionDropdown.gameObject.SetActive(true);
        AttributeOptionDropdown.AddOptions(aOptionNames);
        AttributeOptionDropdown.value = aOptionNames.IndexOf(Enum.GetName(typeof(AttributeOption), eCurrentOptionName));
        AttributeOptionDropdown.onValueChanged.AddListener((nIndex) => {
            SetOptions(Name, Enum.Parse<AttributeOption>(AttributeOptionDropdown.options[nIndex].text));
        });

        if (StartingValue is string sValue)
        {
            TextInput.text = sValue;
        }

        TextInput.onEndEdit.RemoveAllListeners();
        TextInput.onEndEdit.AddListener((sValue) => UpdateValue(sValue));
    }

    public void CreateIntField()
    {
        if (StartingValue is int nValue)
        {
            TextInput.text = nValue.ToString();
        }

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

        TextInput.onEndEdit.RemoveAllListeners();
        TextInput.onEndEdit.AddListener((sValue) => {
            if (int.TryParse(sValue, out int nValue))
            {
                UpdateValue(nValue);
            }
        });
    }

    public void CreateFloatField()
    {
        if (StartingValue is float fValue)
        {
            TextInput.text = fValue.ToString();
        }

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

        TextInput.onEndEdit.RemoveAllListeners();
        TextInput.onEndEdit.AddListener((sValue) => {
            if (float.TryParse(sValue, out float fValue))
            {
                UpdateValue(fValue);
            }
        });
    }

    public override void ClearInputs()
    {
        TextInput.text = "";
    }
}