using System;

public class EntityAction
{
    public string Name { get; set; }
    public string Icon { get; set; }
    public Action Action { get; set; }
    public string Faction { get; set; } = FactionManager.NONE_FACTION;

    public EntityAction(string sName, string sIcon, Action fnAction)
    {
        Name = sName;
        Icon = sIcon;
        Action = fnAction;
    }

    public EntityAction(string sName, string sIcon, string sFaction, Action fnAction)
    {
        Name = sName;
        Icon = sIcon;
        Faction = sFaction;
        Action = fnAction;
    }
}