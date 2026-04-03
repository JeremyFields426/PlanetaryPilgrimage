using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class EntityResourcesMenu : MonoBehaviour
{
    [Header("Controllers")]
    public IHaveUniverse UniverseController;
    public AssetController AssetController;
    public EntityController EntityController;

    [Header("Prefabs")]
    public GameObject InventoryItem;
    public GameObject InventoryDivider;

    [Header("Game Objects")]
    public GameObject InventoryPanel;
    public GameObject InventoryList;
    public GameObject EmptyText;

    readonly Dictionary<string, InventoryDividerItem> Dividers = new();
    readonly Dictionary<string, InventoryItem> InventoryItems = new();

    void OnEnable()
    {
        AssetController = FindAnyObjectByType<AssetController>();        
    }

    void Start()
    {
        InventoryPanel.SetActive(false);
    }

    void Update()
    {
        if (SelectionManager.GetSelectedEntitiesCount() != 1 || 
            !SelectionManager.GetSelectedInterface(out IHaveInventory container) ||
            !container.Entity.Flags.IsBuilt)
        {
            ClearMenu();
            EmptyText.SetActive(false);
            InventoryPanel.SetActive(false);
            return;
        }

        InventoryPanel.SetActive(true);

        Dictionary<string, InventoryProperty> aInventories = container.GetInventories();

        bool bAddedOrRemovedItem = false;
        foreach (var (sName, item) in InventoryItems.ToList())
        {
            if (!aInventories.ContainsKey(sName))
            {
                Destroy(item.gameObject);
                InventoryItems.Remove(sName);

                bAddedOrRemovedItem = true;
            }
        }

        foreach (var (sName, inventory) in container.GetInventories())
        {
            if (!InventoryItems.TryGetValue(sName, out InventoryItem item))
            {
                item = Instantiate(InventoryItem, InventoryList.transform).GetComponent<InventoryItem>();

                item.NameText.text = inventory.EntityName;

                if (container.CanDrop() && container.Entity.Faction == FactionManager.PLAYER_FACTION)
                {
                    item.gameObject.SetActive(true);
                    item.DropButton.onClick.AddListener(() => {
                        container.DropInventory(sName);
                    });
                }
                else
                {
                    item.DropButton.gameObject.SetActive(false);
                }

                bAddedOrRemovedItem = true;
                InventoryItems.Add(sName, item);
            }

            item.NameText.text = inventory.GetCurrentStackSize(inventory.EntityName).ToString() + " " + inventory.EntityName;
        }

        if (bAddedOrRemovedItem)
        {
            UpdateDividers(aInventories);
        }

        EmptyText.SetActive(aInventories.Count == 0);
    }

    void UpdateDividers(Dictionary<string, InventoryProperty> aInventories)
    {
        Dictionary<string, List<InventoryItem>> aDividedItems = new();

        foreach (var (sName, container) in aInventories)
        {
            if (!InventoryItems.TryGetValue(sName, out InventoryItem item)) { continue; }

            if (!container.Entity.GetProperty(out InventoryProperty inventory)) { continue; }

            ListUtils.AddOrCreate(aDividedItems, inventory.Prototype.Category, item);
        }

        int nIndex = 0;
        foreach (var (sDividerName, aItems) in aDividedItems)
        {
            if (!Dividers.TryGetValue(sDividerName, out InventoryDividerItem divider))
            {
                divider = Instantiate(InventoryDivider, InventoryList.transform).GetComponent<InventoryDividerItem>();

                divider.NameText.text = sDividerName;

                Dividers.Add(sDividerName, divider);
            }

            divider.gameObject.SetActive(true);
            divider.transform.SetSiblingIndex(nIndex++);

            foreach (InventoryItem item in aItems)
            {
                item.transform.SetSiblingIndex(nIndex++);
            }
        }

        foreach (var (sDividerName, divider) in Dividers)
        {
            if (!aDividedItems.ContainsKey(sDividerName))
            {
                divider.gameObject.SetActive(false);
            }
        }
    }

    void ClearMenu()
    {
        foreach (InventoryItem item in InventoryItems.Values)
        {
            Destroy(item.gameObject);
        }
        InventoryItems.Clear();

        foreach (InventoryDividerItem divider in Dividers.Values)
        {
            Destroy(divider.gameObject);
        }
        Dividers.Clear();
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    Universe Universe => UniverseController.Universe;
    SelectionManager SelectionManager => Universe.SelectionManager;
}
