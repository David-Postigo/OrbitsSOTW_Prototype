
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

    // ========================================
    // JUGAR
    // ========================================

    public void PlayGame()
    {
        SaveSettings();

        Time.timeScale = 1f;
        AudioListener.pause = false;

        SceneManager.LoadScene(firstLevelScene);
    }

    // ========================================
    // ABRIR AJUSTES
    // ========================================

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

    // ========================================
    // CERRAR AJUSTES
    // ========================================

    public void CloseSettings()
    {
        SaveSettings();

        settingsOpen = false;

        settingsPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    // ========================================
    // SALIR DEL JUEGO
    // ========================================

    public void QuitGame()
    {
        SaveSettings();

        Debug.Log("Saliendo del juego.");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void SaveSettings()
    {
        if (audioSettings != null)
        {
            audioSettings.SaveSettings();
        }
    }
}
