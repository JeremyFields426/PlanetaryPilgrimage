using UnityEngine;
using UnityEngine.UI;

public class BoolInputField : AnyInputField
{
    [Header("Game Objects")]
    public Toggle BoolInput;

    protected override void InitializeSpecificInputField()
    {
        BoolInput.transform.parent.gameObject.SetActive(true);

        if (StartingValue is bool bValue)
        {
            BoolInput.isOn = bValue;
        }

        BoolInput.onValueChanged.RemoveAllListeners();
        BoolInput.onValueChanged.AddListener((bValue) => UpdateValue(bValue));
    }

    public override void ClearInputs()
    {
        BoolInput.isOn = false;
    }
}
