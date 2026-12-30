using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionReference pauseAction;

    [Header("References")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject firstSelectedButton;
    [SerializeField] private Player player;

    [Header("Scenes")]
    [SerializeField] private string startScreenSceneName = "StartScreen";

    public bool IsPaused { get; private set; }

    private void Start()
    {
        if (player == null)
        {
            player = FindAnyObjectByType<Player>();
        }

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        Time.timeScale = 1f;
        IsPaused = false;
    }

    private void OnEnable()
    {
        if (pauseAction == null || pauseAction.action == null) return;
        pauseAction.action.Enable();
        pauseAction.action.performed += OnPausePerformed;
    }

    private void OnDisable()
    {
        if (pauseAction == null || pauseAction.action == null) return;
        pauseAction.action.performed -= OnPausePerformed;
        pauseAction.action.Disable();
    }

    private void OnDestroy()
    {
        if (IsPaused)
            Time.timeScale = 1f;
    }

    private void OnPausePerformed(InputAction.CallbackContext callbackContext)
    {
        TogglePause();
    }

    private void TogglePause()
    {
        if (IsPaused) 
            ResumeGame();
        else 
            PauseGame();
    }

    private void PauseGame()
    {
        if (IsPaused) return;
        if (player != null && player.currentState == player.deathState) return;

        IsPaused = true;
        Time.timeScale = 0f;

        if (player != null)
            player.SetControlLocked(true);

        if (pausePanel != null)
            pausePanel.SetActive(true);

        if (EventSystem.current != null && firstSelectedButton != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(firstSelectedButton);
        }
    }
    public void ResumeGame()
    {
        if (!IsPaused) return;

        IsPaused = false;
        Time.timeScale = 1f;

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        if (player != null)
            player.SetControlLocked(false);
    }

    public void RestartLevel()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void LoadStartScreen()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(startScreenSceneName);
    }

    public void QuitGame()
    {
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }

}
