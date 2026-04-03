using System;
using System.Collections.Generic;

public class Prototype
{
    public string Name;
    public Dictionary<string, PropertyPrototype> Properties = new();

    public Prototype()
    {

    }

    public Prototype(string Name, Dictionary<string, PropertyPrototype> Properties)
    {
        this.Name = Name;
        this.Properties = Properties;
    }

    public bool HasProperty<P>() where P : PropertyPrototype
    {
        return Properties.ContainsKey(typeof(P).ToString());
    }
}