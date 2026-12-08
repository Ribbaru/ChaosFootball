using System;
using TMPro;
using UnityEngine;

public class MatchUI : MonoBehaviour
{
    [Header("Компоненты Панели")]
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text finalScore;
    [SerializeField] private TMP_Text resultText;
    
    [SerializeField] private TMP_Text redScoreText;
    [SerializeField] private TMP_Text blueScoreText;
    [SerializeField] private TMP_Text timerText;
    public void ShowEndPanel(int redScore,int blueScore,GameState state)
    {
        endPanel.SetActive(true);
        finalScore.text = $"{redScore}:{blueScore}";
        switch (state)
        {
            case(GameState.redWin):
                resultText.text = "Красные победили!";
                resultText.color = Color.red;
                break;
            case (GameState.blueWin):
                resultText.text = "Синие победили!";
                resultText.color = Color.blue;
                break;
            default:
                resultText.text = "Ничья";
                resultText.color = Color.white;
                break;
        }
    }
    public void UpdateRedScore(int redScore)
    {
        redScoreText.text = redScore.ToString();
    }

    public void UpdateBlueScore(int blueScore)
    {
        blueScoreText.text = blueScore.ToString();
    }
    public void UpdateTimer(int timeRemaining)
    {
        int totalSeconds = Mathf.CeilToInt(timeRemaining);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        timerText.text = minutes.ToString("00")+":"+seconds.ToString("00");
    }
}
