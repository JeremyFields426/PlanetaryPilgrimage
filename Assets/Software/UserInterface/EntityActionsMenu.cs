using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class EntityActionsMenu : MonoBehaviour
{
    [Header("Controllers")]
    public IHaveUniverse UniverseController;
    public AssetController AssetController;

    [Header("Prefabs")]
    public GameObject ActionItem;

    [Header("Game Objects")]
    public GameObject EntityActionsPanel;

    readonly SortedDictionary<string, ActionItem> ActionItems = new();

    readonly KeyCode[] KeyCodes = new KeyCode[] {
        KeyCode.Alpha1,
        KeyCode.Alpha2,
        KeyCode.Alpha3,
        KeyCode.Alpha4,
        KeyCode.Alpha5,
        KeyCode.Alpha6,
        KeyCode.Alpha7,
        KeyCode.Alpha8,
        KeyCode.Alpha9,
        KeyCode.Alpha0
    };

    void OnEnable()
    {
        AssetController = FindAnyObjectByType<AssetController>();        
    }

    void Start()
    {
        EntityActionsPanel.SetActive(false);
    }

    void Update()
    {
        HashSet<Entity> aSelectedEntities = new();
        aSelectedEntities.AddRange(SelectionManager.SelectedEntities);
        aSelectedEntities.AddRange(SelectionManager.SelectedBodyParts.Map((bodyPart) => bodyPart.Entity));

        if (aSelectedEntities.Count == 0)
        {
            EntityActionsPanel.SetActive(false);
            return;
        }

        EntityActionsPanel.SetActive(true);

        foreach (var (sName, item) in ActionItems.ToList())
        {
            bool bFound = false;
            foreach (Entity entity in aSelectedEntities)
            {
                foreach (EntityAction action in entity.Actions.Values)
                {
                    if (action.Name == sName && (action.Faction == FactionManager.NONE_FACTION || action.Faction == FactionManager.PLAYER_FACTION))
                    {
                        bFound = true;
                        break;
                    }
                }

                if (bFound)
                {
                    break;
                }
            }

            if (!bFound)
            {
                Destroy(item.gameObject);
                ActionItems.Remove(sName);
            }
        }

        Dictionary<string, List<EntityAction>> aCombinedActions = new(); 
        foreach (Entity entity in aSelectedEntities)
        {
            foreach (var (sActionName, action) in entity.Actions)
            {
                if (action.Faction != FactionManager.NONE_FACTION && action.Faction != FactionManager.PLAYER_FACTION) { continue; }

                if (!ActionItems.ContainsKey(sActionName))
                {
                    ActionItem item = Instantiate(ActionItem, EntityActionsPanel.transform).GetComponent<ActionItem>();

                    item.NameText.text = sActionName;
                    if (AssetController.Images.TryGetValue(action.Icon, out Texture2D icon))
                    {
                        item.IconImage.texture = icon;
                    }

                    ActionItems.Add(sActionName, item);
                }

                if (aCombinedActions.ContainsKey(sActionName))
                {
                    aCombinedActions[sActionName].Add(action);
                }
                else
                {
                    aCombinedActions.Add(sActionName, new() { action });
                }
            }
        }

        int nIndex = 0;
        foreach (var (sActionName, item) in ActionItems)
        {
            item.transform.SetSiblingIndex(nIndex);

            List<EntityAction> aActions = aCombinedActions[sActionName];
            KeyCode keyCode = KeyCodes[nIndex];

            item.KeyCodeText.text = (keyCode - KeyCode.Alpha0).ToString();

            if (aActions.Count > 1)
            {
                item.CountText.text = aActions.Count.ToString();
                item.CountPanel.SetActive(true);
            }
            else
            {
                item.CountPanel.SetActive(false);
            }

            item.KeyTrigger.Key = keyCode;

            item.ActionButton.onClick.RemoveAllListeners();
            item.ActionButton.onClick.AddListener(() => {
                aActions.ForEach((entityAction) => entityAction.Action());
            });

            nIndex++;
        }
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    Universe Universe => UniverseController.Universe;
    SelectionManager SelectionManager => Universe.SelectionManager;
}
