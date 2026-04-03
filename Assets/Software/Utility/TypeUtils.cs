using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class ObjectAttribute
{
    public string VariableName;
    public string DisplayName;
    public Type Type;
    public object Value;

    public ObjectAttribute(string sVariableName, Type type, object value)
    {
        VariableName = sVariableName;
        DisplayName = sVariableName;
        Type = type;
        Value = value;
    }

    public ObjectAttribute(string sVariableName, string sDisplayName, Type type, object value)
    {
        VariableName = sVariableName;
        DisplayName = sDisplayName;
        Type = type;
        Value = value;
    }
}

public static class TypeUtils
{
    public static bool TryCast<T>(this object obj, out T result)
    {
        if (obj is T t)
        {
            result = t;
            return true;
        }

        result = default;
        return false;
    }

    public static T Cast<T>(this object obj)
    {
        return obj is T t ? t : default;
    }

    public static Color CreateRBG(float r, float g, float b, float a = 255.0f)
    {
        return new(r / 255f, g / 255f, b / 255f, a / 255f);
    }

    public static bool IsTypeList(Type listType, out Type itemType)
    {
        itemType = default;

        if (!listType.IsGenericType || listType.GetGenericTypeDefinition() != typeof(List<>)) { return false; }

        Type[] aGenericArguments = listType.GetGenericArguments();

        if (aGenericArguments.Length == 0) { return false; }

        itemType = aGenericArguments[0];
        return true;
    }

    public static bool GetAttributes(object obj, HashSet<string> aIgnoreAttributes, out List<ObjectAttribute> aAttributes)
    {
        aAttributes = new();

        foreach(FieldInfo fieldInfo in obj.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            if (aIgnoreAttributes.Contains(fieldInfo.Name)) { continue; }

            object value = fieldInfo.GetValue(obj);

            aAttributes.Add(new ObjectAttribute(fieldInfo.Name, fieldInfo.FieldType, value));
        }

        return true;
    }

    public static bool GetAttributes(object obj, Type type, HashSet<string> aIgnoreAttributes, out List<ObjectAttribute> aAttributes)
    {
        aAttributes = new();

        foreach(FieldInfo fieldInfo in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            if (aIgnoreAttributes.Contains(fieldInfo.Name)) { continue; }

            object value = null;
            if (obj is not null)
            {
                value = fieldInfo.GetValue(obj);
            }

            aAttributes.Add(new ObjectAttribute(fieldInfo.Name, fieldInfo.FieldType, value));
        }

        return true;
    }
}