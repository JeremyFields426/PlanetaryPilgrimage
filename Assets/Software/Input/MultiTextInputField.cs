using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MultiTextInputField : AnyInputField
{
    [Header("Game Objects")]
    public TMP_InputField TextInput;
    public TMP_InputField MultiTextInput;
    public GameObject MultiTextDropdown;
    public Button OpenListButton;

    protected override void InitializeSpecificInputField()
    {
        OpenListButton.gameObject.SetActive(true);
        TextInput.gameObject.SetActive(true);
        TextInput.readOnly = true;

        if (StartingValue is string sValue)
        {
            TextInput.text = sValue;
            MultiTextInput.text = sValue;
        }

        OpenListButton.onClick.RemoveAllListeners();
        OpenListButton.onClick.AddListener(() => {
            MultiTextDropdown.SetActive(!MultiTextDropdown.activeSelf);
        });

        MultiTextInput.onValueChanged.RemoveAllListeners();
        MultiTextInput.onValueChanged.AddListener((sValue) => TextInput.text = sValue);

        MultiTextInput.onEndEdit.RemoveAllListeners();
        MultiTextInput.onEndEdit.AddListener((sValue) => UpdateValue(sValue));
    }

    public override void ClearInputs()
    {
        TextInput.text = "";
        MultiTextInput.text = "";
    }
}