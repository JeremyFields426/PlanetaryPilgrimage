using System.Collections.Generic;
using UnityEngine;

public abstract class EntityRaycaster
{
    protected Universe Universe;

    public void SetUniverse(Universe universe)
    {
        Universe = universe;
    }

    public abstract bool Raycast(Vector3 position, Vector3 direction, float fDistance, HashSet<string> aIgnored, out Vector3 hit);

    public abstract bool RaycastEntity(Vector3 position, Vector3 direction, float fDistance, HashSet<string> aIgnored, out Entity entity);
    public abstract bool RaycastBodyPart(Vector3 position, Vector3 direction, float fDistance, out BodyPart bodyPart);

    public abstract bool HasLineOfSite(Vector3 position, Entity target, float fDistance);
    public abstract bool HasLineOfSite(Vector3 position, Vector3 targetPosition, Entity targetEntity, float fDistance);
}

public class UnityEntityRaycaster : EntityRaycaster
{
    readonly RaycastHit[] RaycastHits;
    public EntityController EntityController;

    public UnityEntityRaycaster()
    {
        RaycastHits = new RaycastHit[100];
    }

    public override bool Raycast(Vector3 position, Vector3 direction, float fRaycastDistance, HashSet<string> aIgnored, out Vector3 hit)
    {
        hit = Vector3.zero;

        int nCount = Physics.RaycastNonAlloc(position, direction, RaycastHits, fRaycastDistance);
        foreach (RaycastHit raycastHit in GetSortedRaycastHits(position, nCount))
        {
            if (aIgnored.Contains(raycastHit.transform.gameObject.name)) { continue; }
            if (raycastHit.transform.TryGetComponentInParent(out EntityComponent entityComponent) && aIgnored.Contains(entityComponent.gameObject.name)) { continue; }

            hit = raycastHit.point;
            return true;
        }

        return false;
    }

    public override bool RaycastEntity(Vector3 position, Vector3 direction, float fDistance, HashSet<string> aIgnored, out Entity entity)
    {
        entity = null;

        int nCount = Physics.RaycastNonAlloc(position, direction, RaycastHits, fDistance);
        foreach (RaycastHit raycastHit in GetSortedRaycastHits(position, nCount))
        {
            if (!raycastHit.transform.TryGetComponentInParent(out EntityComponent entityComponent)) { return false; }

            if (aIgnored.Contains(entityComponent.gameObject.name)) { continue; }

            entity = entityComponent.Entity;
            return true;
        }

        return false;
    }

    public override bool RaycastBodyPart(Vector3 position, Vector3 direction, float fDistance, out BodyPart bodyPart)
    {
        bodyPart = null;

        HashSet<Entity> aSeenEntities = new();
        int nCount = Physics.RaycastNonAlloc(position, direction, RaycastHits, fDistance);
        foreach (RaycastHit raycastHit in GetSortedRaycastHits(position, nCount))
        {
            if (raycastHit.transform.TryGetComponent(out BodyPartOverlay bodyPartOverlay))
            {
                if (aSeenEntities.Count > 1 || (aSeenEntities.Count == 1 && !aSeenEntities.Contains(bodyPartOverlay.BodyPart.Entity))) { return false; }

                bodyPart = bodyPartOverlay.BodyPart;
                return true;
            }
            else if (raycastHit.transform.TryGetComponentInParent(out EntityComponent entityComponent))
            {
                aSeenEntities.Add(entityComponent.Entity);
            }
            else
            {
                return false;
            }
        }

        return false;
    }

    public override bool HasLineOfSite(Vector3 position, Entity target, float fDistance)
    {
        if (!EntityController.Entities.TryGetValue(target, out EntityComponent entityComponent)) { return false; }

        Vector3 direction = position.GetDirectionTo(entityComponent.Collider.transform.position);

        int nCount = Physics.RaycastNonAlloc(position, direction, RaycastHits, fDistance);
        foreach (RaycastHit raycastHit in GetSortedRaycastHits(position, nCount))
        {
            if (!raycastHit.transform.TryGetComponentInParent(out EntityComponent otherEntityComponent)) { continue; }

            if (otherEntityComponent == entityComponent)
            {
                return true;
            }

            if (otherEntityComponent.Entity.Flags.IsBuilt && otherEntityComponent.Entity.Prototype.BlocksTravel)
            {
                return false;
            }
        }

        return false;
    }

    public override bool HasLineOfSite(Vector3 position, Vector3 targetPosition, Entity targetEntity, float fDistance)
    {
        Vector3 direction = position.GetDirectionTo(targetPosition);

        int nCount = Physics.RaycastNonAlloc(position, direction, RaycastHits, fDistance);
        foreach (RaycastHit raycastHit in GetSortedRaycastHits(position, nCount))
        {
            if (!raycastHit.transform.TryGetComponentInParent(out EntityComponent entityComponent)) { continue; }

            if (entityComponent.Entity != targetEntity && entityComponent.Entity.Flags.IsBuilt && entityComponent.Entity.Prototype.BlocksTravel)
            {
                return false;
            }
        }

        return true;
    }

    List<RaycastHit> GetSortedRaycastHits(Vector3 position, int nCount)
    {
        List<RaycastHit> aHits = new();
        for (int i = 0; i < nCount; i++)
        {
            aHits.Add(RaycastHits[i]);
        }

        aHits.Sort((hitA, hitB) =>  position.GetDistanceTo(hitA.point).CompareTo(position.GetDistanceTo(hitB.point)));

        return aHits;
    }
}