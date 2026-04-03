using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
public class ParticlesPrefab
{
    public string Name;
    public GameObject Prefab;
}

public class GameParticlesController : MonoBehaviour
{
    [Header("Controllers")]
    public IHaveUniverse UniverseController;
    public AssetController AssetController;

    [Header("Prefabs")]
    public List<ParticlesPrefab> Particles = new();

    readonly Dictionary<GameParticles, GameObject> ActiveParticles = new();

    void OnEnable()
    {
        AssetController = FindAnyObjectByType<AssetController>();  

        Universe.Callbacks.OnGameResumed += ResumeParticles;
        Universe.Callbacks.OnGamePaused += PauseParticles;

        Universe.Callbacks.OnPlayParticles += PlayParticles;
        Universe.Callbacks.OnStopParticles += StopParticles;
    }

    public void Update()
    {
        if (Universe.IsPaused) { return; }

        RequeueInactiveSourcesToPool();
    }

    void ResumeParticles()
    {
        foreach (var (_, particlesObj) in ActiveParticles)
        {
            if (particlesObj.TryGetComponent(out ParticleSystem particleSystem))
            {
                particleSystem.Play();
            }
        }
    }

    void PauseParticles()
    {
        foreach (var (_, particlesObj) in ActiveParticles)
        {
            if (particlesObj.TryGetComponent(out ParticleSystem particleSystem))
            {
                particleSystem.Stop();
            }
        }
    }

    void PlayParticles(GameParticles gameParticles)
    {
        foreach (ParticlesPrefab particlesPrefab in Particles)
        {
            if (particlesPrefab.Name != gameParticles.ParticlesName) { continue; }

            GameObject particlesObj = Instantiate(particlesPrefab.Prefab, gameParticles.Position, gameParticles.Rotation, transform);

            ActiveParticles.Add(gameParticles, particlesObj);

            if (particlesObj.TryGetComponent(out ParticleSystem particleSystem))
            {
                particleSystem.Play();
            }
        }
    }

    void StopParticles(string sParticlesID)
    {
        foreach (var (gameParticles, particlesObj) in ActiveParticles)
        {
            if (gameParticles.ID == sParticlesID)
            {
                if (particlesObj.TryGetComponent(out ParticleSystem particleSystem))
                {
                    particleSystem.Play();
                }

                ActiveParticles.Remove(gameParticles);
                Destroy(particlesObj);

                break;
            }
        }
    }

    void RequeueInactiveSourcesToPool()
    {
        foreach (var (gameParticles, particlesObj) in ActiveParticles.ToList())
        {
            if (!particlesObj.TryGetComponent(out ParticleSystem particleSystem) || particleSystem.isPlaying) { continue; }

            particleSystem.Stop();

            ActiveParticles.Remove(gameParticles);
        }
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    Universe Universe => UniverseController.Universe;
}