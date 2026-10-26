using UnityEngine;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager instance; 

    public TextMeshProUGUI Score_Text;
    public TextMeshProUGUI State_Text;
    public TextMeshProUGUI Time_Text;

    private int score = 0;
    private string scorePrefix = "Puntos: ";

    private int targetScore = 0;
    private Color originalScoreColor = Color.white;

    void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
        
        if (Score_Text != null) originalScoreColor = Score_Text.color;
    }

    void Start()
    {
        ResetScore();
        ToggleScoreDisplay(false);
        ToggleStateDisplay(false);
        ToggleTimeDisplay(false);
    }

    public void AddPoint()
    {
        score++;
        UpdateScore();
    }

    public int GetScore()
    {
        return score;
    }

    public void SetScorePrefix(string prefix)
    {
        scorePrefix = prefix;
        UpdateScore();
    }

    public void InitializeScore(int target)
    {
        targetScore = target;
        score = 0;
        if (Score_Text != null) Score_Text.color = originalScoreColor;
        UpdateScore();
    }

    private void UpdateScore()
    {
        if (Score_Text != null)
        {
            if (targetScore > 0)
            {
                Score_Text.text = $"{scorePrefix}{score}/{targetScore}";
                if (score >= targetScore)
                    Score_Text.color = Color.green;
                else
                    Score_Text.color = originalScoreColor;
            }
            else
            {
                Score_Text.text = scorePrefix + score;
            }
        }
    }

    public void ChangeState(string state, Color textColor)
    {
        if (State_Text != null)
        {
            State_Text.text = state;
            State_Text.color = textColor;
        }
    }

    public void ToggleScoreDisplay(bool show)
    {
        if (Score_Text != null)
        {
            Score_Text.gameObject.SetActive(show);
        }
    }

    public void ToggleStateDisplay(bool show)
    {
        if (State_Text != null)
        {
            State_Text.gameObject.SetActive(show);
        }
    }

    public void ToggleTimeDisplay(bool show)
    {
        if (Time_Text != null)
        {
            Time_Text.gameObject.SetActive(show);
        }
    }

    public void UpdateTimeDisplay(float timeInSeconds)
    {
        if (Time_Text != null)
        {
            int minutes = Mathf.FloorToInt(timeInSeconds / 60F);
            int seconds = Mathf.FloorToInt(timeInSeconds - minutes * 60);
            Time_Text.text = string.Format("{0:00}:{1:00}", minutes, seconds);
        }
    }

    public void ResetScore()
    {
        score = 0;
        targetScore = 0;
        scorePrefix = "Puntos: ";
        if (Score_Text != null) Score_Text.color = originalScoreColor;
        UpdateScore();
        ChangeState("Lista", Color.green);
        UpdateTimeDisplay(0f);
    }
}