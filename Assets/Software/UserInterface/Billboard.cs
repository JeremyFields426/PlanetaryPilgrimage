using UnityEngine;

public class Billboard : MonoBehaviour
{
    public Transform Cam;

    private void Start()
    {
        Cam = Camera.main.transform;
    }

    void LateUpdate()
    {
        transform.LookAt(transform.position + Cam.forward); // Billboard towards the camera
    }
}