using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ActionItem : MonoBehaviour
{
    public TextMeshProUGUI NameText;
    public TextMeshProUGUI CountText;
    public TextMeshProUGUI KeyCodeText;
    public GameObject CountPanel;
    public RawImage IconImage;
    public Button ActionButton;

    public TriggerButtonWithKey KeyTrigger;
}