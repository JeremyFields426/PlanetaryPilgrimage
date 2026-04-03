using UnityEngine;
using UnityEngine.UI;

public class ColorInputField : AnyInputField
{
    [Header("Game Objects")]
    public Button ColorButton;
    public Image ColorButtonImage;
    public FlexibleColorPicker ColorPicker;

    protected override void InitializeSpecificInputField()
    {
        ColorPicker.transform.parent.gameObject.SetActive(true);
        ColorPicker.gameObject.SetActive(false);

        if (StartingValue is not null && StartingValue is Color startingColor)
        {
            ColorPicker.color = startingColor;
            ColorButtonImage.color = startingColor;
        }
        else
        {
            ColorPicker.color = Color.white;
            ColorButtonImage.color = Color.white;
        }

        ColorButton.onClick.RemoveAllListeners();
        ColorButton.onClick.AddListener(() => {
            ColorPicker.onColorChange.RemoveAllListeners();

            ColorPicker.gameObject.SetActive(!ColorPicker.gameObject.activeSelf);

            ColorPicker.onColorChange.AddListener((color) => {
                ColorButtonImage.color = color;
                UpdateValue(color);
            });
        });
    }

    public override void ClearInputs()
    {
        ColorPicker.color = Color.white;
        ColorButtonImage.color = Color.white;
    }
}
