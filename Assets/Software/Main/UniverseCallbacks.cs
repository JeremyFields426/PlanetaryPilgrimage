using System;
using UnityEngine;

public class UniverseCallbacks
{
    public Action OnPlayerUpdated;

    public Action<World> OnWorldAdded;
    public Action<World> OnWorldRemoved;
    public Action<World> OnWorldUpdated;
    public Action<World> OnAimedWorldUpdated;
    public Action<World> OnSelectedWorldUpdated;

    public Action<Entity> OnEntityAdded;
    public Action<Entity> OnEntityUpdated;
    public Action<Entity> OnEntityRemoved;
    public Action<Entity> OnEntityPlaced;
    public Action OnAimedEntityUpdated;
    public Action OnSelectedEntitiesUpdated;
    public Action<Entity, Entity, string> OnUpdateEntityParent;
    public Action<Entity, string, string> OnUpdateChildPosition;

    public Action<BodyPart> OnBodyPartUpdated;
    public Action OnAimedBodyPartUpdated;
    public Action OnSelectedBodyPartsUpdated;

    public Action<GameAnimation> OnPlayAnimation;
    public Func<GameAnimation, bool> OnIsAnimationPlaying;
    public Action<Entity> OnStopAnimation;

    public Action<Entity> OnBuildingBlueprintUpdated;

    public Action<Entity> OnCharacterAdded;
    public Action<Entity> OnCharacterRemoved;
    public Action<Entity> OnPawnDead;

    public Action<Job> OnJobFinished;

    public Action<PathfindingProperty> OnPathCreated;
    public Action<PathfindingProperty> OnPathUpdated;

    public Action<GameSound> OnPlaySound;
    public Action<GameSound> OnUpdateSound;
    public Action<string> OnStopSound;

    public Action<GameParticles> OnPlayParticles;
    public Action<string> OnStopParticles;

    public Action OnGameResumed;
    public Action OnGamePaused;

    public void PlayAnimation(string sAnimationName, Entity entity, bool bLoop = false, bool bInterruptAnimations = true)
    {
        OnPlayAnimation?.Invoke(new(sAnimationName, entity, bLoop, bInterruptAnimations));
    }

    public bool IsAnimationPlaying(string sAnimationName, Entity entity)
    {
        return OnIsAnimationPlaying != null && OnIsAnimationPlaying.Invoke(new(sAnimationName, entity));
    }

    public void UpdateEntityParent(Entity entity, Entity parent, string sChildName)
    {
        OnUpdateEntityParent?.Invoke(entity, parent, sChildName);
    }
}