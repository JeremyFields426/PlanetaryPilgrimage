using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;

public class GameSoundController : MonoBehaviour
{
    [Header("Controllers")]
    public IHaveUniverse UniverseController;
    public AssetController AssetController;

    readonly Dictionary<GameSound, AudioSource> ActiveAudioSources = new();
    readonly Queue<AudioSource> PooledAudioSources = new();

    void OnEnable()
    {
        AssetController = FindAnyObjectByType<AssetController>();   

        Universe.Callbacks.OnGameResumed += ResumeSounds;
        Universe.Callbacks.OnGamePaused += PauseSounds;

        Universe.Callbacks.OnPlaySound += PlayGameSound;
        Universe.Callbacks.OnUpdateSound += UpdateSound;
        Universe.Callbacks.OnStopSound += StopGameSound;
    }

    public void Update()
    {
        if (Universe.IsPaused) { return; }

        RequeueInactiveSourcesToPool();
    }

    void ResumeSounds()
    {
        foreach (var (_, source) in ActiveAudioSources)
        {
            source.UnPause();
        }
    }

    void PauseSounds()
    {
        foreach (var (_, source) in ActiveAudioSources)
        {
            source.Pause();
        }
    }

    void PlayGameSound(GameSound gameSound)
    {
        if (ActiveAudioSources.ContainsKey(gameSound)) { return; }

        AudioSource source;

        if (PooledAudioSources.Count == 0)
        {
            GameObject obj = new("Audio Source");
            source = obj.AddComponent<AudioSource>();
            source.playOnAwake = false;
            obj.transform.SetParent(transform);
        }
        else
        {
            source = PooledAudioSources.Dequeue();
        }

        if (!AssetController.Sounds.TryGetValue(gameSound.Name, out AudioClip clip))
        {
            Debug.LogError("Failed to find the game sound name " + gameSound.Name);
            return;
        }

        ActiveAudioSources.Add(gameSound, source);
        source.clip = clip;
        source.mute = false;
        source.spatialBlend = gameSound.SpatialBlend;
        source.pitch = Random.Range(gameSound.Pitch.x, gameSound.Pitch.y);
        source.transform.position = gameSound.Position;

        source.Play();
    }

    void UpdateSound(GameSound gameSound)
    {
        if (!ActiveAudioSources.TryGetValue(gameSound, out AudioSource source)) { return; }

        source.spatialBlend = gameSound.SpatialBlend;
        source.pitch = Random.Range(gameSound.Pitch.x, gameSound.Pitch.y);
        source.transform.position = gameSound.Position;
    }

    void StopGameSound(string sSoundID)
    {
        foreach (var (gameSound, source) in ActiveAudioSources)
        {
            if (gameSound.ID == sSoundID)
            {
                source.Stop();
                ActiveAudioSources.Remove(gameSound);
                PooledAudioSources.Enqueue(source);

                break;
            }
        }
    }

    void RequeueInactiveSourcesToPool()
    {
        foreach (var (gameSound, source) in ActiveAudioSources.ToList())
        {
            if (source.isPlaying) { continue; }

            source.Stop();
            gameSound.SetStoppedPlaying(); 

            ActiveAudioSources.Remove(gameSound);
            PooledAudioSources.Enqueue(source);
        }
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    Universe Universe => UniverseController.Universe;
}