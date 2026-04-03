using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TMPro;
using Unity.VisualScripting;
using UnityEditorInternal.VersionControl;
using UnityEngine;
using UnityEngine.UI;

public abstract class ListInputField : AnyInputField
{
    [Header("Prefabs")]
    public GameObject AttributeListItem;

    [Header("Game Objects")]
    public GameObject ListDropdown;
    public GameObject ListContent;
    public Button AddButton;
    public Button OpenListButton;
    public Button CancelEditButton;

    protected List<object> ItemValues = new();
    protected readonly List<ListInputItem> ListItems = new();

    public Func<object> GetItemValue;

    protected int EditIndex = -1;

    protected override void InitializeSpecificInputField()
    {
        AddButton.gameObject.SetActive(true);

        AddButton.gameObject.SetActive(true);
        OpenListButton.gameObject.SetActive(true);

        OpenListButton.onClick.RemoveAllListeners();
        OpenListButton.onClick.AddListener(() => {
            ListDropdown.SetActive(!ListDropdown.activeSelf);
        });

        CancelEditButton.onClick.RemoveAllListeners();
        CancelEditButton.onClick.AddListener(() => CancelEdit());

        AddButton.onClick.RemoveAllListeners();
        AddButton.onClick.AddListener(() => {
            object value = GetItemValue();
            if (value is not null)
            {
                AddItem(value, true);
            }
        });

        if (StartingValue is IList aList)
        {
            foreach (object value in aList)
            {
                AddItem(value, false);
            }
        }
    }

    protected virtual void AddItem(object value, bool bUpdate)
    {
        ListInputItem item;
        if (EditIndex == -1)
        {
            item = Instantiate(AttributeListItem, ListContent.transform).GetComponent<ListInputItem>();

            ItemValues.Add(value);
            ListItems.Add(item);

            AddItemListeners(item);
        }
        else
        {
            item = ListItems[EditIndex];

            ItemValues[EditIndex] = value;
        }

        for (int i = 0; i < ListItems.Count; i++)
        {
            ListItems[i].UpButton.interactable = i != 0;
            ListItems[i].DownButton.interactable = i != ListItems.Count - 1;
        }
        
        if (value is not null)
        {
            item.ItemText.text = JsonConvert.SerializeObject(value, JSONUtils.DefaultSettingsWithConverters);
        }
        else
        {
            item.ItemText.text = "";
        }

        if (bUpdate)
        {
            ListDropdown.SetActive(true);
            UpdateValue(GetListValues());
        }

        EditIndex = -1;
        CancelEditButton.gameObject.SetActive(false);
    }

    void AddItemListeners(ListInputItem item)
    {
        item.EditButton.onClick.AddListener(() => EditItem(item));

        item.UpButton.onClick.AddListener(() => MoveItemUp(item));

        item.DownButton.onClick.AddListener(() => MoveItemDown(item));

        item.RemoveButton.onClick.AddListener(() => RemoveItem(item));
    }

    protected virtual void EditItem(ListInputItem item)
    {
        EditIndex = ListItems.IndexOf(item);
        CancelEditButton.gameObject.SetActive(true);
    }

    protected virtual void CancelEdit()
    {
        EditIndex = -1;
        CancelEditButton.gameObject.SetActive(false);
    }

    void RemoveItem(ListInputItem item)
    {
        int nIndex = ListItems.IndexOf(item);

        ItemValues.RemoveAt(nIndex);
        ListItems.RemoveAt(nIndex);

        for (int i = 0; i < ListItems.Count; i++)
        {
            ListItems[i].UpButton.interactable = i != 0;
            ListItems[i].DownButton.interactable = i != ListItems.Count - 1;
        }

        Destroy(item.gameObject);

        EditIndex = -1;
        CancelEditButton.gameObject.SetActive(false);

        UpdateValue(GetListValues());
    }

    void MoveItemUp(ListInputItem item)
    {
        int nIndex = ListItems.IndexOf(item);

        if (nIndex == 0)
        {
            return;
        }

        object value = ItemValues[nIndex];
        ItemValues.RemoveAt(nIndex);
        ItemValues.Insert(nIndex - 1, value);

        ListItems.RemoveAt(nIndex);
        ListItems.Insert(nIndex - 1, item);

        for (int i = 0; i < ListItems.Count; i++)
        {
            ListItems[i].transform.SetSiblingIndex(i);
            ListItems[i].UpButton.interactable = i != 0;
            ListItems[i].DownButton.interactable = i != ListItems.Count - 1;
        }

        EditIndex = -1;
        CancelEditButton.gameObject.SetActive(false);

        UpdateValue(GetListValues());
    }

    void MoveItemDown(ListInputItem item)
    {
        int nIndex = ListItems.IndexOf(item);

        if (nIndex == ListItems.Count - 1)
        {
            return;
        }

        object value = ItemValues[nIndex];
        ItemValues.RemoveAt(nIndex);
        ItemValues.Insert(nIndex + 1, value);

        ListItems.RemoveAt(nIndex);
        ListItems.Insert(nIndex + 1, item);

        for (int i = 0; i < ListItems.Count; i++)
        {
            ListItems[i].transform.SetSiblingIndex(i);
            ListItems[i].UpButton.interactable = i != 0;
            ListItems[i].DownButton.interactable = i != ListItems.Count - 1;
        }

        EditIndex = -1;
        CancelEditButton.gameObject.SetActive(false);

        UpdateValue(GetListValues());
    }

    public override void ClearInputs()
    {
        foreach (ListInputItem item in ListItems)
        {
            Destroy(item.gameObject);
        }
        ListItems.Clear();
        ItemValues.Clear();
    }

    protected virtual object GetListValues()
    {   
        IList aList = (IList)Activator.CreateInstance(InputFieldType);
        aList.AddRange(ItemValues);

        return aList;
    }
}