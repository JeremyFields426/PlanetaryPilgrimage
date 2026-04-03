using System;
using System.Collections.Generic;
using UnityEngine;

public class GameSoundManager
{
    readonly Universe Universe;

    public Dictionary<string, GameSound> RepeatingSounds { get; protected set; } = new();

    public GameSoundManager(Universe universe)
    {
        Universe = universe;
    }

    public void Update()
    {
        foreach (GameSound gameSound in RepeatingSounds.Values)
        {
            if (gameSound.ShouldStartRepeat())
            {
                Universe.Callbacks.OnPlaySound?.Invoke(gameSound);
            }
        }
    }

    public void PlaySound(string sSoundName, Vector3 position)
    {
        if (sSoundName == "") { return; }

        GameSound gameSound = new(Guid.NewGuid().ToString() + " " + sSoundName, sSoundName, position);
        Universe.Callbacks.OnPlaySound?.Invoke(gameSound);
    }

    public void PlaySound(string sSoundID, string sSoundName, Vector3 position)
    {
        if (sSoundName == "") { return; }

        GameSound gameSound = new(sSoundID + " " + sSoundName, sSoundName, position);
        Universe.Callbacks.OnPlaySound?.Invoke(gameSound);
    }

    public void PlayReapetingSound(string sSoundID, string sSoundName, Vector3 position, float fRepetitionIntervalSec)
    {
        if (sSoundName == "") { return; }
        if (RepeatingSounds.ContainsKey(sSoundID + " " + sSoundName)) { return; }

        GameSound gameSound = new(sSoundID + " " + sSoundName, sSoundName, position, fRepetitionIntervalSec);
        RepeatingSounds.Add(gameSound.ID, gameSound);
        Universe.Callbacks.OnPlaySound?.Invoke(gameSound);
    }

    public void UpdateRepeatingSoundPosition(string sSoundID, string sSoundName, Vector3 position)
    {
        if (!RepeatingSounds.TryGetValue(sSoundID + " " + sSoundName, out GameSound gameSound)) { return; }

        gameSound.Position = position;
        Universe.Callbacks.OnUpdateSound?.Invoke(gameSound);
    }

    public void StopSound(string sSoundID, string sSoundName)
    {
        RepeatingSounds.Remove(sSoundID + " " + sSoundName);
        Universe.Callbacks.OnStopSound?.Invoke(sSoundID + " " + sSoundName);
    }
}