using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EntityInfoMenu : MonoBehaviour
{
    [Header("Controllers")]
    public IHaveUniverse UniverseController;

    [Header("Game Objects")]
    public GameObject EntityInfoPanel;
    public TextMeshProUGUI EntityName;
    public TextMeshProUGUI EntityDescription;

    void Start()
    {
        EntityInfoPanel.SetActive(false);
    }

    void Update()
    {
        EntityInfoPanel.SetActive(true);
        if (SelectionManager.SelectedEntities.Count > 0)
        {
            Dictionary<string, List<Entity>> aPartitionedEntities = new();
            foreach (Entity entity in SelectionManager.SelectedEntities)
            {
                ListUtils.AddOrCreate(aPartitionedEntities, entity.DisplayName, entity);
            }

            if (aPartitionedEntities.Count == 1)
            {
                var (sType, aEntities) = aPartitionedEntities.First();
                if (aEntities.Count == 1)
                {
                    EntityName.text = sType;
                    EntityDescription.text = aEntities[0].Description.Aggregate();

                    if (aEntities[0].GetProperty(out InventoryProperty inventory) && inventory.CurrentStackSize > 1)
                    {
                        EntityName.text += " (x" + inventory.CurrentStackSize + ")";
                    }
                }
                else
                {
                    EntityName.text = sType + " (x" + aEntities.Count + ")";
                    EntityDescription.text = "";
                }
            }
            else
            {
                int nTotalCount = aPartitionedEntities.Sum((entry) => entry.Value.Count);

                EntityName.text = "Various (x" + nTotalCount + ")";
                EntityDescription.text = "";
            }
        }
        else if (SelectionManager.SelectedBodyParts.Count == 1)
        {
            BodyPart bodyPart = SelectionManager.SelectedBodyParts.First();

            EntityName.text = bodyPart.Prototype.BodyPartName;
            EntityDescription.text = bodyPart.GetDescription();
        }
        else if (SelectionManager.SelectedBody != null)
        {
            EntityName.text = SelectionManager.SelectedBody.Name;
            EntityDescription.text = "";
        }
        else
        {
            EntityInfoPanel.SetActive(false);
        }
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    Universe Universe => UniverseController.Universe;
    SelectionManager SelectionManager => Universe.SelectionManager;
}
