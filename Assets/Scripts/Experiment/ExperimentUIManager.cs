
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;

public class ExperimentUIManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject setupPanel;
    [SerializeField] private GameObject practicePanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject questionnairePanel;
    [SerializeField] private GameObject completedPanel;

    [Header("Setup")]
    [SerializeField] private TMP_InputField participantIdInput;
    [SerializeField] private TMP_Text setupErrorText;
    [SerializeField] private Button startButton;

    [Header("Questionnaire")]
    [SerializeField] private TMP_Text questionnaireTitleText;
    [SerializeField] private TMP_Text questionnaireDescriptionText;
    [SerializeField] private Button openQuestionnaireButton;
    [SerializeField] private Button nextQuestionnaireButton;

    [Header("Completion")]
    [SerializeField] private TMP_Text completedText;

    private void OnEnable()
    {
        if (participantIdInput != null)
        {
            participantIdInput.onValueChanged.AddListener(
                ValidateParticipantInput
            );
        }

        ValidateParticipantInput(
            participantIdInput != null
                ? participantIdInput.text
                : ""
        );
    }

    private void OnDisable()
    {
        if (participantIdInput != null)
        {
            participantIdInput.onValueChanged.RemoveListener(
                ValidateParticipantInput
            );
        }
    }

    public string GetParticipantId()
    {
        if (participantIdInput == null)
            return "";

        return participantIdInput.text.Trim().ToUpperInvariant();
    }

    private void ValidateParticipantInput(string input)
    {
        bool isValid = false;
        string errorMessage = "";

        if (!string.IsNullOrWhiteSpace(input))
        {
            try
            {
                Counterbalancing.GetOrder(input);
                isValid = true;
            }
            catch (ArgumentException exception)
            {
                errorMessage = exception.Message;
            }
        }

        if (setupErrorText != null)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                setupErrorText.text = "";
            }
            else
            {
                setupErrorText.text = isValid ? "" : errorMessage;
            }
        }

        if (startButton != null)
        {
            startButton.interactable = isValid;
        }
    }

    public void ShowSetup()
    {
        HideAllPanels();

        if (setupPanel != null)
            setupPanel.SetActive(true);

        if (setupErrorText != null)
            setupErrorText.text = "";

        ValidateParticipantInput(GetParticipantId());
    }

    public void ShowPractice()
    {
        HideAllPanels();

        if (practicePanel != null)
            practicePanel.SetActive(true);
    }

    public void ShowQuestionnaire(
        int runNumber,
        ExperimentCondition condition,
        bool isFinalQuestionnaire,
        bool showOpenQuestionnaireButton)
    {
        HideAllPanels();

        if (questionnairePanel != null)
            questionnairePanel.SetActive(true);

        // Titel aktualisieren.
        if (questionnaireTitleText != null)
        {
            questionnaireTitleText.text = isFinalQuestionnaire
                ? "Abschließender Fragebogen"
                : $"Fragebogen – Durchlauf {runNumber} von 3";
        }

        if (questionnaireDescriptionText != null)
        {
            questionnaireDescriptionText.text =
                $"Bitte fülle jetzt den Fragebogenteil für Bedingung " +
                $"{condition} vollständig aus. " +
                "Anschließend kannst du mit dem nächsten Schritt fortfahren.";
        }

        if (openQuestionnaireButton != null)
        {
            openQuestionnaireButton.gameObject.SetActive(
                showOpenQuestionnaireButton
            );
        }

        if (nextQuestionnaireButton != null)
        {
            nextQuestionnaireButton.gameObject.SetActive(true);

            TMP_Text buttonText =
                nextQuestionnaireButton.GetComponentInChildren<TMP_Text>();

            if (buttonText != null)
            {
                buttonText.text = isFinalQuestionnaire
                    ? "Experiment abschließen"
                    : "Weiter zum nächsten Durchgang";
            }
        }
    }

    public void ShowCompleted()
    {
        HideAllPanels();

        if (completedPanel != null)
            completedPanel.SetActive(true);

        if (completedText != null)
        {
            completedText.text =
                "Vielen Dank für deine Teilnahme! " +
                "Alle drei Durchgänge wurden erfolgreich abgeschlossen. " +
                "Du kannst nun zum Setup zurückkehren.";
        }
    }

    public void ShowPause()
    {
        HideAllPanels();

        if (pausePanel != null)
            pausePanel.SetActive(true);
    }

    public void ShowSetupError(string message)
    {
        if (setupErrorText != null)
            setupErrorText.text = message;

        if (startButton != null)
            startButton.interactable = false;
    }

    public void ClearParticipantInput()
    {
        if (participantIdInput != null)
            participantIdInput.text = "";

        if (setupErrorText != null)
            setupErrorText.text = "";

        if (startButton != null)
            startButton.interactable = false;
    }

    public void OpenQuestionnaireUrl(string url)
    {
        if (!string.IsNullOrWhiteSpace(url))
        {
            Application.OpenURL(url);
        }
        else
        {
            Debug.LogWarning(
                "ExperimentUIManager: Es wurde keine Fragebogen-URL hinterlegt."
            );
        }
    }

    public void HideAllPanels()
    {
        SetPanelActive(setupPanel, false);
        SetPanelActive(practicePanel, false);
        SetPanelActive(pausePanel, false);
        SetPanelActive(questionnairePanel, false);
        SetPanelActive(completedPanel, false);
    }

    private void SetPanelActive(GameObject panel, bool active)
    {
        if (panel != null)
            panel.SetActive(active);
    }
}
