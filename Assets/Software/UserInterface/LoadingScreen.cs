using UnityEngine;

public class LoadingScreen : MonoBehaviour
{
    [Header("Controllers")]
    public AssetController AssetController;

    [Header("Game Objects")]
    public Transform LoadingBar;
    
    void Update()
    {
        LoadingBar.localScale = new(AssetController.PercentComplete, 1f, 1f);
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    
}