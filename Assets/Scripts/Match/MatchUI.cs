using System.Collections;
using Fusion;
using TMPro;
using UnityEngine;

public class MatchUI : MonoBehaviour
{
    [SerializeField] private MatchManager matchManager;
    [Header("Верхняя панель")]
    [SerializeField] private TMP_Text redScoreText;
    [SerializeField] private TMP_Text blueScoreText;
    [SerializeField] private TMP_Text timerText;
    [Header("Объявления")]
    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private GameObject goalBanner;
    [Header("Оверлей")]
    [SerializeField] private GameObject backgroundDim;
    [SerializeField] private GameObject waitingPanel;
    [SerializeField] private TMP_Text waitingTimerText;
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private TMP_Text finalRedScore;
    [SerializeField] private TMP_Text finalBlueScore;

    [Header("Анимация отсчёта")]
    [SerializeField] private float popDuration = 0.35f;
    [SerializeField] private float popStartScale = 2f;
    [Header("Анимация гола")]
    [SerializeField, Min(0.01f)] private float goalPopDuration = 0.28f;

    private bool _initialized;
    private MatchState _currentState;
    private int _lastDisplayedSeconds = -1;
    private Coroutine _numberRoutine;
    private Coroutine _goalRoutine;
    private Vector3 _bannerScale;

    private void Awake()
    {
        _bannerScale = goalBanner.transform.localScale;
        HidePanels();
    }

    private void OnEnable()
    {
        _initialized = false;
        matchManager.ScoreChanged += UpdateScore;
        matchManager.StateChanged += UpdateState;
    }

    private void OnDisable()
    {
        if (matchManager)
        {
            matchManager.ScoreChanged -= UpdateScore;
            matchManager.StateChanged -= UpdateState;
        }
        StopAnimations();
    }

    private void StopAnimations()
    {
        if (_numberRoutine != null) StopCoroutine(_numberRoutine);
        if (_goalRoutine != null) StopCoroutine(_goalRoutine);
        _numberRoutine = null;
        _goalRoutine = null;
    }

    private void HidePanels()
    {
        countdownText.gameObject.SetActive(false);
        goalBanner.SetActive(false);
        backgroundDim.SetActive(false);
        waitingPanel.SetActive(false);
        waitingTimerText.gameObject.SetActive(false);
        endPanel.SetActive(false);
    }

    private void Update()
    {
        if (!matchManager || !matchManager.Object || !matchManager.Object.IsValid)
        {
            if (_initialized)
            {
                StopAnimations();
                HidePanels();
                _initialized = false;
            }
            return;
        }

        MatchState state = matchManager.State;
        if (!_initialized || state != _currentState) UpdateState(state);

        TickTimer timer;
        if (state == MatchState.Playing) timer = matchManager.MatchTimer;
        else if (state == MatchState.Countdown || state == MatchState.WaitingForReconnect)
            timer = matchManager.StateTimer;
        else return;

        int seconds = Mathf.Max(0, Mathf.CeilToInt(timer.RemainingTime(matchManager.Runner) ?? 0f));
        if (_lastDisplayedSeconds == seconds) return;
        _lastDisplayedSeconds = seconds;

        if (state == MatchState.Playing) timerText.text = FormatTime(seconds);
        else if (state == MatchState.WaitingForReconnect) waitingTimerText.text = FormatTime(seconds);
        else ShowCountdownNumber(seconds);
    }

    private static string FormatTime(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";

    private void UpdateScore(int red, int blue)
    {
        redScoreText.text = red.ToString();
        blueScoreText.text = blue.ToString();
        if (_currentState != MatchState.Finished) return;
        finalRedScore.text = red.ToString();
        finalBlueScore.text = blue.ToString();
        resultText.text = red == blue ? "Ничья!" : red > blue ? "Победа красных" : "Победа синих";
    }

    private void UpdateState(MatchState state)
    {
        if (_initialized && state == _currentState) return;
        _initialized = true;
        _currentState = state;
        _lastDisplayedSeconds = -1;
        StopAnimations();
        UpdateScore(matchManager.RedScore, matchManager.BlueScore);

        if (state != MatchState.Playing)
        {
            int left = Mathf.CeilToInt(matchManager.RemainingMatchTicks * matchManager.Runner.DeltaTime);
            timerText.text = FormatTime(left);
        }

        bool waiting = state == MatchState.WaitingForPlayers || state == MatchState.WaitingForReconnect;
        bool finished = state == MatchState.Finished;
        bool goal = state == MatchState.GoalCelebration;
        backgroundDim.SetActive(waiting || finished);
        waitingPanel.SetActive(waiting);
        waitingTimerText.gameObject.SetActive(state == MatchState.WaitingForReconnect);
        endPanel.SetActive(finished);
        countdownText.gameObject.SetActive(false);
        goalBanner.SetActive(goal);
        if (goal) _goalRoutine = StartCoroutine(AnimateGoal());
    }

    private IEnumerator AnimateGoal()
    {
        float duration = Mathf.Max(0.01f, goalPopDuration);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / duration)
        {
            float k = t - 1f;
            float ease = 1f + 2.70158f * k * k * k + 1.70158f * k * k;
            goalBanner.transform.localScale = _bannerScale * Mathf.LerpUnclamped(0.55f, 1f, ease);
            yield return null;
        }
        goalBanner.transform.localScale = _bannerScale;
        _goalRoutine = null;
    }

    private void ShowCountdownNumber(int seconds)
    {
        if (_numberRoutine != null) StopCoroutine(_numberRoutine);
        countdownText.gameObject.SetActive(seconds > 0);
        if (seconds <= 0) return;
        countdownText.text = seconds.ToString();
        _numberRoutine = StartCoroutine(Pop());
    }

    private IEnumerator Pop()
    {
        float duration = Mathf.Max(0.01f, popDuration);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / duration)
        {
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            countdownText.transform.localScale = Vector3.one * Mathf.Lerp(popStartScale, 1f, eased);
            countdownText.alpha = eased;
            yield return null;
        }
        countdownText.transform.localScale = Vector3.one;
        countdownText.alpha = 1f;
        _numberRoutine = null;
    }
}
