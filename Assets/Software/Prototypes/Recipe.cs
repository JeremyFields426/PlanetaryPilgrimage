using System.Collections.Generic;

public class Recipe : Prototype
{
    public string ActionName = "";
    public string JobVerbPrefix = "";
    public string CraftingIcon = "";
    public int TimeToCompleteSec = 0;
    public string AssociatedSkill = "";
    public int ExperienceGained = 0;
    public string CraftSound = "";
    public string CompleteSound = "";
    public List<WorkMaterial> Inputs = new();
    public List<WorkMaterial> Outputs = new();
    public List<string> CraftingTables = new();
}
