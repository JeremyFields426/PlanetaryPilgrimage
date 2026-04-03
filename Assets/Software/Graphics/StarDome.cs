using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StarDome : MonoBehaviour 
{
    [Header("Components")]
    public Camera Camera;

    [Header("Prefabs")]
    public MeshRenderer StarPrefab;

    [Header("Settings")]
    public int StarCount = 3000;
    public float CalibrationDst = 2000;
    public Vector2 RadiusMinMax = new(3, 13);
    public Vector2 BrightnessMinMax = new(0.25f, 0.9f);

    void Start() 
    {
        float fStarDistance = Camera.farClipPlane - RadiusMinMax.y;
        float fScale = fStarDistance / CalibrationDst;

        for (int i = 0; i < StarCount; i++) 
        {
            MeshRenderer star = Instantiate(StarPrefab, Random.onUnitSphere * fStarDistance, Quaternion.identity, transform);

            float t = SmallestRandomValue(6);
            star.transform.localScale = fScale * Mathf.Lerp(RadiusMinMax.x, RadiusMinMax.y, t) * Vector3.one;
            star.material.color = Color.Lerp(Color.black, star.material.color, Mathf.Lerp(BrightnessMinMax.x, BrightnessMinMax.y, t));
        }
    }

    void LateUpdate() 
    {
        transform.position = Camera.transform.position;
    }

    float SmallestRandomValue(int iterations) 
    {
        float r = 1;
        for (int i = 0; i < iterations; i++) 
        {
            r = Mathf.Min(r, Random.value);
        }

        return r;
    }
}