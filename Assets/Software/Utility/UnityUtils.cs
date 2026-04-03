using System.Collections.Generic;
using UnityEngine;

public static class UnityUtils
{
    public static T GetOrAddComponent<T>(this GameObject gameObject) where T : Component
    {
        return gameObject.TryGetComponent(out T component) ? component : gameObject.AddComponent<T>();
    }

    public static bool TryGetComponentInParent<T>(this Transform transform, out T component) where T : Component
    {
        component = transform.GetComponentInParent<T>();
        return component != null;
    }

    public static bool TryGetComponentInParent<T>(this GameObject gameObject, out T component) where T : Component
    {
        component = gameObject.GetComponentInParent<T>();
        return component != null;
    }

    public static bool TryGetComponentByName<T>(this GameObject gameObject, string sChildName, out T component) where T : Component
    {
        foreach (T other in gameObject.GetComponentsInChildren<T>())
        {
            if (other.gameObject.name == sChildName)
            {
                component = other;
                return true;
            }
        }

        component = default;
        return false;
    }

    public static bool SetParentToChildInOtherTransform(this Transform transform, Transform parentTransform, string sChildName)
    {
        if (sChildName == null || sChildName == "") { return false; }
        if (transform.parent != null && transform.parent.gameObject.name == sChildName) { return false; }

        if (!parentTransform.gameObject.TryGetComponentByName(sChildName, out Transform child)) { return false; }

        transform.SetPositionAndRotation(child.position, child.rotation);
        transform.SetParent(child);

        return true;
    }

    public static bool SetChildPositionToOtherChild(this Transform transform, string sChildName, string sOtherChildName)
    {
        if (sChildName == null || sChildName == "") { return false; }
        if (sOtherChildName == null || sOtherChildName == "") { return false; }

        if (!transform.gameObject.TryGetComponentByName(sChildName, out Transform child)) { return false; }
        if (!transform.gameObject.TryGetComponentByName(sOtherChildName, out Transform otherChild)) { return false; }

        child.SetPositionAndRotation(otherChild.position, otherChild.rotation);
        return true;
    }
}