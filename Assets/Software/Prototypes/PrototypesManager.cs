using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;

public enum AttributeOption
{
    None,
    Models,
    Sounds,
    Images,
    Entities,
    Blueprints,
    Worlds,
    Recipes,
    Directions,
    MultiText,
    Animations,
    Factions
}

public class PrototypesManager
{
    public string PathName { get; protected set; }

    public Dictionary<string, Prototype> Prototypes = new();
    public List<string> PrototypeTypes = new();
    public List<string> PropertyPrototypeTypes = new();
    public Dictionary<Type, Type> PrototypeToProperty = new();

    public readonly List<string> ModelAttributeOptions = new();
    public readonly List<string> SoundAttributeOptions = new();
    public readonly List<string> ImageAttributeOptions = new();
    public readonly List<string> AnimationAttributeOptions = new();
    public Dictionary<string, AttributeOption> OptionNamesForAttributes = new();

    public PrototypesManager(string sPrototypesFileName)
    {
        PathName = Path.Combine(Application.streamingAssetsPath, "Configuration", sPrototypesFileName + ".json");

        CacheAttributeOptions();
        CachePrototypeTypes();

        LoadPrototypes();
        LoadAttributeOptions();
    }

    ///////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\

    public void SavePrototypes()
    {
        using StreamWriter writer = new(PathName);

        string sJSON = JsonConvert.SerializeObject(Prototypes, JSONUtils.Settings);
        writer.Write(sJSON);
    }

    public void LoadPrototypes()
    {
        using StreamReader reader = new(PathName);

        string sJSON = reader.ReadToEnd();
        Prototypes = JsonConvert.DeserializeObject<Dictionary<string, Prototype>>(sJSON, JSONUtils.Settings);
    }

    public void SaveAttributeOptions()
    {
        string sPathName = Path.Combine(Application.streamingAssetsPath, "Configuration", "Options.json");
        using StreamWriter writer = new(sPathName);

        string sJSON = JsonConvert.SerializeObject(OptionNamesForAttributes, JSONUtils.Settings);
        writer.Write(sJSON);
    }

    public void LoadAttributeOptions()
    {
        string sPathName = Path.Combine(Application.streamingAssetsPath, "Configuration", "Options.json");
        using StreamReader reader = new(sPathName);

        string sJSON = reader.ReadToEnd();
        OptionNamesForAttributes = JsonConvert.DeserializeObject<Dictionary<string, AttributeOption>>(sJSON, JSONUtils.Settings);
    }

    /////////////////// DATA COLLECTION \\\\\\\\\\\\\\\\\\\\

    void CacheAttributeOptions()
    {
        HashSet<string> aModelAttributeOptions = new();
        string sModelsPath = Path.Combine(Application.streamingAssetsPath, "Models");
        string[] aModelExtensions = new string[] { "*.gltf", "*.glb" };
        foreach (string sModelExtension in aModelExtensions)
        {
            foreach (string sModelPath in Directory.GetFiles(sModelsPath, sModelExtension, SearchOption.AllDirectories))
            {
                aModelAttributeOptions.Add(Path.GetFileNameWithoutExtension(sModelPath));
            }
        }
        ModelAttributeOptions.AddRange(aModelAttributeOptions);
        ModelAttributeOptions.Sort();

        HashSet<string> aImageAttributeOptions = new();
        string sImagesPath = Path.Combine(Application.streamingAssetsPath, "Images");
        string[] aImageExtensions = new string[] { "*.jpg", "*.png", "*.jpeg" };
        foreach (string sImageExtension in aImageExtensions)
        {
            foreach (string sImagePath in Directory.GetFiles(sImagesPath, sImageExtension, SearchOption.AllDirectories))
            {
                aImageAttributeOptions.Add(Path.GetFileNameWithoutExtension(sImagePath));
            }
        }
        ImageAttributeOptions.AddRange(aImageAttributeOptions);
        ImageAttributeOptions.Sort();

        HashSet<string> aSoundAttributeOptions = new();
        string sSoundsPath = Path.Combine(Application.streamingAssetsPath, "Sounds");
        string[] aSoundExtensions = new string[] { "*.mp3", "*.wav" };
        foreach (string sSoundExtension in aSoundExtensions)
        {
            foreach (string sSoundPath in Directory.GetFiles(sSoundsPath, sSoundExtension, SearchOption.AllDirectories))
            {
                aSoundAttributeOptions.Add(Path.GetFileNameWithoutExtension(sSoundPath));
            }
        }
        SoundAttributeOptions.AddRange(aSoundAttributeOptions);
        SoundAttributeOptions.Sort();
    }

    void CachePrototypeTypes()
    {
        PrototypeTypes = AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(s => s.GetTypes())
            .Where(p => typeof(Prototype).IsAssignableFrom(p) && p != typeof(Prototype))
            .Map((type) => type.ToString());

        PropertyPrototypeTypes = AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(s => s.GetTypes())
            .Where(p => typeof(PropertyPrototype).IsAssignableFrom(p) && p != typeof(PropertyPrototype))
            .Map((type) => type.ToString());

        List<Type> aProperties = AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(s => s.GetTypes())
            .Where(p => typeof(Property).IsAssignableFrom(p) && p != typeof(Property))
            .ToList();

        foreach (Type propertyType in aProperties)
        {
            List<ConstructorInfo> aConstructors = propertyType.GetConstructors().ToList();

            foreach (ConstructorInfo constructor in aConstructors)
            {
                List<ParameterInfo> aParameters = constructor.GetParameters().ToList();

                if (aParameters.Count != 2) { continue; }

                Type prototypeType = aParameters[1].ParameterType;
                PrototypeToProperty.Add(prototypeType, propertyType);
                break;
            }
        }
    }

    ///////////////////// PROTOTYPES \\\\\\\\\\\\\\\\\\\\\\
    
    public bool AddPrototype(string sPrototypeName, Type PrototypeType, out Prototype prototype)
    {
        prototype = (Prototype)Activator.CreateInstance(PrototypeType);
        prototype.Name = sPrototypeName;

        Prototypes.Add(sPrototypeName, prototype);

        return true;
    }

    public bool RemovePrototype(string sPrototypeName)
    {
        return Prototypes.Remove(sPrototypeName);
    }

    public bool UpdatePrototypeAttribute(string sPrototypeName, string sAttributeName, object value)
    {
        if (!GetPrototype(sPrototypeName, out Prototype prototype)) { return false; }

        FieldInfo fieldInfo = prototype.GetType().GetField(sAttributeName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        fieldInfo.SetValue(prototype, value);

        return true;
    }

    ///////////////////// PROPERTIES \\\\\\\\\\\\\\\\\\\\\\
    
    public bool AddPropertyPrototype(string sPrototypeName, string sPropertyPrototypeType, out PropertyPrototype propertyPrototype)
    {   
        propertyPrototype = null;

        if (!GetPrototype(sPrototypeName, out Prototype prototype)) { return false; }

        propertyPrototype = (PropertyPrototype)Activator.CreateInstance(Type.GetType(sPropertyPrototypeType));
        prototype.Properties.Add(sPropertyPrototypeType, propertyPrototype);

        return true;
    }

    public bool RemovePropertyPrototype(string sPrototypeName, string sPropertyPrototypeType)
    {
        if (!GetPrototype(sPrototypeName, out Prototype prototype)) { return false; }

        return prototype.Properties.Remove(sPropertyPrototypeType);
    }

    public bool UpdatePropertyPrototypeAttribute(string sPrototypeName, string sPropertyPrototypeType, string sAttributeName, object value)
    {
        if (!GetPrototype(sPrototypeName, out Prototype prototype)) { return false; }

        if (!prototype.Properties.TryGetValue(sPropertyPrototypeType, out PropertyPrototype propertyPrototype)) { return false; }

        FieldInfo fieldInfo = propertyPrototype.GetType().GetField(sAttributeName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        fieldInfo.SetValue(propertyPrototype, value);

        return true;
    }

    public bool CreatePropertyFromPrototype(Entity entity, PropertyPrototype prototype, out EntityProperty property)
    {
        property = null;
        Type prototypeType = prototype.GetType();

        if (!PrototypeToProperty.TryGetValue(prototypeType, out Type propertyType)) { return false; }

        property = (EntityProperty)Activator.CreateInstance(propertyType, entity, prototype);
        return true;
    }

    public bool CreatePropertyFromPrototype(World world, PropertyPrototype prototype, out WorldProperty property)
    {
        property = null;
        Type prototypeType = prototype.GetType();

        if (!PrototypeToProperty.TryGetValue(prototypeType, out Type propertyType)) { return false; }

        property = (WorldProperty)Activator.CreateInstance(propertyType, world, prototype);
        return true;
    }

    ///////////////////// ATTRIBUTES \\\\\\\\\\\\\\\\\\\\\\
    
    public AttributeOption GetAttributeOptionName(string sAttributeName)
    {
        if (OptionNamesForAttributes.TryGetValue(sAttributeName, out AttributeOption eOptionName))
        {
            return eOptionName;
        }

        return AttributeOption.None;
    }

    public void SetAttributeOptions(string sAttributeName, AttributeOption eOptionName)
    {
        if (OptionNamesForAttributes.ContainsKey(sAttributeName))
        {
            OptionNamesForAttributes[sAttributeName] = eOptionName;
        }
        else
        {
            OptionNamesForAttributes.Add(sAttributeName, eOptionName);
        }
    }

    public List<string> GetAttributeOptions(string sAttributeName)
    {
        GetAttributeOptions(sAttributeName, out List<string> aOptions);
        return aOptions;
    }

    public bool GetAttributeOptions(string sAttributeName, out List<string> aOptions)
    {
        aOptions = new();

        if (!OptionNamesForAttributes.TryGetValue(sAttributeName, out AttributeOption eOptionName))
        {
            return false;
        }

        aOptions.Add("");

        switch (eOptionName)
        {
            case AttributeOption.Models:
                aOptions.AddRange(ModelAttributeOptions);
                break;
            case AttributeOption.Sounds:
                aOptions.AddRange(SoundAttributeOptions);
                break;
            case AttributeOption.Images:
                aOptions.AddRange(ImageAttributeOptions);
                break;
            case AttributeOption.Entities:
                aOptions.AddRange(GetPrototypes<EntityPrototype>().Map((e) => e.Name));
                break;
            case AttributeOption.Blueprints:
                aOptions.AddRange(GetPrototypes<Blueprint>().Map((e) => e.Name));
                break;
            case AttributeOption.Factions:
                aOptions.AddRange(GetPrototypes<FactionPrototype>().Map((e) => e.Name));
                break;
            case AttributeOption.Worlds:
                aOptions.AddRange(GetPrototypes<WorldPrototype>().Map((e) => e.Name));
                break;
            case AttributeOption.Recipes:
                aOptions.AddRange(GetPrototypes<Recipe>().Map((e) => e.Name));
                break;
            case AttributeOption.Directions:
                aOptions.AddRange(CubeUtils.DirectionNames);
                break;
            case AttributeOption.Animations:
                aOptions.AddRange(AnimationAttributeOptions);
                break;
        }

        return aOptions.Count > 1;
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    public bool Contains(string sPrototypeName)
    {
        return Prototypes.ContainsKey(sPrototypeName);
    }

    public P GetPrototype<P>(string sPrototypeName) where P : Prototype
    {
        GetPrototype(sPrototypeName, out P prototype);
        return prototype;
    }

    public bool GetPrototype<P>(string sPrototypeName, out P prototype) where P : Prototype
    {
        prototype = default;
        return Prototypes.TryGetValue(sPrototypeName, out Prototype p) && p.TryCast(out prototype);
    }

    public List<P> GetPrototypes<P>() where P : Prototype
    {
        List<P> aPrototypes = new();

        foreach (Prototype p in Prototypes.Values)
        {
            if (p.TryCast(out P prototype))
            {
                aPrototypes.Add(prototype);
            }
        }

        return aPrototypes;
    }

    public bool GetPropertyPrototype<P>(string sPrototypeName, out P propertyPrototype) where P : PropertyPrototype
    {
        propertyPrototype = default;
        return Prototypes.TryGetValue(sPrototypeName, out Prototype p) && p.TryCast(out propertyPrototype);
    }
}
