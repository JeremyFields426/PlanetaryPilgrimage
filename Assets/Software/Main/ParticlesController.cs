using UnityEngine;

public class GameParticles
{
    public string ID;
    public string ParticlesName;
    public Vector3 Position;
    public Quaternion Rotation;

    public GameParticles(string sID, string sParticlesName, Vector3 position, Quaternion rotation)
    {
        ID = sID;
        ParticlesName = sParticlesName;
        Position = position;
        Rotation = rotation;
    }
}