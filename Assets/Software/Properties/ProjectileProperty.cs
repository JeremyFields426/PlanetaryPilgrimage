using System;
using System.Collections.Generic;
using System.Xml;
using UnityEngine;

public class ProjectileProperty : EntityProperty
{
    public readonly ProjectilePrototype Prototype;

    public Entity Wielder { get; protected set; }

    Vector3 StartingPosition;
    Vector3 Velocity;

    public ProjectileProperty(Entity entity, ProjectilePrototype prototype) : base(entity)
    {
        Prototype = prototype;
    }

    public override void Update()
    {
        if (Wielder == null) { return; }

        if (Raycaster.RaycastEntity(Entity.CurrentRelativePosition, Velocity.normalized, 0.5f, new(), out Entity target))
        {
            if (target.Faction != Entity.Faction && target.GetProperty(out HealthProperty targetHealth))
            {
                targetHealth.DecreaseHealth(Prototype.Damage);
                EntityManager.RemoveEntity(Entity);

                GameSoundManager.PlaySound(Prototype.TargetHitSound, target.CurrentRelativePosition);

                if (target.GetInterface(out ICanAttack attack) && Wielder.GetProperty(out HealthProperty wielderHealth))
                {
                    attack.SetAttacker(wielderHealth);
                }
            }

            if (target.Prototype.BlocksTravel)
            {
                EntityManager.RemoveEntity(Entity);

                GameSoundManager.PlaySound(Prototype.ObstacleHitSound, target.CurrentRelativePosition);
            }
        }

        Vector3 position = Entity.CurrentRelativePosition + Velocity * Time.deltaTime;
        Entity.UpdatePositionAndRotation(position, Entity.CurrentRelativeRotation);

        if (StartingPosition.GetDistanceTo(position) > Prototype.MaxDistance)
        {
            EntityManager.RemoveEntity(Entity);
        }
    }

    public void Shoot(Entity wielder, Entity target)
    {
        Wielder = wielder;

        StartingPosition = wielder.CurrentRelativePosition;
        Entity.ModelName = Prototype.ProjectileModelName;
        
        Vector3 direction = wielder.CurrentRelativePosition.GetDirectionTo(target.CurrentRelativePosition);
        Velocity = direction * Prototype.Speed;

        Entity.UpdatePositionAndRotation(StartingPosition, direction.GetRotation());
        
        EntityManager.AddEntity(Entity);
    }

    ////////////////// SAVING AND LOADING \\\\\\\\\\\\\\\\\\\

    

    /////////////////////////// \\\\\\\\\\\\\\\\\\\\\\\\\\\\\


}

public class ProjectilePrototype : PropertyPrototype
{
    public float Damage = 0f;
    public float Speed = 0f;
    public float MaxDistance = 0f;
    public string ProjectileModelName = "";
    public string TargetHitSound = "";
    public string ObstacleHitSound = "";
}
