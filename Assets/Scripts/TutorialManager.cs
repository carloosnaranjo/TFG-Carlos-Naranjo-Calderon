using UnityEngine;
using TMPro;
using System.Collections;

public class TutorialManager : MonoBehaviour
{
    public bool isTutorialActive = false;
    private Coroutine tutorialCoroutine;

    [Header("Tutorial Configuration")]
    public TextMeshProUGUI tutorialText;
    public GameObject tutorialCanvas;
    public GameObject defenseHologram;
    
    [Header("Game References")]
    public GameObject balloonPrefab;
    public CutBalloon playerSword;
    public GameManager mainSpawner;
    public Transform playerPosition;

    public void StartTutorial()
    {
        isTutorialActive = true;
        if (tutorialCoroutine != null) StopCoroutine(tutorialCoroutine);
        tutorialCoroutine = StartCoroutine(TutorialSequence());
    }

    public void StopTutorial()
    {
        if (tutorialCoroutine != null)
        {
            StopCoroutine(tutorialCoroutine);
            tutorialCoroutine = null;
        }
        isTutorialActive = false;
        if (tutorialCanvas != null) tutorialCanvas.SetActive(false);
        if (defenseHologram != null) defenseHologram.SetActive(false);
    }

    private IEnumerator TutorialSequence()
    {
        playerSword.ResetWeapon();
        defenseHologram.SetActive(false);
        tutorialCanvas.SetActive(true);
        ScoreManager.instance.ToggleStateDisplay(true);

        tutorialText.text = "¡Bienvenido al tutorial!";
        yield return new WaitForSeconds(3f);

        tutorialText.text = "Un globo aparecerá delante de tí. ¡No lo explotes aún!";
        yield return new WaitForSeconds(3f);

        Vector3 spawnPos = new Vector3(playerPosition.position.x, 0f, playerPosition.position.z + 1.2f);
        GameObject tutorialBalloon1 = Instantiate(balloonPrefab, spawnPos, Quaternion.identity);
        FloatingBalloon fb1 = tutorialBalloon1.GetComponent<FloatingBalloon>();
        fb1.stopAtHeight = true;
        fb1.targetHeight = 0.6f;

        yield return new WaitForSeconds(2f);

        tutorialText.text = "¡Ahora explota el globo!";

        while (tutorialBalloon1 != null)
        {
            yield return null; 
        }

        tutorialText.text = "¿Has visto el texto 'Descargada'?\nDebes volver a la posición de guardia.";
        yield return new WaitForSeconds(5f);

        defenseHologram.SetActive(true);
        tutorialText.text = "Acerca la espada al holograma verde\nen tu pecho para recargar.";

        while (!playerSword.isArmed)
        {
            yield return null;
        }

        defenseHologram.SetActive(false);
        tutorialText.text = "¡Perfecto! La espada está 'Lista' de nuevo.";
        yield return new WaitForSeconds(4f);

        tutorialText.text = "¡Vamos a intentarlo una vez más!";
        GameObject tutorialBalloon2 = Instantiate(balloonPrefab, spawnPos, Quaternion.identity);
        tutorialBalloon2.GetComponent<FloatingBalloon>().stopAtHeight = true;
        tutorialBalloon2.GetComponent<FloatingBalloon>().targetHeight = 0.6f;
        
        yield return new WaitForSeconds(4f);
        tutorialText.text = "¡Explótalo!";

        while (tutorialBalloon2 != null) yield return null;

        tutorialText.text = "¡Recarga la espada de nuevo!";
        defenseHologram.SetActive(true);

        while (!playerSword.isArmed) yield return null;
        
        defenseHologram.SetActive(false);

        tutorialText.text = "¡Genial! Ahora practica durante 10 segundos.";
        yield return new WaitForSeconds(4f);
        
        tutorialText.text = "¡Modo práctica!";
        ScoreManager.instance.ToggleScoreDisplay(true);
        mainSpawner.StartSpawning("balloons");

        yield return new WaitForSeconds(10f);

        tutorialText.text = "¡Tutorial completado!";
        yield return new WaitForSeconds(3f);
        mainSpawner.ReturnToMenu("balloons");
    }
}