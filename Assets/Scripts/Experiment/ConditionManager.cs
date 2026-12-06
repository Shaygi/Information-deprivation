
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using System;

public class ConditionManager : MonoBehaviour
{
    [Header("Scene Names")]
    [SerializeField] private string setupSceneName = "ExperimentSetup";
    [SerializeField] private string practiceSceneName = "PracticeRoom";
    [SerializeField] private string experimentSceneName = "ExperimentRoom";

    [Header("Experiment Setup")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private string spawnPointName = "ExperimentSpawnPoint";
    [SerializeField] private string audioEmitterName = "GoalAudioEmitter";

    [Header("Pause Menu")]
    [SerializeField] private GameObject confirmAbortDialog;
    [SerializeField] private CanvasGroup pausePanelCanvasGroup;

    [Header("Questionnaire")]
    [SerializeField] private string questionnaireUrl = "";

    private PlayerController playerController;
    private ExperimentUIManager uiManager;

    private ExperimentState currentState = ExperimentState.Setup;

    private string participantId;

    private ExperimentCondition[] conditionOrder;
    private int currentRunIndex;

    private TelemetryManager telemetryManager;
    private LandmarkManager landmarkManager;
    private AudioSource beaconAudioSource;

    private Transform playerTransform;
    private Transform spawnPoint;

    private bool trialFinished;
    private bool experimentInitialized;
    private bool questionnaireOpened;

    private bool practiceGoalReached;

    public ExperimentState CurrentState => currentState;

    private void Awake()
    {
        uiManager = GetComponent<ExperimentUIManager>();

        if (uiManager == null)
        {
            Debug.LogError(
                "ConditionManager: ExperimentUIManager fehlt " +
                "auf PersistentExperimentRoot."
            );
        }
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (currentState == ExperimentState.Running)
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                PauseExperiment();
            }
        }

        else if (currentState == ExperimentState.Paused)
        {
            if (confirmAbortDialog != null &&
                confirmAbortDialog.activeSelf)
                return;

            if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                ResumeExperiment();
            }
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        if (SceneManager.GetActiveScene().name == setupSceneName)
        {
            SetState(ExperimentState.Setup);
            uiManager?.ShowSetup();
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Time.timeScale = 1f;

        if (scene.name == setupSceneName)
        {
            SetState(ExperimentState.Setup);
            uiManager?.ShowSetup();
        }
        else if (scene.name == practiceSceneName)
        {
            SetState(ExperimentState.Practice);
            uiManager?.ShowPractice();
        }
        else if (scene.name == experimentSceneName)
        {
            InitializeExperimentRoom();
        }
    }

    public void StartParticipant()
    {
        if (currentState != ExperimentState.Setup)
            return;

        if (uiManager == null)
        {
            Debug.LogError(
                "ConditionManager: ExperimentUIManager ist nicht zugewiesen."
            );
            return;
        }

        participantId = uiManager.GetParticipantId();

        try
        {
            conditionOrder = Counterbalancing.GetOrder(participantId);
        }
        catch (ArgumentException exception)
        {
            uiManager.ShowSetupError(exception.Message);
            return;
        }

        currentRunIndex = 0;
        trialFinished = false;
        experimentInitialized = false;
        practiceGoalReached = false;
        questionnaireOpened = false;

        Debug.Log(
            $"Teilnehmer: {participantId}\n" +
            $"Reihenfolge: {string.Join(" → ", conditionOrder)}\n" +
            $"Counterbalancing-Gruppe: " +
            $"{Counterbalancing.GetOrderNumber(participantId)}"
        );

        SceneManager.LoadScene(practiceSceneName);
    }

    public void StartExperimentFromPractice()
    {
        if (currentState != ExperimentState.Practice)
            return;

        if (practiceGoalReached)
            return;

        practiceGoalReached = true;

        Debug.Log(
            "Übungsziel erreicht. Der erste Experimentdurchgang wird gestartet."
        );

        SetState(ExperimentState.ReadyToStart);

        SceneManager.LoadScene(experimentSceneName);
    }

    private void InitializeExperimentRoom()
    {
        if (currentState != ExperimentState.ReadyToStart)
        {
            Debug.LogError(
                "ConditionManager: ExperimentRoom wurde aufgerufen, " +
                "ohne dass der PracticeRoom abgeschlossen wurde."
            );

            return;
        }

        playerTransform = FindPlayer();

        playerController = playerTransform != null
            ? playerTransform.GetComponent<PlayerController>()
            : null;

        spawnPoint = FindSpawnPoint();

        telemetryManager = FindFirstObjectByType<TelemetryManager>();
        landmarkManager = FindFirstObjectByType<LandmarkManager>();

        GameObject audioObject = GameObject.Find(audioEmitterName);

        if (audioObject != null)
        {
            beaconAudioSource = audioObject.GetComponent<AudioSource>();
        }

        if (playerTransform == null ||
            playerController == null ||
            spawnPoint == null ||
            telemetryManager == null ||
            landmarkManager == null ||
            beaconAudioSource == null)
        {
            Debug.LogError(
                "ConditionManager: ExperimentRoom ist nicht vollständig " +
                "eingerichtet. Bitte Player, PlayerController, SpawnPoint, " +
                "TelemetryManager, LandmarkManager und AudioSource überprüfen."
            );

            return;
        }

        telemetryManager.TrialFinished -= OnTrialFinished;
        telemetryManager.TrialFinished += OnTrialFinished;

        experimentInitialized = true;

        PrepareCurrentTrial();
    }

    private Transform FindPlayer()
    {
        GameObject player =
            GameObject.FindGameObjectWithTag(playerTag);

        return player != null ? player.transform : null;
    }

    private Transform FindSpawnPoint()
    {
        GameObject spawnObject =
            GameObject.Find(spawnPointName);

        return spawnObject != null ? spawnObject.transform : null;
    }

    private ExperimentCondition GetCurrentCondition()
    {
        if (conditionOrder == null ||
            currentRunIndex < 0 ||
            currentRunIndex >= conditionOrder.Length)
        {
            throw new InvalidOperationException(
                "ConditionManager: Keine gültige aktuelle Bedingung."
            );
        }

        return conditionOrder[currentRunIndex];
    }

    private void ApplyCondition(ExperimentCondition condition)
    {
        switch (condition)
        {
            case ExperimentCondition.A:
                landmarkManager.SetLandmarksVisible(true);
                beaconAudioSource.Stop();
                break;

            case ExperimentCondition.B:
                landmarkManager.SetLandmarksVisible(false);
                beaconAudioSource.Stop();
                break;

            case ExperimentCondition.C:
                landmarkManager.SetLandmarksVisible(false);
                beaconAudioSource.Stop();
                beaconAudioSource.Play();
                break;

            default:
                Debug.LogError(
                    "ConditionManager: Unbekannte Bedingung."
                );
                break;
        }
    }

    private void PrepareCurrentTrial()
    {
        if (!experimentInitialized)
            return;

        if (conditionOrder == null ||
            currentRunIndex >= conditionOrder.Length)
            return;

        trialFinished = false;

        ExperimentCondition condition = GetCurrentCondition();

        if (playerController != null)
        {
            playerController.enabled = false;
        }

        ResetPlayer();

        if (playerController != null)
        {
            playerController.ResetLookRotation(
                spawnPoint.rotation
            );

            playerController.ResetMovementState();
        }

        ApplyCondition(condition);

        telemetryManager.ConfigureTrial(
            participantId,
            condition.ToString(),
            currentRunIndex + 1
        );

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        SetState(ExperimentState.Running);
        uiManager?.HideAllPanels();

        telemetryManager.BeginTrial();

        if (playerController != null)
        {
            playerController.enabled = true;
        }

        Debug.Log(
            $"Teilnehmer {participantId}: " +
            $"Durchlauf {currentRunIndex + 1} von " +
            $"{conditionOrder.Length}, Bedingung {condition}"
        );
    }


    private void ResetPlayer()
    {
        if (playerTransform == null || spawnPoint == null)
            return;

        CharacterController characterController =
            playerTransform.GetComponent<CharacterController>();

        if (characterController != null)
            characterController.enabled = false;

        playerTransform.SetPositionAndRotation(
            spawnPoint.position,
            spawnPoint.rotation
        );

        if (playerController != null)
        {
            playerController.ResetLookRotation(spawnPoint.rotation);
            playerController.ResetMovementState();
        }

        // CharacterController wieder aktivieren.
        if (characterController != null)
            characterController.enabled = true;
    }

    private void OnTrialFinished()
    {
        if (currentState != ExperimentState.Running)
            return;

        if (trialFinished)
            return;

        trialFinished = true;

        beaconAudioSource?.Stop();

        if (playerController != null)
        {
            playerController.enabled = false;

            playerController.ResetMovementState();
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Time.timeScale = 1f;

        SetState(ExperimentState.Questionnaire);

        bool isFinalQuestionnaire =
            currentRunIndex >= conditionOrder.Length - 1;

        bool showOpenQuestionnaireButton = !questionnaireOpened;

        uiManager?.ShowQuestionnaire(
            currentRunIndex + 1,
            GetCurrentCondition(),
            isFinalQuestionnaire,
            showOpenQuestionnaireButton
        );

        Debug.Log(
            $"Durchgang {currentRunIndex + 1} von " +
            $"{conditionOrder.Length} abgeschlossen. " +
            "Spieler gestoppt, Fragebogen wird angezeigt."
        );
    }

    public void OpenQuestionnaire()
    {
        if (currentState != ExperimentState.Questionnaire)
            return;

        if (questionnaireOpened)
        {
            Debug.Log(
                "Der Fragebogen wurde für diesen Teilnehmer " +
                "bereits geöffnet."
            );
            return;
        }

        if (string.IsNullOrWhiteSpace(questionnaireUrl))
        {
            Debug.LogError(
                "ConditionManager: Es wurde keine Fragebogen-URL angegeben."
            );
            return;
        }

        uiManager?.OpenQuestionnaireUrl(questionnaireUrl);

        questionnaireOpened = true;

        Debug.Log(
            "Externer Fragebogen wurde geöffnet. " +
            "Der Öffnen-Button wird bei den folgenden Durchgängen ausgeblendet."
        );
    }

    public void NextAfterQuestionnaire()
    {
        if (currentState != ExperimentState.Questionnaire)
            return;

        if (!trialFinished)
        {
            Debug.LogWarning(
                "Der aktuelle Durchgang wurde noch nicht abgeschlossen."
            );
            return;
        }

        if (currentRunIndex >= conditionOrder.Length - 1)
        {
            CompleteExperiment();
            return;
        }

        currentRunIndex++;

        Debug.Log(
            $"Wechsel zu Durchgang {currentRunIndex + 1} von " +
            $"{conditionOrder.Length}."
        );

        PrepareCurrentTrial();
    }

    private void CompleteExperiment()
    {
        beaconAudioSource?.Stop();

        if (playerController != null)
        {
            playerController.enabled = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SetState(ExperimentState.Completed);

        uiManager?.ShowCompleted();

        Debug.Log(
            $"Experiment für Teilnehmer {participantId} " +
            "vollständig abgeschlossen."
        );
    }

    public void ReturnToSetup()
    {
        if (currentState != ExperimentState.Completed &&
            currentState != ExperimentState.Aborted)
        {
            return;
        }

        Time.timeScale = 1f;

        if (telemetryManager != null)
        {
            telemetryManager.TrialFinished -= OnTrialFinished;
        }

        if (confirmAbortDialog != null)
        {
            confirmAbortDialog.SetActive(false);
        }

        if (pausePanelCanvasGroup != null)
        {
            pausePanelCanvasGroup.alpha = 1f;
            pausePanelCanvasGroup.interactable = true;
            pausePanelCanvasGroup.blocksRaycasts = true;
        }

        telemetryManager = null;
        landmarkManager = null;
        beaconAudioSource = null;

        playerController = null;
        playerTransform = null;
        spawnPoint = null;

        participantId = "";
        conditionOrder = null;
        currentRunIndex = 0;

        trialFinished = false;
        experimentInitialized = false;

        questionnaireOpened = false;

        uiManager?.ClearParticipantInput();

        SetState(ExperimentState.Setup);

        SceneManager.LoadScene(setupSceneName);
    }
    public void PauseExperiment()
    {
        if (currentState != ExperimentState.Running)
            return;

        Time.timeScale = 0f;

        if (playerController != null)
        {
            playerController.enabled = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SetState(ExperimentState.Paused);

        uiManager?.ShowPause();
    }

    public void ResumeExperiment()
    {
        if (currentState != ExperimentState.Paused)
            return;

        Time.timeScale = 1f;

        uiManager?.HideAllPanels();

        if (confirmAbortDialog != null)
        {
            confirmAbortDialog.SetActive(false);
        }

        if (pausePanelCanvasGroup != null)
        {
            pausePanelCanvasGroup.alpha = 1f;
            pausePanelCanvasGroup.interactable = true;
            pausePanelCanvasGroup.blocksRaycasts = true;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (playerController != null)
        {
            playerController.enabled = true;
        }

        SetState(ExperimentState.Running);

        Debug.Log("Experiment wurde fortgesetzt.");
    }

    public void AbortExperiment()
    {
        if (currentState == ExperimentState.Completed ||
            currentState == ExperimentState.Aborted ||
            currentState == ExperimentState.Setup)
        {
            return;
        }

        Time.timeScale = 1f;

        if (playerController != null)
        {
            playerController.enabled = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (confirmAbortDialog != null)
        {
            confirmAbortDialog.SetActive(false);
        }

        if ((currentState == ExperimentState.Running ||
             currentState == ExperimentState.Paused) &&
            telemetryManager != null)
        {
            telemetryManager.AbortTrial();
        }

        beaconAudioSource?.Stop();

        Debug.LogWarning(
            $"Experiment für Teilnehmer {participantId} wurde abgebrochen."
        );

        SetState(ExperimentState.Aborted);

        ReturnToSetup();
    }

    public void OpenAbortConfirmation()
    {
        if (currentState != ExperimentState.Paused)
            return;

        if (confirmAbortDialog != null)
        {
            confirmAbortDialog.SetActive(true);
            confirmAbortDialog.transform.SetAsLastSibling();
        }

        if (pausePanelCanvasGroup != null)
        {
            pausePanelCanvasGroup.alpha = 0.4f;
            pausePanelCanvasGroup.interactable = false;
            pausePanelCanvasGroup.blocksRaycasts = false;
        }
    }

    public void CancelAbortConfirmation()
    {
        if (currentState != ExperimentState.Paused)
            return;

        if (confirmAbortDialog != null)
        {
            confirmAbortDialog.SetActive(false);
        }

        if (pausePanelCanvasGroup != null)
        {
            pausePanelCanvasGroup.alpha = 1f;
            pausePanelCanvasGroup.interactable = true;
            pausePanelCanvasGroup.blocksRaycasts = true;
        }
    }

    private void SetState(ExperimentState newState)
    {
        currentState = newState;

        Debug.Log(
            $"ExperimentState geändert: {currentState}"
        );
    }
}
