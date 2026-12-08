
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-200)]
public class PauseMenu : MonoBehaviour
{
    [Header("Paneles")]
    public GameObject pausePanel;
    public GameObject settingsPanel;

    [Header("Audio")]
    public AudioSettings audioSettings;

    [Header("Menu principal")]
    public string mainMenuScene = "MainMenu";

    public static bool IsPaused { get; private set; }

    private PlayerMovement playerMovement;
    private PlanetGravity planetGravity;
    private PlayerCheckpoint playerCheckpoint;
    private CameraMovement cameraMovement;

    private MonoBehaviour[] gameplayScripts;
    private bool[] previousScriptStates;

    private bool settingsOpen;
    private bool changingScene;

    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;

    void Awake()
    {
        IsPaused = false;

        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Start()
    {
        FindGameplayScripts();

        if (audioSettings == null)
        {
            audioSettings =
                GetComponent<AudioSettings>();
        }

        if (pausePanel == null)
        {
            Debug.LogError(
                "PauseMenu: falta asignar PausePanel."
            );
        }

        if (settingsPanel == null)
        {
            Debug.LogWarning(
                "PauseMenu: falta asignar SettingsPanel."
            );
        }
    }

    // ========================================
    // BUSCAR COMPONENTES AUTOMATICAMENTE
    // ========================================

    void FindGameplayScripts()
    {
        playerMovement =
            FindFirstObjectByType<PlayerMovement>();

        planetGravity =
            FindFirstObjectByType<PlanetGravity>();

        playerCheckpoint =
            FindFirstObjectByType<PlayerCheckpoint>();

        cameraMovement =
            FindFirstObjectByType<CameraMovement>();

        gameplayScripts = new MonoBehaviour[]
        {
            playerMovement,
            planetGravity,
            playerCheckpoint,
            cameraMovement
        };

        previousScriptStates =
            new bool[gameplayScripts.Length];
    }

    // ========================================
    // INPUT ESC
    // ========================================

    void Update()
    {
        if (changingScene)
            return;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.escapeKey
            .wasPressedThisFrame)
        {
            if (settingsOpen)
            {
                CloseSettings();
            }
            else if (IsPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    // ========================================
    // PAUSAR JUEGO
    // ========================================

    public void PauseGame()
    {
        if (IsPaused ||
            changingScene ||
            pausePanel == null)
        {
            return;
        }

        IsPaused = true;
        settingsOpen = false;

        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        SetGameplayEnabled(false);

        Time.timeScale = 0f;
        AudioListener.pause = true;

        pausePanel.SetActive(true);

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // ========================================
    // CONTINUAR JUEGO
    // ========================================

    public void ResumeGame()
    {
        if (!IsPaused || changingScene)
            return;

        SaveAudioSettings();

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        settingsOpen = false;
        IsPaused = false;

        Time.timeScale = 1f;
        AudioListener.pause = false;

        SetGameplayEnabled(true);

        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }

    // ========================================
    // ABRIR AJUSTES
    // ========================================

    public void OpenSettings()
    {
        if (!IsPaused ||
            settingsPanel == null ||
            changingScene)
        {
            return;
        }

        settingsOpen = true;

        if (pausePanel != null)
            pausePanel.SetActive(false);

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
        if (!IsPaused || changingScene)
            return;

        SaveAudioSettings();

        settingsOpen = false;

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        if (pausePanel != null)
            pausePanel.SetActive(true);
    }

    // ========================================
    // REINICIAR NIVEL
    // ========================================

    public void RestartLevel()
    {
        if (changingScene)
            return;

        string sceneName =
            SceneManager.GetActiveScene().name;

        LoadScene(sceneName);
    }

    // ========================================
    // VOLVER AL MENU PRINCIPAL
    // ========================================

    public void ReturnToMainMenu()
    {
        if (changingScene)
            return;

        LoadScene(mainMenuScene);
    }

    void LoadScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName) ||
            !Application.CanStreamedLevelBeLoaded(
                sceneName
            ))
        {
            Debug.LogError(
                "Escena no disponible: " +
                sceneName
            );

            return;
        }

        changingScene = true;

        SaveAudioSettings();

        IsPaused = false;
        settingsOpen = false;

        Time.timeScale = 1f;
        AudioListener.pause = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(sceneName);
    }

    // ========================================
    // BLOQUEAR CONTROLES
    // ========================================

    void SetGameplayEnabled(bool enabled)
    {
        if (gameplayScripts == null ||
            previousScriptStates == null)
        {
            return;
        }

        for (int i = 0;
             i < gameplayScripts.Length;
             i++)
        {
            MonoBehaviour script =
                gameplayScripts[i];

            if (script == null)
                continue;

            if (!enabled)
            {
                previousScriptStates[i] =
                    script.enabled;

                script.enabled = false;
            }
            else
            {
                script.enabled =
                    previousScriptStates[i];
            }
        }
    }

    // ========================================
    // GUARDAR AUDIO
    // ========================================

    void SaveAudioSettings()
    {
        if (audioSettings != null)
        {
            audioSettings.SaveSettings();
        }
    }

    // ========================================
    // LIMPIEZA
    // ========================================

    void OnDestroy()
    {
        if (IsPaused && !changingScene)
        {
            SetGameplayEnabled(true);

            Time.timeScale = 1f;
            AudioListener.pause = false;

            Cursor.lockState =
                previousCursorLock;

            Cursor.visible =
                previousCursorVisible;

            IsPaused = false;
        }
    }
}
