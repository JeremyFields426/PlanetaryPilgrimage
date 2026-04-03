using System;
using UnityEngine;

public class UniverseControls
{
    public bool LeftClick;
    public bool RightClick;
    public bool LeftShift;

    public Func<Vector3> MousePositionFunc;
    public Func<Vector3> MouseDirectionFunc;
    public Vector3 MousePosition => MousePositionFunc();
    public Vector3 MouseDirection => MouseDirectionFunc();

    public Vector3 MoveInput;
    public Vector3 RotationInput;
}