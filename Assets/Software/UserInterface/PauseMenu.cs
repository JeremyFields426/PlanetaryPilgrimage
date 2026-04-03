using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    [Header("Controllers")]
    public IHaveUniverse UniverseController;

    [Header("Prefabs")]
    public GameObject PauseMenuUI;

    [Header("Game Objects")]
    public Button PauseButton;
    public Button ResumeButton;
    public Button DoubleSpeedButton;

    float DClickTimeSec;
    
    void Start()
    {
        
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.X))
        {
            if ((Time.time - DClickTimeSec) < 0.25f)
            {
                DoubleSpeedGame();
            }
            else if (Universe.IsPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGameWithInteraction();
            }

            DClickTimeSec = Time.time;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (Universe.IsPaused && !Universe.AllowInteractionWhilePaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    public void PauseGame()
    {
        Universe.PauseGame(false);

        PauseMenuUI.SetActive(true);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        Time.timeScale = 0;

        if (PauseButton != null)
        {
            PauseButton.interactable = false;
            ResumeButton.interactable = false;
            DoubleSpeedButton.interactable = false;
        }
    }

    public void PauseGameWithInteraction()
    {
        if (Universe.IsPaused) { return; }

        Universe.PauseGame(true);

        Time.timeScale = 1;

        if (PauseButton != null)
        {
            PauseButton.interactable = false;
            ResumeButton.interactable = true;
            DoubleSpeedButton.interactable = true;
        }
    }

    public void ResumeGame()
    {
        Universe.ResumeGame();

        PauseMenuUI.SetActive(false);

        if (Universe.LockCursorAfterResumed)
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }

        Time.timeScale = 1;

        if (PauseButton != null)
        {
            PauseButton.interactable = true;
            ResumeButton.interactable = false;
            DoubleSpeedButton.interactable = true;
        }
    }

    public void DoubleSpeedGame()
    {
        Universe.ResumeGame();

        PauseMenuUI.SetActive(false);

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        Time.timeScale = 2;

        if (PauseButton != null)
        {
            PauseButton.interactable = true;
            ResumeButton.interactable = true;
            DoubleSpeedButton.interactable = false;
        }
    }

    public void SwitchToMainGame()
    {
        Time.timeScale = 1;
        if (FindObjectOfType<AssetController>() == null)
        {
            SceneManager.LoadScene("GameLoadingScreen");
        }
        else
        {
            SceneManager.LoadScene("MainScene");
        }
    }

    public void SwitchToConfigurationEditor()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene("ConfigurationEditor");
    }

    public void SwitchToSolarSystemEditor()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene("SolarSystemEditor");
    }

    public void SwitchToBlueprintsEditor()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene("BlueprintsEditor");
    }

    public void QuitGame()
    {
        #if UNITY_EDITOR
            // Application.Quit() does not work in the editor so
            // UnityEditor.EditorApplication.isPlaying need to be set to false to end the game
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }

    //////////////////////////// GETTERS \\\\\\\\\\\\\\\\\\\\\\\\\\\\\
    
    Universe Universe => UniverseController.Universe;
}