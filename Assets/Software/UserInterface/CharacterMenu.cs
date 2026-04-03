using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class CharacterUI
{
    public GameObject CharacterObj;
    public GameObject SelectionObj;
}

public class CharacterMenu : MonoBehaviour
{
    [Header("Controllers")]
    public UniverseController UniverseController;

    [Header("Prefabs")]
    public GameObject CharacterItem;

    [Header("Game Objects")]
    public GameObject CharacterList;

    public Dictionary<Entity, CharacterUI> CharacterItems { get; protected set; } = new();

    void Start()
    {
        foreach (WorkerProperty worker in Universe.EntityManager.GetPlayerPawns())
        {
            AddCharacter(worker.Entity);
        }

        Callbacks.OnCharacterAdded += AddCharacter;
        Callbacks.OnCharacterRemoved += RemoveCharacter;
        Callbacks.OnSelectedEntitiesUpdated += UpdateCharacterSelections;
    }

    void AddCharacter(Entity character)
    {
        if (character.Faction != FactionManager.PLAYER_FACTION) { return; }

        CharacterUI characterUI = new()
        {
            CharacterObj = Instantiate(CharacterItem, CharacterList.transform)
        };

        characterUI.SelectionObj = characterUI.CharacterObj.transform.Find("Selection").gameObject;
        characterUI.SelectionObj.SetActive(false);

        characterUI.CharacterObj.GetComponent<Button>().onClick.AddListener(() => {
            SelectionManager.SelectEntity(character);
        });

        CharacterItems.Add(character, characterUI);
    }

    void RemoveCharacter(Entity character)
    {
        if (CharacterItems.TryGetValue(character, out CharacterUI characterUI))
        {
            Destroy(characterUI.CharacterObj);
            CharacterItems.Remove(character);
        }
    }

    void UpdateCharacterSelections()
    {
        foreach (var (character, characterUI) in CharacterItems)
        {
            characterUI.SelectionObj.SetActive(SelectionManager.IsSelected(character));
        }
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    Universe Universe => UniverseController.Universe;
    UniverseCallbacks Callbacks => Universe.Callbacks;
    SelectionManager SelectionManager => Universe.SelectionManager;
}
