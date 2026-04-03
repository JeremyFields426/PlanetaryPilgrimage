using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryItem : MonoBehaviour
{
    [Header("Components")]
    public RawImage IconImage;
    public TextMeshProUGUI NameText;
    public TextMeshProUGUI CountText;
    public Button DropButton;
    public Button EquipButton;
}