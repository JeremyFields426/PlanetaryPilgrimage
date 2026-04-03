using UnityEngine;

public static class VectorUtils
{
    public static Vector3 GetDirectionTo(this Vector3 from, Vector3 to) 
	{
    	return (to - from).normalized;
  	}

    public static float GetDistanceTo(this Vector3 a, Vector3 b)
    {
        return Vector3.Distance(a, b);
    }

    public static Vector3 GetAngleTo(this Vector3 a, Vector3 b)
    {
        return Quaternion.LookRotation(a.GetDirectionTo(b)).eulerAngles;
    }

    public static Quaternion GetRotation(this Vector3 direction)
    {
        return Quaternion.LookRotation(direction.normalized);
    }

    public static Quaternion AddEulerAngles(this Quaternion rotation, Vector3 eulerAngles)
    {
        return Quaternion.Euler(rotation.eulerAngles + eulerAngles);
    } 

    public static Quaternion GetRandomRotationOnAxis(Vector3 axis)
    {
        return Quaternion.AngleAxis(Random.value * 360f % 360f, axis);
    }

    public static Vector3 GetRandomDirectionOnAxis(Vector3 upAxis, Vector3 rightAxis)
    {
        return Quaternion.AngleAxis(Random.value * 360f % 360f, upAxis) * rightAxis;
    }

    public static Vector3 GetRandomDistanceOnAxis(Vector3 upAxis, Vector3 rightAxis, float fMinDistance, float fMaxDistance)
    {
        return GetRandomDirectionOnAxis(upAxis, rightAxis) * Random.Range(fMinDistance, fMaxDistance);
    }
}