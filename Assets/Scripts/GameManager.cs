using UnityEngine;
using System.Collections;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;
    
    [Header("Managers & Games")]
    public TutorialManager tutorialManager;
    public BalloonGame balloonGame;
    public RingGame ringGame;
    public RingCatchGame ringCatchGame;
    public GhostRecorder ghostRecorder;
    public GhostPlayer ghostPlayer;

    [Header("UI & Controls")]
    public GameObject mainMenuContainer;
    public GameObject mainScreen;
    public GameObject minigamesScreen;
    public GameObject trainingScreen;
    public GameObject balloonsScreen;
    public GameObject gameInfoScreen;
    public TMPro.TextMeshProUGUI gameInfoText;


    public float timeToExit = 2.0f;
    private float buttonTimer = 0f;

    [Header("Game Timer")]
    public float maxGameTime = 60f;
    private float currentGameTime = 0f;
    private float timeWhenGoalReached = -1f;
    private bool isGameTimerActive = false;

    private MiniGameBase currentGame;

    void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlayMenuMusic();
        }
    }
    
    void Update()
    {
        if (isGameTimerActive)
        {
            currentGameTime += Time.deltaTime;
            ScoreManager.instance.UpdateTimeDisplay(Mathf.Max(0, maxGameTime - currentGameTime));
            
            if (timeWhenGoalReached < 0f && ScoreManager.instance.GetScore() >= GetRequiredScore())
            {
                timeWhenGoalReached = currentGameTime;
            }
            
            if (currentGameTime >= maxGameTime)
            {
                ShowGameInfoScreen();
            }
        }

        if (OVRInput.Get(OVRInput.RawButton.B) || OVRInput.Get(OVRInput.RawButton.Y))
        {
            buttonTimer += Time.deltaTime;

            if (buttonTimer >= timeToExit)
            {
                if (tutorialManager != null && tutorialManager.isTutorialActive)
                {
                    ReturnToMenu("balloons");
                }
                else if (currentGame != null)
                {
                    ReturnToMenu();
                }
            }
        }
        else
        {
            buttonTimer = 0f;
        }
    }

    public void StartSpawning(string option)
    {
        if (currentGame != null) return; 

        if (mainMenuContainer != null) mainMenuContainer.SetActive(false);
        
        if (option == "tutorial")
        {
            tutorialManager.StartTutorial();
            return; 
        }

        if (DifficultyManager.instance != null)
        {
            DifficultyManager.instance.LoadDifficultyForGame(option);
        }

        ScoreManager.instance.ToggleScoreDisplay(option != "recordGhost");
        ScoreManager.instance.ToggleStateDisplay(option == "balloons" || option == "recordGhost" || option == "playGhost");

        // Assign the specific mini-game
        if (option == "ringCatch")
        {
            currentGame = ringCatchGame;
        }
        else if (option == "balloons")
        {
            currentGame = balloonGame;
        }
        else if (option == "rings")
        {
            currentGame = ringGame;
        }
        else if (option == "recordGhost")
        {
            currentGame = ghostRecorder;
        }
        else if (option == "playGhost")
        {
            currentGame = ghostPlayer;
        }

        if (option != "recordGhost")
        {
            string modeName = (option == "playGhost") ? "training" : option;
            IGameMetricsTracker tracker = (currentGame != null) ? currentGame.MetricsTracker : null;
            DataLogger.instance.StartLogging(modeName, tracker);
        }

        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlayGameMusic(option);
        }

        if (currentGame != null)
        {
            currentGame.StartGame();
            currentGameTime = 0f;
            timeWhenGoalReached = -1f;
            isGameTimerActive = (option == "balloons" || option == "rings" || option == "ringCatch");
            ScoreManager.instance.ToggleTimeDisplay(isGameTimerActive);
            
            ScoreManager.instance.InitializeScore(GetRequiredScore());
        }
    }

    public void ReturnToMenu(string returnTarget = "main")
    {
        if (tutorialManager != null && tutorialManager.isTutorialActive)
        {
            tutorialManager.StopTutorial();
        }

        // Stop the current mini-game
        if (currentGame != null)
        {
            currentGame.StopGame();
            currentGame = null;
        }
        
        isGameTimerActive = false;
        buttonTimer = 0f;

        if (DataLogger.instance != null)
        {
            DataLogger.instance.StopLogging();
        }

        // Cleanup active objects
        GameObject[] balloons = GameObject.FindGameObjectsWithTag("Balloon");
        foreach(GameObject b in balloons) Destroy(b);

        GameObject[] rings = GameObject.FindGameObjectsWithTag("Ring");
        foreach(GameObject r in rings) 
        {
            if (r.transform.parent != null) Destroy(r.transform.parent.gameObject);
            else Destroy(r);
        }

        GameObject[] catchableRings = GameObject.FindGameObjectsWithTag("CatchableRing");
        foreach(GameObject cr in catchableRings) Destroy(cr);

        // Reset UI & Scores
        if (mainMenuContainer != null) mainMenuContainer.SetActive(true);
        
        // Force return to requested screen
        if (mainScreen != null) mainScreen.SetActive(returnTarget == "main");
        if (minigamesScreen != null) minigamesScreen.SetActive(returnTarget == "minigames");
        if (trainingScreen != null) trainingScreen.SetActive(returnTarget == "training");
        if (balloonsScreen != null) balloonsScreen.SetActive(returnTarget == "balloons");
        if (gameInfoScreen != null) gameInfoScreen.SetActive(returnTarget == "info");
        ScoreManager.instance.ToggleScoreDisplay(false);
        ScoreManager.instance.ToggleStateDisplay(false);
        ScoreManager.instance.ToggleTimeDisplay(false);
        ScoreManager.instance.ResetScore();

        // Reset Weapon
        CutBalloon sword = FindAnyObjectByType<CutBalloon>();
        if (sword != null)
        {
            sword.ResetWeapon();
        }

        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlayMenuMusic();
        }
    }

    private void ShowGameInfoScreen()
    {
        int requiredScore = GetRequiredScore();
        int currentScore = ScoreManager.instance.GetScore();
        bool success = currentScore >= requiredScore;

        if (gameInfoText != null)
        {
            if (success)
            {
                gameInfoText.text = $"¡Objetivo completado!\nTiempo: {timeWhenGoalReached:F1}s\nPuntos: {currentScore}/{requiredScore}";
            }
            else
            {
                gameInfoText.text = $"¡Objetivo no alcanzado!\nPuntos: {currentScore}/{requiredScore}";
            }
        }
        
        ReturnToMenu("info");
    }

    public int GetRequiredScore()
    {
        if (DifficultyManager.instance == null) return 0;
        
        DifficultyLevel diff = DifficultyManager.instance.currentDifficulty;

        if (currentGame == balloonGame)
        {
            if (diff == DifficultyLevel.Easy) return 10;
            if (diff == DifficultyLevel.Medium) return 20;
            return 40;
        }
        else if (currentGame == ringGame)
        {
            if (diff == DifficultyLevel.Easy) return 10;
            if (diff == DifficultyLevel.Medium) return 15;
            return 20;
        }
        else if (currentGame == ringCatchGame)
        {
            if (diff == DifficultyLevel.Easy) return 10;
            if (diff == DifficultyLevel.Medium) return 15;
            return 25;
        }
        
        return 0;
    }

    public bool IsObjectiveCompleted()
    {
        int required = GetRequiredScore();
        if (required <= 0 || ScoreManager.instance == null) return false;
        return ScoreManager.instance.GetScore() >= required;
    }
}