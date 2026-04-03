using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public abstract class AnyInputField : MonoBehaviour
{
    [Header("Game Objects")]
    public RawImage NameBackground;
    public TextMeshProUGUI NameText;
    public TextMeshProUGUI InfoPopupText;
    public HoveredObject PopupHover;

    [NonSerialized] public string Name;
    [NonSerialized] public Type InputFieldType;
    [NonSerialized] public GameObject AttributeGameObject;
    protected object StartingValue;
    protected Action<object> UpdateValue;
    protected Func<string, List<string>> GetOptions;
    protected Action<string, AttributeOption> SetOptions;
    protected Func<string, AttributeOption> GetAttributeOptionName;

    public static AnyInputField Create(
        string sName, 
        object value, 
        Type inputFieldType, 
        Action<object> UpdateValueFn,
        Func<string, List<string>> GetOptionsFn, 
        Action<string, AttributeOption> SetOptionsFn, 
        Func<string, AttributeOption> GetAttributeOptionNameFn,
        GameObject AttributeObj)
    {
        AttributeOption eCurrentOptionName = GetAttributeOptionNameFn(sName);
        List<string> aAttributeOptions = GetOptionsFn(sName);

        void InitializeInputField(AnyInputField field) => field.Initialize(sName, value, inputFieldType, UpdateValueFn, GetOptionsFn, SetOptionsFn, GetAttributeOptionNameFn, AttributeObj);

        AnyInputField InputField = null;
        if (inputFieldType == typeof(int))
        {
            StringInputField inputField = AttributeObj.GetComponentInChildren<StringInputField>(true);
            InitializeInputField(inputField);
            inputField.CreateIntField();
            InputField = inputField;
        }
        else if (inputFieldType == typeof(float))
        {   
            StringInputField inputField = AttributeObj.GetComponentInChildren<StringInputField>(true);
            InitializeInputField(inputField);
            inputField.CreateFloatField();
            InputField = inputField;
        }
        else if (inputFieldType == typeof(bool))
        {   
            InputField = AttributeObj.GetComponentInChildren<BoolInputField>(true);
            InitializeInputField(InputField);
        }
        else if (inputFieldType == typeof(Vector2))
        {
            ComplexInputField inputField = AttributeObj.GetComponentInChildren<ComplexInputField>(true);
            inputField.ComplexFieldAttributes.Add(new ObjectAttribute("x", typeof(float), null));
            inputField.ComplexFieldAttributes.Add(new ObjectAttribute("y", typeof(float), null));
            InitializeInputField(inputField);
            InputField = inputField;
        }
        else if (inputFieldType == typeof(Vector3))
        {
            ComplexInputField inputField = AttributeObj.GetComponentInChildren<ComplexInputField>(true);
            inputField.ComplexFieldAttributes.Add(new ObjectAttribute("x", typeof(float), null));
            inputField.ComplexFieldAttributes.Add(new ObjectAttribute("y", typeof(float), null));
            inputField.ComplexFieldAttributes.Add(new ObjectAttribute("z", typeof(float), null));
            InitializeInputField(inputField);
            InputField = inputField;
        }
        else if (inputFieldType == typeof(Vector3Int))
        {
            ComplexInputField inputField = AttributeObj.GetComponentInChildren<ComplexInputField>(true);
            inputField.ComplexFieldAttributes.Add(new ObjectAttribute("m_X", "x", typeof(int), null));
            inputField.ComplexFieldAttributes.Add(new ObjectAttribute("m_Y", "y", typeof(int), null));
            inputField.ComplexFieldAttributes.Add(new ObjectAttribute("m_Z", "z", typeof(int), null));
            InitializeInputField(inputField);
            InputField = inputField;
        }
        else if (inputFieldType == typeof(Color))
        {
            InputField = AttributeObj.GetComponentInChildren<ColorInputField>(true);
            InitializeInputField(InputField);
        }
        else if (inputFieldType == typeof(List<string>))
        {
            if (aAttributeOptions.Count > 1)
            {
                InputField = AttributeObj.GetComponentInChildren<DropdownListInputField>(true);
                InitializeInputField(InputField);
            }
            else
            {
                StringListInputField inputField = AttributeObj.GetComponentInChildren<StringListInputField>(true);
                InitializeInputField(inputField);
                inputField.CreateStringListField();
                InputField = inputField;
            }
        }
        else if (inputFieldType == typeof(List<int>))
        {
            StringListInputField inputField = AttributeObj.GetComponentInChildren<StringListInputField>(true);
            InitializeInputField(inputField);
            inputField.CreateIntListField();
            InputField = inputField;
        }
        else if (inputFieldType == typeof(List<float>))
        {
            StringListInputField inputField = AttributeObj.GetComponentInChildren<StringListInputField>(true);
            InitializeInputField(inputField);
            inputField.CreateFloatListField();
            InputField = inputField;
        }
        else if (inputFieldType == typeof(string)) 
        {
            if (eCurrentOptionName == AttributeOption.MultiText)
            {
                InputField = AttributeObj.GetComponentInChildren<MultiTextInputField>(true);
                InitializeInputField(InputField);
            }
            else if (aAttributeOptions.Count > 1)
            {
                InputField = AttributeObj.GetComponentInChildren<DropdownInputField>(true);
                InitializeInputField(InputField);
            }
            else
            {
                StringInputField inputField = AttributeObj.GetComponentInChildren<StringInputField>(true);
                InitializeInputField(inputField);
                inputField.CreateStringField();
                InputField = inputField;
            }
        }
        else if (inputFieldType == typeof(List<Vector2>))
        {
            ComplexListInputField inputField = AttributeObj.GetComponentInChildren<ComplexListInputField>(true);
            inputField.ComplexFieldAttributes.Add(new ObjectAttribute("x", typeof(float), null));
            inputField.ComplexFieldAttributes.Add(new ObjectAttribute("y", typeof(float), null));
            InitializeInputField(inputField);
            InputField = inputField;
        }
        else if (inputFieldType == typeof(List<Vector3>))
        {
            ComplexListInputField inputField = AttributeObj.GetComponentInChildren<ComplexListInputField>(true);
            inputField.ComplexFieldAttributes.Add(new ObjectAttribute("x", typeof(float), null));
            inputField.ComplexFieldAttributes.Add(new ObjectAttribute("y", typeof(float), null));
            inputField.ComplexFieldAttributes.Add(new ObjectAttribute("z", typeof(float), null));
            InitializeInputField(inputField);
            InputField = inputField;
        }
        else if (inputFieldType == typeof(List<Vector3Int>))
        {
            ComplexListInputField inputField = AttributeObj.GetComponentInChildren<ComplexListInputField>(true);
            inputField.ComplexFieldAttributes.Add(new ObjectAttribute("m_X", "x", typeof(int), null));
            inputField.ComplexFieldAttributes.Add(new ObjectAttribute("m_Y", "y", typeof(int), null));
            inputField.ComplexFieldAttributes.Add(new ObjectAttribute("m_Z", "z", typeof(int), null));
            InitializeInputField(inputField);
            InputField = inputField;
        }
        else if (TypeUtils.IsTypeList(inputFieldType, out Type complexItemType))
        {
            ComplexListInputField inputField = AttributeObj.GetComponentInChildren<ComplexListInputField>(true);
            InitializeInputField(inputField);
            InputField = inputField;
        }
        else
        {
            InputField = AttributeObj.GetComponentInChildren<ComplexInputField>(true);
            InitializeInputField(InputField);
        }

        return InputField;
    }

    public void Initialize(
        string sName, 
        object value, 
        Type inputFieldType, 
        Action<object> UpdateValueFn,
        Func<string, List<string>> GetOptionsFn, 
        Action<string, AttributeOption> SetOptionsFn, 
        Func<string, AttributeOption> GetAttributeOptionNameFn,
        GameObject AttributeObj)
    {
        Name = sName;
        InputFieldType = inputFieldType;
        StartingValue = value;
        UpdateValue = UpdateValueFn;
        GetOptions = GetOptionsFn;
        SetOptions = SetOptionsFn;
        GetAttributeOptionName = GetAttributeOptionNameFn;
        AttributeGameObject = AttributeObj;

        NameText.text = sName;

        string sTypeName = inputFieldType.ToString();
        sTypeName = sTypeName.Replace("`1", "");
        sTypeName = sTypeName.Replace("`2", "");
        sTypeName = sTypeName.Replace("System.Collections.Generic.", "");
        sTypeName = sTypeName.Replace("System.", "");
        sTypeName = sTypeName.Replace("UnityEngine.", "");
        sTypeName = sTypeName.Replace("Single", "Float");
        InfoPopupText.text = sTypeName;

        PopupHover.OnStartHover = () => InfoPopupText.transform.parent.gameObject.SetActive(true);
        PopupHover.OnEndHover = () => InfoPopupText.transform.parent.gameObject.SetActive(false);

        if (inputFieldType != typeof(Color))
        {
            UpdateValue -= FlashGreenOnUpdated;
            UpdateValue += FlashGreenOnUpdated;
        }

        UpdateFieldOptions();
        InitializeSpecificInputField();
    }

    protected virtual void InitializeSpecificInputField()
    {

    }

    public virtual void ClearInputs()
    {
        
    }

    public virtual void UpdateFieldOptions()
    {
        
    }

    void OnEnable()
    {
        if (NameBackground != null)
        {
            NameBackground.color = TypeUtils.CreateRBG(62, 62, 62, 255);
        }
    }

    void FlashGreenOnUpdated(object _)
    {
        if (gameObject.activeInHierarchy)
        {
            StartCoroutine(FlashGreenOnUpdatedCoroutine());
        }
    }

    IEnumerator FlashGreenOnUpdatedCoroutine()
    {
        NameBackground.color = Color.green;

        yield return new WaitForSeconds(0.1f);

        NameBackground.color = TypeUtils.CreateRBG(62, 62, 62, 255);
    }
}