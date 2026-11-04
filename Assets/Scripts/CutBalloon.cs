using UnityEngine;

public class CutBalloon : MonoBehaviour
{
    [Header("Recovery Configuration")]
    public Transform playerHead; 
    public float recoveryDistance = 0.4f; 
    public AudioClip readySound;
    
    private AudioSource audioSource;
    public AudioClip popSound;
    [HideInInspector] public bool isArmed = true;

    [Header("Visuals")]
    public GameObject explosionPrefab;
    
    private float disarmTime = -1f;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (playerHead == null)
        {
            GameObject g = GameObject.Find("CenterEyeAnchor");
            if (g != null) playerHead = g.transform;
            else if (Camera.main != null) playerHead = Camera.main.transform;
        }

        CalibrationProfile profile = CalibrationProfileStore.Load();
        if (profile != null && profile.guardHandDistance > 0f)
        {
            recoveryDistance = profile.guardHandDistance;
        }
    }

    void Update()
    {
        if (!isArmed && playerHead != null)
        {
            float distance = Vector3.Distance(transform.position, playerHead.position);

            if (distance <= recoveryDistance)
            {
                isArmed = true; 
                float reloadDuration = (disarmTime > 0f) ? (Time.time - disarmTime) : 0f;
                disarmTime = -1f;

                ScoreManager.instance.ChangeState("Lista", Color.green);
                
                if (audioSource != null && readySound != null)
                {
                    audioSource.PlayOneShot(readySound);
                }
                if (HapticManager.instance != null)
                {
                    HapticManager.instance.TriggerWeaponReload();
                }

                if (BalloonMetricsTracker.instance != null)
                {
                    BalloonMetricsTracker.instance.OnWeaponReloaded(reloadDuration);
                }
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (isArmed && other.CompareTag("Balloon"))
        {
            if (explosionPrefab != null)
            {
                GameObject explosion = Instantiate(explosionPrefab, other.transform.position, Quaternion.identity);
                Destroy(explosion, 2f); 
            }
            if (popSound != null)
            {
                AudioSource.PlayClipAtPoint(popSound, other.transform.position);
            }
            Destroy(other.gameObject);
            ScoreManager.instance.AddPoint();
            ScoreManager.instance.ChangeState("Descargada", Color.red);
            
            disarmTime = Time.time;
            isArmed = false;

            if (BalloonMetricsTracker.instance != null)
            {
                BalloonMetricsTracker.instance.OnBalloonHit();
                BalloonMetricsTracker.instance.OnWeaponDisarmed();
            }

            if (HapticManager.instance != null)
            {
                HapticManager.instance.TriggerBalloonPop();
            }
        }
    }

    public void ResetWeapon()
    {
        isArmed = true;
        disarmTime = -1f;
        if (BalloonMetricsTracker.instance != null)
        {
            BalloonMetricsTracker.instance.ResetWeaponState();
        }
    }
}