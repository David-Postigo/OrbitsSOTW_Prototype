
using UnityEngine;
using TMPro;

public class TutorialManager : MonoBehaviour
{
    [Header("Referencias del jugador")]
    public PlayerMovement playerMovement;
    public PlanetGravity planetGravity;
    public PlayerInventory playerInventory;

    [Header("Interfaz")]
    public GameObject tutorialPanel;
    public TMP_Text tutorialTitle;
    public TMP_Text keyText;
    public TMP_Text descriptionText;
    public TMP_Text progressText;

    [Header("Configuracion")]
    public float requiredMoveDistance = 3f;
    public float completedDuration = 3f;

    private InputSystem_Actions inputs;
    private Rigidbody playerRb;

    private int currentStep;
    private int initialCrystals;

    private float movedDistance;
    private float completedTimer;
    private float jumpDetectionTimer;

    private Vector3 previousPosition;

    private bool tutorialCompleted;
    private bool returnedGravity;

    // Obtener referencias

    private void Awake()
    {
        inputs = new InputSystem_Actions();

        if (playerMovement == null)
        {
            playerMovement =
                FindFirstObjectByType<PlayerMovement>();
        }

        if (planetGravity == null)
        {
            planetGravity =
                FindFirstObjectByType<PlanetGravity>();
        }

        if (playerInventory == null)
        {
            playerInventory =
                FindFirstObjectByType<PlayerInventory>();
        }

        if (playerMovement != null)
        {
            playerRb =
                playerMovement.GetComponent<Rigidbody>();
        }
    }

    private void OnEnable()
    {
        inputs.Enable();
    }

    private void OnDisable()
    {
        inputs.Disable();
    }

    // Iniciar tutorial

    private void Start()
    {
        if (playerMovement == null ||
            planetGravity == null ||
            playerRb == null ||
            playerInventory == null ||
            tutorialPanel == null ||
            tutorialTitle == null ||
            keyText == null ||
            descriptionText == null ||
            progressText == null)
        {
            Debug.LogError(
                "TutorialManager tiene referencias sin asignar"
            );

            enabled = false;
            return;
        }

        currentStep = 0;
        movedDistance = 0f;

        previousPosition = playerRb.position;

        initialCrystals =
            playerInventory.Collectibles;

        tutorialCompleted = false;

        ShowStep();
    }

    // Actualizar tutorial

    private void Update()
    {
        // Ocultar tutorial durante la pausa

        if (PauseMenu.IsPaused)
        {
            tutorialPanel.SetActive(false);

            previousPosition = playerRb.position;
            jumpDetectionTimer = 0f;

            return;
        }

        if (tutorialCompleted)
            return;

        if (!tutorialPanel.activeSelf)
        {
            tutorialPanel.SetActive(true);
        }

        switch (currentStep)
        {
            case 0:
                CheckMovement();
                break;

            case 1:
                CheckJump();
                break;

            case 2:
                CheckGravityInversion();
                break;

            case 3:
                CheckGravityReturn();
                break;

            case 4:
                CheckCollectibles();
                break;

            case 5:
                CheckCompletion();
                break;
        }
    }

    // Comprobar movimiento

    private void CheckMovement()
    {
        Vector3 currentPosition =
            playerRb.position;

        float distance = Vector3.Distance(
            previousPosition,
            currentPosition
        );

        previousPosition = currentPosition;

        if (playerMovement.MoveAmount > 0.1f &&
            playerMovement.IsGrounded &&
            distance < 2f)
        {
            movedDistance += distance;
        }

        if (movedDistance >= requiredMoveDistance)
        {
            NextStep();
        }
    }

    // Comprobar salto

    private void CheckJump()
    {
        if (inputs.Player.Jump.WasPressedThisFrame() &&
            playerMovement.IsGrounded)
        {
            jumpDetectionTimer = 0.4f;
        }

        if (jumpDetectionTimer <= 0f)
            return;

        jumpDetectionTimer -= Time.deltaTime;

        float verticalSpeed = Vector3.Dot(
            playerRb.linearVelocity,
            planetGravity.GravityUp
        );

        if (verticalSpeed > 2f &&
            !playerMovement.IsGrounded &&
            !planetGravity.IsGravityInverted)
        {
            jumpDetectionTimer = 0f;

            NextStep();
        }
    }

    // Comprobar inversion de gravedad

    private void CheckGravityInversion()
    {
        if (planetGravity.IsGravityInverted)
        {
            NextStep();
        }
    }

    // Comprobar regreso al planeta

    private void CheckGravityReturn()
    {
        if (!planetGravity.IsGravityInverted)
        {
            returnedGravity = true;
        }

        if (returnedGravity &&
            !planetGravity.IsGravityInverted &&
            playerMovement.IsGrounded &&
            !planetGravity.IsOnPlatform)
        {
            NextStep();
        }
    }

    // Comprobar cristales

    private void CheckCollectibles()
    {
        if (playerInventory.Collectibles >
            initialCrystals)
        {
            NextStep();
        }
    }

    // Avanzar tutorial

    private void NextStep()
    {
        currentStep++;

        ShowStep();
    }

    // Mostrar instrucciones

    private void ShowStep()
    {
        tutorialPanel.SetActive(true);

        switch (currentStep)
        {
            case 0:

                SetTutorialText(
                    "MOVIMIENTO",
                    "W A S D",
                    "Utiliza WASD para moverte por el planeta",
                    "1 / 5"
                );

                break;

            case 1:

                SetTutorialText(
                    "SALTO",
                    "ESPACIO",
                    "Pulsa ESPACIO para saltar",
                    "2 / 5"
                );

                break;

            case 2:

                SetTutorialText(
                    "INVERSION DE GRAVEDAD",
                    "F",
                    "Pulsa F para invertir la gravedad",
                    "3 / 5"
                );

                break;

            case 3:

                returnedGravity = false;

                SetTutorialText(
                    "RECUPERAR GRAVEDAD",
                    "F",
                    "Pulsa F de nuevo antes de salir de la atmosfera",
                    "4 / 5"
                );

                break;

            case 4:

                SetTutorialText(
                    "CRISTALES",
                    "",
                    "Recoge cristales para desbloquear el teletransporte",
                    "5 / 5"
                );

                break;

            case 5:

                SetTutorialText(
                    "TUTORIAL COMPLETADO",
                    "",
                    "Ya estas preparado para explorar los planetas",
                    ""
                );

                completedTimer = completedDuration;

                break;
        }
    }

    // Actualizar textos

    private void SetTutorialText(
        string title,
        string key,
        string description,
        string progress)
    {
        tutorialTitle.text = title;
        keyText.text = key;
        descriptionText.text = description;
        progressText.text = progress;
    }

    // Finalizar tutorial

    private void CheckCompletion()
    {
        completedTimer -= Time.deltaTime;

        if (completedTimer <= 0f)
        {
            tutorialCompleted = true;

            tutorialPanel.SetActive(false);
        }
    }

    // Limpiar referencias

    private void OnDestroy()
    {
        if (inputs != null)
        {
            inputs.Disable();
            inputs.Dispose();
        }
    }
}
