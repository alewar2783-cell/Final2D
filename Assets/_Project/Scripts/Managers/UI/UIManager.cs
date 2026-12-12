using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Direct visual bridge between the GameManager FSM and the UI layer.
/// Listens to global state changes and activates or deactivates the corresponding panels.
///
/// Reglas de Arquitectura:
/// - No contiene logica de juego ni manipula el tiempo directamente.
/// - Se comunica con el GameManager de forma unidireccional a traves de eventos.
/// </summary>
public class UIManager : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // Inspector Fields — Panels
    // -------------------------------------------------------------------------
    [Header("Main UI Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject playingHUDPanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject victoryPanel;

    [Header("Overlay Panels")]
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject tutorialPanel;
    [Tooltip("Confirmación que aparece si Nueva Partida va a borrar la partida actual.")]
    [SerializeField] private GameObject confirmNewGamePanel;

    [Header("Special Buttons")]
    [Tooltip("'Continue' button on the Main Menu. Automatically disabled " +
             "when no active session exists (GameManager.HasActiveSession == false).")]
    [SerializeField] private Button continueButton;

    // -------------------------------------------------------------------------
    // Unity Lifecycle
    // -------------------------------------------------------------------------
    private void OnEnable()
    {
        GameManager.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        GameManager.OnStateChanged -= HandleStateChanged;
    }

    private void Start()
    {
        // Sync to the current FSM state instead of forcing a hard transition to Main Menu.
        if (GameManager.Instance != null)
        {
            HandleStateChanged(GameManager.Instance.CurrentState);
        }
        else
        {
            ShowMainMenu();
        }
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (GameManager.Instance == null) return;

        switch (MenuNavigation.Resolve(GameManager.Instance.CurrentState, IsOverlayOpen()))
        {
            case EscAction.CloseOverlay: CloseOverlays(); break;
            case EscAction.Pause: GameManager.Instance.ChangeState(GameManager.GameState.Pause); break;
            case EscAction.Resume: GameManager.Instance.ResumeFromPause(); break;
        }
    }

    // -------------------------------------------------------------------------
    // FSM Event Handler
    // -------------------------------------------------------------------------
    private void HandleStateChanged(GameManager.GameState newState)
    {
        // Al cambiar de estado no debe quedar ninguna ventana abierta.
        CloseOverlays();

        switch (newState)
        {
            case GameManager.GameState.MainMenu:
                ShowMainMenu();
                break;
            case GameManager.GameState.Playing:
                ShowPlayingHUD();
                break;
            case GameManager.GameState.Pause:
                ShowPause();
                break;
            case GameManager.GameState.GameOver:
                ShowGameOver();
                break;
            case GameManager.GameState.Victory:
                ShowVictory();
                break;
            default:
                Debug.LogWarning($"[UIManager] Unhandled GameState: {newState}");
                break;
        }
    }

    // -------------------------------------------------------------------------
    // Panel Control Methods (Private)
    // -------------------------------------------------------------------------
    private void ShowMainMenu()
    {
        mainMenuPanel?.SetActive(true);
        playingHUDPanel?.SetActive(false);
        pausePanel?.SetActive(false);
        gameOverPanel?.SetActive(false);
        victoryPanel?.SetActive(false);

        // Enable the Continue button only when there is an ongoing session to return to.
        if (continueButton != null)
            continueButton.interactable = GameManager.Instance != null &&
                                          GameManager.Instance.HasActiveSession;
    }

    private void ShowPlayingHUD()
    {
        mainMenuPanel?.SetActive(false);
        playingHUDPanel?.SetActive(true);
        pausePanel?.SetActive(false);
        gameOverPanel?.SetActive(false);
        victoryPanel?.SetActive(false);
    }

    private void ShowPause()
    {
        mainMenuPanel?.SetActive(false);
        playingHUDPanel?.SetActive(false);
        pausePanel?.SetActive(true);
        gameOverPanel?.SetActive(false);
        victoryPanel?.SetActive(false);
    }

    private void ShowGameOver()
    {
        mainMenuPanel?.SetActive(false);
        playingHUDPanel?.SetActive(false);
        pausePanel?.SetActive(false);
        gameOverPanel?.SetActive(true);
        victoryPanel?.SetActive(false);
    }

    private void ShowVictory()
    {
        mainMenuPanel?.SetActive(false);
        playingHUDPanel?.SetActive(false);
        pausePanel?.SetActive(false);
        gameOverPanel?.SetActive(false);
        victoryPanel?.SetActive(true);
    }

    private bool IsOverlayOpen()
    {
        return IsActive(optionsPanel) || IsActive(tutorialPanel) || IsActive(confirmNewGamePanel);
    }

    private static bool IsActive(GameObject panel) => panel != null && panel.activeSelf;

    private void CloseOverlays()
    {
        optionsPanel?.SetActive(false);
        tutorialPanel?.SetActive(false);
        confirmNewGamePanel?.SetActive(false);
        SetBackgroundInteractable(true);
    }

    private void OpenOverlay(GameObject panel)
    {
        if (panel == null) return;

        SetBackgroundInteractable(false);
        panel.SetActive(true);

        // La selección pasa a la ventana: teclado y flechas no llegan a lo tapado.
        var first = panel.GetComponentInChildren<Selectable>();
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(first != null ? first.gameObject : null);
    }

    private void CloseOverlay(GameObject panel)
    {
        panel?.SetActive(false);
        if (!IsOverlayOpen()) SetBackgroundInteractable(true);
    }

    private void SetBackgroundInteractable(bool value)
    {
        SetInteractable(mainMenuPanel, value);
        SetInteractable(pausePanel, value);
    }

    private static void SetInteractable(GameObject panel, bool value)
    {
        if (panel == null) return;
        if (!panel.TryGetComponent(out CanvasGroup group)) group = panel.AddComponent<CanvasGroup>();
        group.interactable = value;
    }

    // -------------------------------------------------------------------------
    // Public Button Callbacks (UI Event Triggers)
    // -------------------------------------------------------------------------

    /// <summary>
    /// Bound to the 'Continue' button on the Main Menu.
    /// Only interactable when <see cref="GameManager.HasActiveSession"/> is true.
    /// </summary>
    public void OnContinueClicked()
    {
        GameManager.Instance.ContinueGame();
    }

    /// <summary>Botón 'Nueva Partida': pide confirmación si hay una partida en curso.</summary>
    public void OnNewGameClicked()
    {
        if (GameManager.Instance.HasActiveSession && confirmNewGamePanel != null)
            OpenOverlay(confirmNewGamePanel);
        else
            GameManager.Instance.StartNewGame();
    }

    public void OnConfirmNewGameClicked()
    {
        CloseOverlays();
        GameManager.Instance.StartNewGame();
    }

    public void OnCancelNewGameClicked()
    {
        CloseOverlay(confirmNewGamePanel);
    }

    public void OnTutorialClicked()
    {
        OpenOverlay(tutorialPanel);
    }

    public void OnCloseTutorialClicked()
    {
        CloseOverlay(tutorialPanel);
    }

    /// <summary>Bound to the 'Resume' button inside the Pause menu.</summary>
    public void OnResumeButtonClicked()
    {
        GameManager.Instance.ResumeFromPause();
    }

    /// <summary>Bound to the 'Retry' button on the Game Over screen.</summary>
    public void OnRestartButtonClicked()
    {
        GameManager.Instance.StartNewGame();
    }

    /// <summary>Bound to the 'Return to Menu' button from Pause or Game Over screens.</summary>
    public void OnReturnToMenuClicked()
    {
        GameManager.Instance.ReturnToMainMenu();
    }

    /// <summary>Optionally bound to an on-screen pause button inside the HUD.</summary>
    public void OnPauseButtonClicked()
    {
        GameManager.Instance.ChangeState(GameManager.GameState.Pause);
    }

    public void OnOptionsClicked()
    {
        OpenOverlay(optionsPanel);
    }

    public void OnCloseOptionsClicked()
    {
        CloseOverlay(optionsPanel);
    }

    /// <summary>Bound to the 'Quit' button on the Main Menu.</summary>
    public void OnQuitClicked()
    {
#if UNITY_EDITOR
        Debug.Log("[UIManager] OnQuitClicked — Application.Quit() suppressed in Editor.");
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}