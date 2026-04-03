using UnityEngine;

public class GameSound
{
    public string ID { get; protected set; }
    public string Name { get; protected set; }
    public Vector3 Position { get; set; }
    public float SpatialBlend { get; set; } = 0.95f;
    public Vector2 Pitch { get; set; } = new(0.6f, 1.1f);

    public float RepetitionIntervalSec { get; protected set; }

    bool IsPlaying;
    float LastPlayedTime;

    public GameSound(string sSoundID, string sSoundName, Vector3 position, float fRepetitionIntervalSec = 0f)
    {
        ID = sSoundID;
        Name = sSoundName;
        Position = position;
        IsPlaying = true;
        RepetitionIntervalSec = fRepetitionIntervalSec;
    }

    public void SetStoppedPlaying()
    {
        IsPlaying = false;
        LastPlayedTime = Time.time;
    }

    public bool ShouldStartRepeat()
    {
        if (!IsPlaying && (Time.time - LastPlayedTime) > RepetitionIntervalSec)
        {
            IsPlaying = true;
            return true;
        }

        return false;
    }

    /////////////////////// OPERATORS \\\\\\\\\\\\\\\\\\\\\\\\

    public override bool Equals(object obj)
    {
        if (obj is not GameSound other) { return false; }

        return ID == other.ID;
    }

    public override int GetHashCode()
    {
        return ID.GetHashCode();
    }
}