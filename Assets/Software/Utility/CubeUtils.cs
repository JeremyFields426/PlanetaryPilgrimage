using System.Collections.Generic;
using UnityEngine;

public static class CubeUtils
{
    public static readonly Vector3[] FaceDirections =
    {
        Vector3.up,
        Vector3.down,
        Vector3.right,
        Vector3.left,
        Vector3.forward,
        Vector3.back
    };

    public static readonly string[] DirectionNames =
    {
        "Up",
        "Down",
        "Right",
        "Left",
        "Forward",
        "Backward"
    };

    public static void GetRightAndForwardDirectionsFromUp(Vector3 up, out Vector3 right, out Vector3 forward)
    {
        if (up == Vector3.up)
            forward = Vector3.forward;
        else if (up == Vector3.down)
            forward = Vector3.back;
        else
            forward = Vector3.up;

        right = Vector3.Cross(-forward, up);
    }

    public static string GetFaceName(Vector3 up)
    {
        if (up == Vector3.up)
            return "Up";
        if (up == Vector3.down)
            return "Down";
        if (up == Vector3.right)
            return "Right";
        if (up == Vector3.left)
            return "Left";
        if (up == Vector3.forward)
            return "Forward";
        if (up == Vector3.back)
            return "Back";

        return "None";
    }
}