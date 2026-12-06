using System;
using UnityEngine;
using System.IO;
using System.Text;
using System.Globalization;
using System.Collections.Generic;

public class TelemetryManager : MonoBehaviour
{
    public static TelemetryManager Instance { get; private set; }

    [Header("Session Configuration")]
    [SerializeField] private string participantId = "P01";
    [SerializeField] private string condition = "A";
    [SerializeField] private int runNumber = 1;

    [Tooltip("Automatisch berechnete kürzeste begehbare Wegstrecke in Metern.")]
    [SerializeField] private float optimalDistance = 0f;
    [SerializeField] private OptimalPathCalculator pathCalculator;

    [Header("Player")]
    [SerializeField] private Transform playerTransform;

    [Tooltip("Optional: Kamera-Transform für die Rotationsmessung.")]
    [SerializeField] private Transform rotationTransform;

    [Header("Reorientation Detection")]
    [SerializeField] private float stationarySpeedThreshold = 0.1f;
    [SerializeField] private float stationaryDurationThreshold = 1.5f;

    public event Action TrialFinished;

    private bool isTracking;
    private bool isPaused;

    private string trialStatus;

    private float trialStartTime;
    private float totalSolveTime;
    private float timeToFirstMove = -1f;
    private float totalDistance;
    private float cumulativeRotationY;

    private Vector3 lastPosition;
    private float lastRotationY;
    private float currentPlayerSpeed;

    private float stationaryTimer;
    private bool reorientationStopCounted;
    private int reorientStopsCount;

    private readonly Dictionary<string, float> activeNodeEntries =
        new Dictionary<string, float>();

    private int nodeVisitCount;
    private float totalNodeDwellTime;

    private int wrongTurnsCount;

    private int loopEntriesCount;
    private int loopsCompletedCount;
    private int loopAbortedCount;

    private readonly Dictionary<string, string> activeLoops =
        new Dictionary<string, string>();

    private readonly List<string> eventLog =
        new List<string>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        FindPlayerReferences();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void FindPlayerReferences()
    {
        if (playerTransform == null)
        {
            GameObject player =
                GameObject.FindGameObjectWithTag("Player");

            if (player != null)
            {
                playerTransform = player.transform;
            }
        }

        if (rotationTransform == null && playerTransform != null)
        {
            rotationTransform = playerTransform;
        }

        if (playerTransform == null)
        {
            Debug.LogError(
                "TelemetryManager: Kein Player mit Tag 'Player' gefunden."
            );
        }
    }

    private void Start()
    {
        optimalDistance = 0f;

        if (pathCalculator == null)
        {
            Debug.LogError(
                "TelemetryManager: OptimalPathCalculator wurde nicht zugewiesen."
            );
            return;
        }

        if (!pathCalculator.CalculateOptimalDistance())
        {
            Debug.LogError(
                "TelemetryManager: Optimale Wegstrecke konnte nicht berechnet werden."
            );
            return;
        }

        optimalDistance = pathCalculator.OptimalDistance;

        if (optimalDistance <= 0f)
        {
            Debug.LogError(
                "TelemetryManager: Berechnete Wegstrecke ist ungültig."
            );

            optimalDistance = 0f;
            return;
        }

        Debug.Log(
            $"TelemetryManager: Optimale Wegstrecke beträgt {optimalDistance:F2} m."
        );
    }

    private void Update()
    {
        if (!isTracking || playerTransform == null)
            return;

        if (Time.timeScale == 0f)
        {
            isPaused = true;
            return;
        }

        float deltaTime = Time.deltaTime;

        if (deltaTime <= 0f)
            return;

        if (isPaused)
        {
            lastPosition = playerTransform.position;
            lastRotationY = GetCurrentRotationY();

            currentPlayerSpeed = 0f;
            stationaryTimer = 0f;
            reorientationStopCounted = false;

            isPaused = false;
            return;
        }

        UpdateElapsedTime();

        TrackMovement(deltaTime);
        TrackRotation();
        TrackReorientation(deltaTime);
    }

    private void UpdateElapsedTime()
    {
        if (!isTracking)
            return;

        totalSolveTime = Mathf.Max(
            0f,
            Time.time - trialStartTime
        );
    }

    public void ConfigureTrial(
        string newParticipantId,
        string newCondition,
        int newRunNumber)
    {
        if (isTracking)
        {
            Debug.LogError(
                "TelemetryManager: Ein laufender Versuch kann " +
                "nicht neu konfiguriert werden."
            );

            return;
        }

        participantId = newParticipantId;
        condition = newCondition;
        runNumber = newRunNumber;

        FindPlayerReferences();
    }

    public void BeginTrial()
    {
        StartTrial();
    }

    private void StartTrial()
    {
        if (isTracking)
            return;

        if (playerTransform == null)
        {
            FindPlayerReferences();
        }

        if (playerTransform == null)
        {
            Debug.LogError(
                "TelemetryManager: Player Transform fehlt."
            );

            return;
        }

        if (optimalDistance <= 0f)
        {
            Debug.LogError(
                "TelemetryManager: Versuch kann nicht starten, " +
                "da keine gültige optimale Wegstrecke vorliegt."
            );

            return;
        }

        ResetTrialData();

        trialStatus = "Completed";

        trialStartTime = Time.time;
        totalSolveTime = 0f;

        isTracking = true;
        isPaused = false;

        lastPosition = playerTransform.position;
        lastRotationY = GetCurrentRotationY();

        LogEvent("TrialStart", "Start");

        Debug.Log(
            $"Telemetry: Versuch gestartet. " +
            $"Teilnehmer {participantId}, " +
            $"Bedingung {condition}, " +
            $"Durchlauf {runNumber}."
        );
    }

    private void TrackMovement(float deltaTime)
    {
        Vector3 currentPosition = playerTransform.position;

        float frameDistance = Vector3.Distance(
            currentPosition,
            lastPosition
        );

        totalDistance += frameDistance;

        if (timeToFirstMove < 0f && frameDistance > 0.01f)
        {
            timeToFirstMove = totalSolveTime;
        }

        currentPlayerSpeed = frameDistance / deltaTime;

        lastPosition = currentPosition;
    }

    private float GetCurrentRotationY()
    {
        Transform target =
            rotationTransform != null
                ? rotationTransform
                : playerTransform;

        return target.eulerAngles.y;
    }

    private void TrackRotation()
    {
        float currentRotationY = GetCurrentRotationY();

        float rotationDelta = Mathf.Abs(
            Mathf.DeltaAngle(lastRotationY, currentRotationY)
        );

        cumulativeRotationY += rotationDelta;

        lastRotationY = currentRotationY;
    }
    private void TrackReorientation(float deltaTime)
    {
        if (currentPlayerSpeed < stationarySpeedThreshold)
        {
            stationaryTimer += deltaTime;

            if (stationaryTimer >= stationaryDurationThreshold &&
                !reorientationStopCounted)
            {
                reorientStopsCount++;
                reorientationStopCounted = true;

                LogEvent("ReorientationStop", "Player");
            }
        }
        else
        {
            stationaryTimer = 0f;
            reorientationStopCounted = false;
        }
    }

    public void ZoneEntered(
        ZoneType zoneType,
        string zoneId,
        string boundaryId = ""
    )
    {
        if (playerTransform == null)
            return;

        UpdateElapsedTime();

        switch (zoneType)
        {
            case ZoneType.Start:
                StartTrial();
                break;

            case ZoneType.Goal:
                FinishTrial();
                break;

            case ZoneType.DecisionNode:
                EnterDecisionNode(zoneId);
                break;

            case ZoneType.DeadEndEntry:
                EnterDeadEnd(zoneId);
                break;

            case ZoneType.LoopBoundary:
                CrossLoopBoundary(zoneId, boundaryId);
                break;
        }
    }

    public void ZoneExited(
        ZoneType zoneType,
        string zoneId,
        string boundaryId = ""
    )
    {
        if (!isTracking)
            return;

        UpdateElapsedTime();

        if (zoneType == ZoneType.DecisionNode)
        {
            ExitDecisionNode(zoneId);
        }

        LogEvent(
            "Exit",
            zoneId,
            string.IsNullOrEmpty(boundaryId)
                ? ""
                : "Boundary=" + boundaryId
        );
    }

    private void CrossLoopBoundary(
        string loopId,
        string boundaryId
    )
    {
        if (!isTracking)
            return;

        if (string.IsNullOrEmpty(boundaryId))
        {
            Debug.LogWarning(
                "LoopBoundary ohne BoundaryID: " + loopId
            );

            return;
        }

        if (!activeLoops.ContainsKey(loopId))
        {
            activeLoops.Add(loopId, boundaryId);

            loopEntriesCount++;

            LogEvent(
                "LoopEntered",
                loopId,
                "Boundary=" + boundaryId
            );

            return;
        }

        string entryBoundary = activeLoops[loopId];

        if (entryBoundary == boundaryId)
        {
            activeLoops.Remove(loopId);

            loopAbortedCount++;

            LogEvent(
                "LoopAborted",
                loopId,
                "ReturnedTo=" + boundaryId
            );

            return;
        }

        activeLoops.Remove(loopId);

        loopsCompletedCount++;

        LogEvent(
            "LoopCompleted",
            loopId,
            "EnteredAt=" + entryBoundary +
            ";ExitedAt=" + boundaryId
        );
    }

    private void CloseActiveLoopsAsAborted()
    {
        List<string> activeIds =
            new List<string>(activeLoops.Keys);

        foreach (string loopId in activeIds)
        {
            string entryBoundary = activeLoops[loopId];

            loopAbortedCount++;

            LogEvent(
                "LoopAborted",
                loopId,
                "TrialEndedWhileInside;EnteredAt=" + entryBoundary
            );

            activeLoops.Remove(loopId);
        }
    }

    private void EnterDecisionNode(string zoneId)
    {
        if (!isTracking)
            return;

        if (activeNodeEntries.ContainsKey(zoneId))
            return;

        activeNodeEntries.Add(
            zoneId,
            totalSolveTime
        );

        nodeVisitCount++;

        LogEvent("DecisionNodeEnter", zoneId);
    }

    private void ExitDecisionNode(string zoneId)
    {
        if (!activeNodeEntries.TryGetValue(
            zoneId,
            out float entryTime))
        {
            return;
        }

        float dwellTime = totalSolveTime - entryTime;

        totalNodeDwellTime += dwellTime;

        activeNodeEntries.Remove(zoneId);

        LogEvent(
            "DecisionNodeExit",
            zoneId,
            "DwellTime=" + Format(dwellTime)
        );
    }

    private void CloseActiveNodeVisits()
    {
        List<string> activeIds =
            new List<string>(activeNodeEntries.Keys);

        foreach (string zoneId in activeIds)
        {
            ExitDecisionNode(zoneId);
        }
    }

    private void EnterDeadEnd(string zoneId)
    {
        if (!isTracking)
            return;

        wrongTurnsCount++;

        LogEvent("WrongTurn", zoneId);
    }
    private void FinishTrial()
    {
        if (!isTracking)
            return;

        UpdateElapsedTime();

        CloseActiveNodeVisits();
        CloseActiveLoopsAsAborted();

        trialStatus = "Completed";

        LogEvent("TrialEnd", "Goal");

        isTracking = false;
        isPaused = false;

        ExportData();

        TrialFinished?.Invoke();

        Debug.Log(
            "Telemetry: Versuch regulär beendet und Daten exportiert."
        );
    }

    public void AbortTrial()
    {
        if (!isTracking)
            return;

        UpdateElapsedTime();

        CloseActiveNodeVisits();
        CloseActiveLoopsAsAborted();

        trialStatus = "Aborted";

        LogEvent("TrialAborted", "Experiment");

        isTracking = false;
        isPaused = false;

        ExportData();

        Debug.LogWarning(
            "Telemetry: Versuch abgebrochen und Daten exportiert."
        );
    }

    private void ResetTrialData()
    {
        totalSolveTime = 0f;
        timeToFirstMove = -1f;
        totalDistance = 0f;
        cumulativeRotationY = 0f;

        lastPosition = Vector3.zero;
        lastRotationY = 0f;
        currentPlayerSpeed = 0f;

        stationaryTimer = 0f;
        reorientationStopCounted = false;
        reorientStopsCount = 0;

        nodeVisitCount = 0;
        totalNodeDwellTime = 0f;
        activeNodeEntries.Clear();

        wrongTurnsCount = 0;

        loopEntriesCount = 0;
        loopsCompletedCount = 0;
        loopAbortedCount = 0;
        activeLoops.Clear();

        eventLog.Clear();
    }

    private void LogEvent(
        string eventType,
        string zoneId,
        string additionalInfo = ""
    )
    {
        if (playerTransform == null)
            return;

        Vector3 position = playerTransform.position;

        string row = string.Join(";",
            Format(totalSolveTime),
            CsvEscape(eventType),
            CsvEscape(zoneId),
            Format(position.x),
            Format(position.y),
            Format(position.z),
            CsvEscape(additionalInfo)
        );

        eventLog.Add(row);
    }

    private void ExportData()
    {
        try
        {
            string directory =
            Path.Combine(Application.dataPath, "..", "TestResults");

            Directory.CreateDirectory(directory);

            string timestamp = DateTime.Now.ToString(
                "yyyyMMdd_HHmmss",
                CultureInfo.InvariantCulture
            );

            string filePrefix =
                MakeSafeFileName(participantId) + "_" +
                MakeSafeFileName(condition) + "_Run" +
                runNumber.ToString(CultureInfo.InvariantCulture) +
                "_" + timestamp;

            string summaryPath = Path.Combine(
                directory,
                filePrefix + "_Summary.csv"
            );

            string eventsPath = Path.Combine(
                directory,
                filePrefix + "_Events.csv"
            );

            ExportSummary(summaryPath);
            ExportEvents(eventsPath);

            Debug.Log(
                "Telemetry gespeichert unter: " + directory
            );
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "Telemetry: Fehler beim Exportieren der Daten: " +
                exception.Message
            );
        }
    }

    private void ExportSummary(string path)
    {
        float pathEfficiency = 0f;

        if (totalDistance > 0f && optimalDistance > 0f)
        {
            pathEfficiency = optimalDistance / totalDistance;
        }

        StringBuilder csv = new StringBuilder();

        csv.AppendLine(
            "ParticipantID;Condition;RunNumber;TrialStatus;" +
            "TotalSolveTime_Sec;TimeToFirstMove_Sec;" +
            "TotalDistance_Meters;OptimalDistance_Meters;" +
            "PathEfficiency;NodeVisitCount;TotalNodeDwellTime_Sec;" +
            "WrongTurns_Count;" +
            "LoopEntries;LoopsCompleted;LoopAborted_Count;" +
            "ReorientStops_Count;CumulativeRotationY_Degrees"
        );

        csv.AppendLine(string.Join(";",
            CsvEscape(participantId),
            CsvEscape(condition),
            runNumber.ToString(CultureInfo.InvariantCulture),
            CsvEscape(trialStatus),
            Format(totalSolveTime),
            Format(timeToFirstMove),
            Format(totalDistance),
            Format(optimalDistance),
            Format(pathEfficiency),
            nodeVisitCount.ToString(CultureInfo.InvariantCulture),
            Format(totalNodeDwellTime),
            wrongTurnsCount.ToString(CultureInfo.InvariantCulture),
            loopEntriesCount.ToString(CultureInfo.InvariantCulture),
            loopsCompletedCount.ToString(CultureInfo.InvariantCulture),
            loopAbortedCount.ToString(CultureInfo.InvariantCulture),
            reorientStopsCount.ToString(CultureInfo.InvariantCulture),
            Format(cumulativeRotationY)
        ));

        File.WriteAllText(
            path,
            csv.ToString(),
            Encoding.UTF8
        );
    }

    private void ExportEvents(string path)
    {
        StringBuilder csv = new StringBuilder();

        csv.AppendLine(
            "ElapsedTime_Sec;EventType;ZoneID;" +
            "PlayerX;PlayerY;PlayerZ;AdditionalInfo"
        );

        foreach (string row in eventLog)
        {
            csv.AppendLine(row);
        }

        File.WriteAllText(
            path,
            csv.ToString(),
            Encoding.UTF8
        );
    }

    private static string Format(float value)
    {
        return value.ToString(
            "F3",
            CultureInfo.InvariantCulture
        );
    }

    private static string CsvEscape(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    private static string MakeSafeFileName(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "Unknown";

        foreach (char invalidChar in Path.GetInvalidFileNameChars())
        {
            value = value.Replace(invalidChar, '_');
        }

        return value;
    }
}
