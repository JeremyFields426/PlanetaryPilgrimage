using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using UnityEngine;

public static class JSONUtils
{
    public static JsonSerializerSettings Settings = new() {
        Formatting = Formatting.Indented,
        TypeNameHandling = TypeNameHandling.All,
        Converters = new JsonConverter[] { new Vector3Converter(), new Vector3IntConverter(), new ColorConverter() }
    };

    public static JsonSerializerSettings DefaultSettingsWithConverters = new() {
        Converters = new JsonConverter[] { new Vector3Converter(), new Vector3IntConverter(), new ColorConverter() }
    };

    public static JsonSerializer Serializer = JsonSerializer.CreateDefault(Settings);

    public static JToken ToJSON(object obj)
    {
        return JToken.FromObject(obj, Serializer);
    }
}

public class Vector3Converter : JsonConverter<Vector3>
{
    public override void WriteJson(JsonWriter writer, Vector3 value, JsonSerializer serializer)
    {
        // Serialize Vector3 to an array of 3 floats (x, y, z)
        writer.WriteStartArray();
        writer.WriteValue(value.x);
        writer.WriteValue(value.y);
        writer.WriteValue(value.z);
        writer.WriteEndArray();
    }

    public override Vector3 ReadJson(JsonReader reader, System.Type objectType, Vector3 existingValue, bool hasExistingValue, JsonSerializer serializer)
    {
        // Deserialize the array of 3 floats into a Vector3
        var values = serializer.Deserialize<float[]>(reader);
        return new Vector3(values[0], values[1], values[2]);
    }
}

public class Vector3IntConverter : JsonConverter<Vector3Int>
{
    public override void WriteJson(JsonWriter writer, Vector3Int value, JsonSerializer serializer)
    {
        // Serialize Vector3 to an array of 3 floats (x, y, z)
        writer.WriteStartArray();
        writer.WriteValue(value.x);
        writer.WriteValue(value.y);
        writer.WriteValue(value.z);
        writer.WriteEndArray();
    }

    public override Vector3Int ReadJson(JsonReader reader, System.Type objectType, Vector3Int existingValue, bool hasExistingValue, JsonSerializer serializer)
    {
        // Deserialize the array of 3 floats into a Vector3
        var values = serializer.Deserialize<int[]>(reader);
        return new Vector3Int(values[0], values[1], values[2]);
    }
}

public class ColorConverter : JsonConverter<Color>
{
    public override void WriteJson(JsonWriter writer, Color value, JsonSerializer serializer)
    {
        // Serialize Color to an array of 4 floats (r, g, b, a)
        writer.WriteStartArray();
        writer.WriteValue(value.r);
        writer.WriteValue(value.g);
        writer.WriteValue(value.b);
        writer.WriteValue(value.a);
        writer.WriteEndArray();
    }

    public override Color ReadJson(JsonReader reader, System.Type objectType, Color existingValue, bool hasExistingValue, JsonSerializer serializer)
    {
        // Deserialize the array of 4 floats into a Color
        var values = serializer.Deserialize<float[]>(reader);
        return new Color(values[0], values[1], values[2], values[3]);
    }
}