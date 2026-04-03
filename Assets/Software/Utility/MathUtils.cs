using System;
using UnityEngine;

public static class MathUtils
{
    public static readonly float GravitationalConstant = 0.0001f;

    public static float MinMax(float fValue, float fMin, float fMax)
    {
        return Mathf.Max(Mathf.Min(fValue, fMax), fMin);
    }

    public static int MinMax(int nValue, int nMin, int nMax)
    {
        return Mathf.Max(Mathf.Min(nValue, nMax), nMin);
    }

    public static Vector2 GetPointOnCircle(Vector2 origin, float radius, float degrees)
    {
        if (radius == 0) { return origin; }

        float radians = degrees * (Mathf.PI / 180.0f);

        Vector2 position = Vector2.zero;

        position.x = origin.x + (radius * Mathf.Cos(radians));
        position.y = origin.y + (radius * Mathf.Sin(radians));

        return position;
    }

    public static float Round(float fValue, int nDecimalPlaces)
    {
        return (float)Math.Round((double)fValue, nDecimalPlaces);
    }
}