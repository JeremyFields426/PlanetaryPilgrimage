using System.Collections.Generic;
using UnityEngine;

public class EntityDescription
{
    public readonly string Information;
    public readonly Dictionary<string, DescriptionPart> Descriptions = new();
    public readonly Dictionary<string, StatusPart> Statuses = new();
    public readonly Dictionary<string, StatusPart> Skills = new();

    public EntityDescription(string sInformation)
    {
        Information = sInformation;
    }

    public void Update(string sName, string sDescription)
    {
        if (sDescription == "")
        {
            Remove(sName);
            return;
        }

        DescriptionPart part = new(sName, sDescription);

        if (Descriptions.ContainsKey(sName))
        {
            Descriptions[sName] = part;
        }
        else
        {
            Descriptions.Add(sName, part);
        }
    }

    public void Update(string sName, string sIcon, float fCurrentValue, float fMaxValue, string sUnits = "")
    {
        StatusPart part = new(sName, sIcon, fCurrentValue, fMaxValue, sUnits);

        if (Statuses.ContainsKey(sName))
        {
            Statuses[sName] = part;
        }
        else
        {
            Statuses.Add(sName, part);
        }
    }

    public void Update(string sName, string sIcon, float fMinValue, float fCurrentValue, float fMaxValue, float fPercent, string sUnits = "")
    {
        StatusPart part = new(sName, sIcon, fMinValue, fCurrentValue, fMaxValue, fPercent, sUnits);

        if (Statuses.ContainsKey(sName))
        {
            Statuses[sName] = part;
        }
        else
        {
            Statuses.Add(sName, part);
        }
    }

    public void UpdateSkills(string sName, string sIcon, float fMinValue, float fCurrentValue, float fMaxValue, float fPercent, string sUnits = "", bool bIsPrefix = false)
    {
        StatusPart part = new(sName, sIcon, fMinValue, fCurrentValue, fMaxValue, fPercent, sUnits)
        {
            IsPrefix = bIsPrefix
        };

        if (Skills.ContainsKey(sName))
        {
            Skills[sName] = part;
        }
        else
        {
            Skills.Add(sName, part);
        }
    }

    public void SetColors(string sName, Color fullColor, Color halfColor, Color quarterColor)
    {
        if (Statuses.ContainsKey(sName))
        {
            Statuses[sName].FullColor = fullColor;
            Statuses[sName].HalfColor = halfColor;
            Statuses[sName].QuarterColor = quarterColor;
        }
    }

    public void Remove(string sName)
    {
        Descriptions.Remove(sName);
        Statuses.Remove(sName);
    }

    public void Clear()
    {
        Descriptions.Clear();
        Statuses.Clear();
    }

    public string Aggregate()
    {
        string sDescription = "";
        foreach (DescriptionPart part in Descriptions.Values)
        {
            sDescription += part.Description + "\n";
        }

        if (Descriptions.Count > 0)
        {
            sDescription += "\n" + Information;
        }
        else
        {
            sDescription += Information;
        }

        return sDescription;
    }
}

public class DescriptionPart
{
    public string Name;
    public string Description;

    public DescriptionPart(string sName, string sDescription)
    {
        Name = sName;
        Description = sDescription;
    }
}

public class StatusPart
{
    public string Name;
    public string Icon;
    public float StatusPercent;
    public float MinStatusValue;
    public float CurrentStatusValue;
    public float MaxStatusValue;
    public string Units;
    public bool IsPrefix;

    public Color FullColor = Color.white;
    public Color HalfColor = Color.white;
    public Color QuarterColor = Color.white;

    public StatusPart(string sName, string sIcon, float fCurrentValue, float fMaxValue, string sUnits = "")
    {
        Name = sName;
        Icon = sIcon;
        CurrentStatusValue = fCurrentValue;
        MaxStatusValue = fMaxValue;
        Units = sUnits;

        StatusPercent = CurrentStatusValue / MaxStatusValue;
    }

    public StatusPart(string sName, string sIcon, float fMinValue, float fCurrentValue, float fMaxValue, float fPercent, string sUnits = "")
    {
        Name = sName;
        Icon = sIcon;
        MinStatusValue = fMinValue;
        CurrentStatusValue = fCurrentValue;
        MaxStatusValue = fMaxValue;
        Units = sUnits;

        StatusPercent = fPercent;
    }

    public Color CurrentColor { get {
        if (StatusPercent > 0.5f)
        {
            return Color.Lerp(HalfColor, FullColor, (StatusPercent - 0.5f) / 0.5f);
        }
        else if (StatusPercent > 0.25f)
        {
            return Color.Lerp(QuarterColor, HalfColor, (StatusPercent - 0.25f) / 0.25f);
        }
        else
        {
            return QuarterColor;
        }
    } }
}