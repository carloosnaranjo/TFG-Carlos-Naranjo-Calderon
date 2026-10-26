using UnityEngine;
using System.Collections.Generic;
using TMPro;

[System.Serializable]
public struct DifficultyDisplay
{
    public string gameMode;
    public TextMeshProUGUI displayText;
}

public enum DifficultyLevel { Easy, Medium, High }

public class DifficultyManager : MonoBehaviour
{
    public static DifficultyManager instance;
    public DifficultyLevel currentDifficulty = DifficultyLevel.Medium;
    
    [Header("UI")]
    public List<DifficultyDisplay> difficultyDisplays = new List<DifficultyDisplay>();
    
    private Dictionary<string, DifficultyLevel> savedDifficulties = new Dictionary<string, DifficultyLevel>();

    void Awake()
    {
        if (instance == null) 
        { 
            instance = this; 
            DontDestroyOnLoad(gameObject); 
        }
        else 
        { 
            Destroy(gameObject); 
        }
    }

    void Start()
    {
        UpdateAllDifficultyDisplays();
    }

    public void SaveDifficultyForGame(string gameMode, DifficultyLevel level)
    {
        savedDifficulties[gameMode] = level;
        currentDifficulty = level;
        UpdateAllDifficultyDisplays();
        Debug.Log($"[DifficultyManager] Saved difficulty {level} for {gameMode}");
    }

    public void LoadDifficultyForGame(string gameMode)
    {
        if (savedDifficulties.ContainsKey(gameMode))
        {
            currentDifficulty = savedDifficulties[gameMode];
        }
        else
        {
            currentDifficulty = DifficultyLevel.Medium; // Default if not set
        }
        Debug.Log($"[DifficultyManager] Loaded difficulty {currentDifficulty} for {gameMode}");
    }

    public void UpdateAllDifficultyDisplays()
    {
        foreach (var display in difficultyDisplays)
        {
            if (display.displayText != null)
            {
                DifficultyLevel level = DifficultyLevel.Medium;
                if (savedDifficulties.ContainsKey(display.gameMode))
                {
                    level = savedDifficulties[display.gameMode];
                }
                display.displayText.text = $"Dificultad seleccionada: {level}";
            }
        }
    }

    public void SetDifficultyEasy()
    {
        currentDifficulty = DifficultyLevel.Easy;
        Debug.Log("[DifficultyManager] Difficulty set to Easy");
    }

    public void SetDifficultyMedium()
    {
        currentDifficulty = DifficultyLevel.Medium;
        Debug.Log("[DifficultyManager] Difficulty set to Medium");
    }

    public void SetDifficultyHigh()
    {
        currentDifficulty = DifficultyLevel.High;
        Debug.Log("[DifficultyManager] Difficulty set to High");
    }
}
