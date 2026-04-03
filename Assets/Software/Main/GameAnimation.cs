using UnityEngine;

public class GameAnimation
{
    public string Name;
    public Entity Entity;
    public bool Loop;
    public bool Interrupt;

    public GameAnimation(string sName, Entity entity, bool bLoop = false, bool bInterruptAnimations = true)
    {
        Name = sName;
        Entity = entity;
        Loop = bLoop;
        Interrupt = bInterruptAnimations;
    }
}