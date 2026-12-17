using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Paneles")]
    public GameObject mainPanel;
    public GameObject settingsPanel;

    [Header("Audio")]
    public AudioSettings audioSettings;

    [Header("Escena de juego")]
    public string firstLevelScene = "Level01";

    private bool settingsOpen;

    void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        mainPanel.SetActive(true);
        settingsPanel.SetActive(false);

        settingsOpen = false;
    }

    void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.escapeKey
            .wasPressedThisFrame &&
            settingsOpen)
        {
            CloseSettings();
        }
    }

    // Jugar

    public void PlayGame()
    {
        SaveSettings();

        Time.timeScale = 1f;
        AudioListener.pause = false;

        SceneManager.LoadScene(firstLevelScene);
    }

    // Abrir ajustes

    public void OpenSettings()
    {
        settingsOpen = true;

        mainPanel.SetActive(false);
        settingsPanel.SetActive(true);

        if (audioSettings != null)
        {
            audioSettings.LoadSettings();
        }
    }

    // Cerrar ajustes

    public void CloseSettings()
    {
        SaveSettings();

        settingsOpen = false;

        settingsPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    // Salir del juego (fix de ultimo momento con ia)

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_STANDALONE_WIN
        System.Diagnostics.Process
            .GetCurrentProcess().Kill();
#else
        Application.Quit();
#endif
    }

    // Guardar ajustes

    void SaveSettings()
    {
        if (audioSettings != null)
        {
            audioSettings.SaveSettings();
        }
    }
}