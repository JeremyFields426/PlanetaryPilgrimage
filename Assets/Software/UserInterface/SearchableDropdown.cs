using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SearchableDropdown : TMP_Dropdown
{
    Transform DropdownArrow;

    string SearchString = "";
    bool NavUpdated = false;

    protected override void Start()
    {
        base.Start();

        DropdownArrow = transform.Find("Arrow");
    }

    void Update()
    {
        UpdateDropdownArrow();

        if (IsExpanded)
        {
            if (!NavUpdated)
            {
                List<Toggle> aToggles = transform.GetComponentsInChildren<Toggle>(true).ToList();
                foreach (Toggle toggle in aToggles)
                {
                    toggle.navigation = new()
                    {
                        mode = Navigation.Mode.None
                    };
                }

                NavUpdated = true;
            }

            UpdateSearchString();
        }
        else
        {
            SearchString = "";
            NavUpdated = false;
        }
    }

    void UpdateDropdownArrow()
    {
        if (IsExpanded)
        {
            DropdownArrow.rotation = Quaternion.AngleAxis(180.0f, Vector3.right);
        }
        else
        {
            DropdownArrow.rotation = Quaternion.identity;
        }
    }

    void UpdateSearchString()
    {
        bool bKeyPressed = false;
        System.Array aAllKeyCodes = System.Enum.GetValues(typeof(KeyCode));
        foreach (KeyCode keyCode in aAllKeyCodes)
        {
            if (!Input.GetKeyDown(keyCode)) { continue; }

            if (keyCode == KeyCode.Backspace)
            {
                SearchString = "";
                continue;
            }

            if (keyCode == KeyCode.KeypadEnter)
            {
                bKeyPressed = true;
                continue;
            }

            string sKeyCode = keyCode.ToString();

            if (keyCode == KeyCode.Minus)
            {
                sKeyCode = " ";
            }

            if (sKeyCode.Length > 1) { continue; }

            char c = sKeyCode.ToLower()[0];

            if (!char.IsLetter(c) && c != ' ') { continue; }

            SearchString += c;
            bKeyPressed = true;
        }

        if (SearchString.Length == 0 && !bKeyPressed) { return; }

        for (int i = 0; i < options.Count; i++)
        {
            string sText = options[i].text.Replace("_", " ").ToLower();

            if (!sText.Contains(SearchString)) { continue; }

            value = i;
            break;
        }
    }
}