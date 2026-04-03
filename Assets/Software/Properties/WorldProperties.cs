using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class WorldProperties
{
    public readonly World World;
    public readonly Dictionary<Type, WorldProperty> PropertiesList = new();

    public WorldProperties(World world, PrototypesManager prototypesManager, Dictionary<string, PropertyPrototype> aProperties)
    {
        foreach (PropertyPrototype propertyPrototype in aProperties.Values)
        {
            if (prototypesManager.CreatePropertyFromPrototype(world, propertyPrototype, out WorldProperty property))
            {
                PropertiesList.Add(property.GetType(), property);
            }
        }
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\
    
    public JObject ToJSON()
    {
        JObject json = new();

        foreach (var (type, property) in PropertiesList)
        {
            json[type.ToString()] = property.ToJSON();
        }

        return json;
    }

    public void FromJSON(JObject json)
    {
        foreach (var (type, property) in PropertiesList)
        {
            property.FromJSON(json[type.ToString()].ToObject<JObject>());
        }
    }

    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\

    public void Start()
    {
        foreach (Property property in PropertiesList.Values)
        {
            property.Start();
        }
    }

    public void Update()
    {
        foreach (Property property in PropertiesList.Values)
        {
            if (property.IsDisabled) { continue; }

            property.Update();
        }
    }

    public void PausedUpdate()
    {
        foreach (Property property in PropertiesList.Values)
        {
            if (property.IsDisabled) { continue; }

            property.PausedUpdate();
        }
    }

    public void Removed()
    {
        foreach (Property property in PropertiesList.Values)
        {
            if (property.IsDisabled) { continue; }

            property.Removed();
        }
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    public P GetProperty<P>() where P : Property
    {
        GetProperty(out P p);
        return p;
    }

    public bool GetProperty<P>(out P property) where P : Property
    {
        if (PropertiesList.TryGetValue(typeof(P), out WorldProperty p) && p.TryCast(out property))
        {
            return true;
        }

        property = null;
        return false;
    }

    public bool HasProperty<P>() where P : Property
    {
        return PropertiesList.ContainsKey(typeof(P));
    }

    public I GetInterface<I>()
    {
        GetInterface(out I i);
        return i;
    }

    public bool GetInterface<I>(out I i)
    {
        foreach (Property property in PropertiesList.Values)
        {
            if (property.TryCast(out i)) 
            { 
                return true; 
            }
        }

        i = default;
        return false;
    }
}