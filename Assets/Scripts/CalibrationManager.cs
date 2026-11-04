using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class CalibrationManager : MonoBehaviour
{
    [Header("Tracking references (drag them from the Hierarchy)")]
    public Transform head;
    public Transform hand;
    public Transform swordTip;
    [Header("Left Hand references (used if left hand is selected)")]
    public Transform leftHand;
    public Transform leftSwordTip;

    [Header("UI Instructions & Navigation")]
    public TextMeshProUGUI instructionsText;
    [Tooltip("Main menu button. Hidden during calibration and restored when completed.")]
    public GameObject mainMenuButton;

    [Header("3D arrow indicator")]
    [Tooltip("Arrow material (recommended: URP/Unlit). If empty, I create one.")]
    public Material arrowMaterial;
    [Tooltip("Distance of the arrow in front of the guard (meters) - same plane as the text")]
    public float arrowDistance = 1.0f;
    [Tooltip("Scale of the arrow")]
    public float arrowScale = 1.0f;
    [Tooltip("Color used if the material is not assigned")]
    public Color arrowColor = new Color(1f, 0.82f, 0.1f);

    [Header("Target Sphere (Reference Target)")]
    [Tooltip("Reference sphere prefab that the user tries to touch (drag from project). If not assigned, no sphere appears.")]
    public GameObject targetSpherePrefab;
    [Tooltip("Target position for Forward Central")]
    public Vector3 targetForwardCentral = new Vector3(0f, 1.25f, 2.5f);
    [Tooltip("Target position for High Inside (top-left)")]
    public Vector3 targetHighInside = new Vector3(-1f, 2.5f, 2.5f);
    [Tooltip("Target position for High Outside (top-right)")]
    public Vector3 targetHighOutside = new Vector3(1f, 2.5f, 2.5f);
    [Tooltip("Target position for Low Inside (bottom-left)")]
    public Vector3 targetLowInside = new Vector3(-1f, 0f, 2.5f);
    [Tooltip("Target position for Low Outside (bottom-right)")]
    public Vector3 targetLowOutside = new Vector3(1f, 0f, 2.5f);

    [Header("Timings (seconds)")]
    public float prepareSeconds = 4f;
    public float repCountdownSeconds = 3f;
    public float explorationDuration = 8f;
    public float recordedPauseSeconds = 1.5f;
    public float finishedPauseSeconds = 2.5f;

    [Header("On-screen texts (English)")]
    [TextArea] public string prepareText = "Prepare: get into guard position";
    [TextArea] public string guardText = "Get into guard position and stay still";
    [TextArea] public string prepareExtensionText = "Get ready to reach the yellow sphere!";
    [TextArea] public string returnToGuardText = "Return to guard position";
    [TextArea] public string forwardText = "Reach FORWARD to the YELLOW SPHERE as far as you can!";
    [TextArea] public string highInsideText = "Reach HIGH and LEFT to the YELLOW SPHERE as far as you can!";
    [TextArea] public string highOutsideText = "Reach HIGH and RIGHT to the YELLOW SPHERE as far as you can!";
    [TextArea] public string lowOutsideText = "Reach LOW and RIGHT to the YELLOW SPHERE as far as you can!";
    [TextArea] public string lowInsideText = "Reach LOW and LEFT to the YELLOW SPHERE as far as you can!";
    [TextArea] public string backText = "Lean your TORSO BACKWARD as far as you can!";
    [TextArea] public string recordedText = "Recorded!";
    [TextArea] public string finishedText = "Calibration completed";

    [Tooltip("Subject selection screen. {0} is replaced with the current ID (e.g. S03).")]
    [TextArea]
    public string subjectText =
        "SUBJECT: {0}\n\nB / Y = next subject\nA / X = previous subject\n\nTRIGGER = confirm and start";

    [Header("Subject data")]
    [Tooltip("Initial value on first app launch.")]
    public string subjectId = "S01";
    [Tooltip("Shows the subject ID across all screens.")]
    public bool showSubjectInText = true;

    [Header("Exploration & Guard parameters")]
    public float holdRadius = 0.04f;
    public float holdDuration = 1.5f;

    // Sequence of directions
    private class Step
    {
        public FencingDirection dir;
        public string text;
        public Vector3 aim;
        public bool showArrow;
        public bool placement;
        public bool useHead;
        public bool showTargetSphere;
    }
    private List<Step> sequence;
    private int currentStepIndex;

    // Internal state
    private enum Phase { SubjectSelect, Prepare, WaitGuard, RepCountdown, RecordReach, RecordedPause, Finished }
    private Phase phase;

    private CalibrationProfile profile;
    private bool guardCaptured;

    private float countdownTimer;
    private string countdownLabel = "";

    private float holdTimer;
    private float guardTimer;
    private Vector3 holdAnchorW;
    private Vector3 sumHand, sumTip, sumHead;
    private int sampleCount;

    private float explorationTimer;
    private float currentMaxMetric;
    private CalibrationSample bestSample;

    private DirectionMeasurement currentDir;
    private int currentRep;
    private string currentInstruction = "";
    private Vector3 currentAimLocal = Vector3.forward;
    private bool currentUsesHead = false;

    private GameObject arrowObj;
    private GameObject targetSphereInstance;

    void Start()
    {
        if (HapticManager.savedDominantHand == DominantHand.Left)
        {
            if (leftHand != null) hand = leftHand;
            if (leftSwordTip != null) swordTip = leftSwordTip;
        }

        if (!ReferencesValid()) return;

        SubjectSession.InitializeOnce(subjectId);

        BuildArrow();
        BuildSequence();
        RestartCalibration();

        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlayCalibrationMusic();
        }
    }

    private void BuildSequence()
    {
        sequence = new List<Step>
        {
            new Step { dir = FencingDirection.ForwardCentral, text = forwardText,     aim = new Vector3( 0,  0.5f, 1), showArrow = true,  placement = true,  useHead = false, showTargetSphere = true  },
            new Step { dir = FencingDirection.HighInside,     text = highInsideText,   aim = new Vector3(-1,  1, 0),    showArrow = true,  placement = true,  useHead = false, showTargetSphere = true  },
            new Step { dir = FencingDirection.HighOutside,    text = highOutsideText,  aim = new Vector3( 1,  1, 0),    showArrow = true,  placement = true,  useHead = false, showTargetSphere = true  },
            new Step { dir = FencingDirection.LowOutside,     text = lowOutsideText,   aim = new Vector3( 1, -1, 0),    showArrow = true,  placement = true,  useHead = false, showTargetSphere = true  },
            new Step { dir = FencingDirection.LowInside,      text = lowInsideText,    aim = new Vector3(-1, -1, 0),    showArrow = true,  placement = true,  useHead = false, showTargetSphere = true  },
            new Step { dir = FencingDirection.BackwardLean,   text = backText,         aim = new Vector3( 0,  0,-1),    showArrow = false, placement = false, useHead = true,  showTargetSphere = false },
        };
    }

    public void RestartCalibration()
    {
        profile = new CalibrationProfile();
        profile.subjectId = SubjectSession.SubjectId;

        guardCaptured = false;
        currentStepIndex = 0;
        phase = Phase.SubjectSelect;
        countdownTimer = prepareSeconds;

        ShowArrow(false);
        ShowTargetSphere(false, Vector3.zero);
        if (mainMenuButton != null) mainMenuButton.SetActive(true);
        ShowSubjectPrompt();
    }

    void Update()
    {
        if (profile == null) return;

        if (phase != Phase.SubjectSelect && (OVRInput.GetDown(OVRInput.RawButton.B) || OVRInput.GetDown(OVRInput.RawButton.Y)))
        {
            RestartCalibration();
            return;
        }

        switch (phase)
        {
            case Phase.Finished: UpdateFinished(); break;
            case Phase.SubjectSelect: UpdateSubjectSelect(); break;
            case Phase.Prepare: UpdatePrepare(); break;
            case Phase.WaitGuard: DetectGuardHold(); break;
            case Phase.RepCountdown: UpdateRepCountdown(); break;
            case Phase.RecordReach: UpdateRecordReach(); break;
            case Phase.RecordedPause: UpdateRecordedPause(); break;
        }
    }

    // Subject selection
    private void ShowSubjectPrompt()
    {
        SetText(string.Format(subjectText, SubjectSession.SubjectId));
    }

    private void UpdateSubjectSelect()
    {
        if (OVRInput.GetDown(OVRInput.RawButton.B) || OVRInput.GetDown(OVRInput.RawButton.Y))
        {
            SubjectSession.Next();
            ShowSubjectPrompt();
            return;
        }

        if (OVRInput.GetDown(OVRInput.RawButton.A) || OVRInput.GetDown(OVRInput.RawButton.X))
        {
            SubjectSession.Previous();
            ShowSubjectPrompt();
            return;
        }

        if (OVRInput.GetDown(OVRInput.RawButton.RIndexTrigger) || OVRInput.GetDown(OVRInput.RawButton.LIndexTrigger))
        {
            profile.subjectId = SubjectSession.SubjectId;
            Debug.Log("[Calibration] Subject confirmed: " + profile.subjectId);

            if (mainMenuButton != null) mainMenuButton.SetActive(false);

            phase = Phase.Prepare;
            countdownTimer = prepareSeconds;
            SetText(prepareText + "\n" + Mathf.CeilToInt(countdownTimer));
        }
    }

    // Preparation -> guard
    private void UpdatePrepare()
    {
        countdownTimer -= Time.deltaTime;
        if (countdownTimer <= 0f) { BeginWaitGuard(); return; }
        SetText(prepareText + "\n" + Mathf.CeilToInt(countdownTimer));
    }

    private void BeginWaitGuard()
    {
        phase = Phase.WaitGuard;
        currentUsesHead = false;
        ResetHold();
        guardTimer = 0f;
        ShowArrow(false);
        SetText(guardText);
    }

    private void DetectGuardHold()
    {
        guardTimer += Time.deltaTime;
        Vector3 trackW = hand.position;

        if (Vector3.Distance(trackW, holdAnchorW) < holdRadius)
        {
            holdTimer += Time.deltaTime;
            sumHand += hand.position;
            sumTip += swordTip.position;
            sumHead += head.position;
            sampleCount++;
        }
        else
        {
            holdAnchorW = trackW;
            holdTimer = 0f;
            sumHand = sumTip = sumHead = Vector3.zero;
            sampleCount = 0;
        }

        if ((holdTimer >= holdDuration && sampleCount > 0) || (guardTimer >= 5.0f && sampleCount > 0))
        {
            CaptureGuard();
            StartStep(0);
        }
    }

    private void BeginRepCountdown()
    {
        phase = Phase.RepCountdown;
        countdownTimer = repCountdownSeconds;
        countdownLabel = (currentStepIndex == 0) ? prepareExtensionText : returnToGuardText;
        SetText(countdownLabel + "\n" + Mathf.CeilToInt(countdownTimer));
    }

    private void UpdateRepCountdown()
    {
        countdownTimer -= Time.deltaTime;
        if (countdownTimer <= 0f) { BeginRecordReach(); return; }
        SetText(countdownLabel + "\n" + Mathf.CeilToInt(countdownTimer));
    }

    private void BeginRecordReach()
    {
        phase = Phase.RecordReach;
        explorationTimer = explorationDuration;
        currentMaxMetric = -9999f;
        bestSample = null;
    }

    private void UpdateRecordReach()
    {
        explorationTimer -= Time.deltaTime;

        Vector3 handLocal = ToReferenceLocal(hand.position);
        Vector3 tipLocal = ToReferenceLocal(swordTip.position);
        Vector3 headLocal = ToReferenceLocal(head.position);

        float currentMetric;
        if (currentUsesHead)
        {
            currentMetric = -headLocal.z;
        }
        else
        {
            currentMetric = tipLocal.magnitude;
        }

        bool isPlausible = currentUsesHead ? (currentMetric < 1.2f) : (currentMetric < 3.0f);

        if (isPlausible && (bestSample == null || currentMetric > currentMaxMetric))
        {
            currentMaxMetric = currentMetric;
            bestSample = new CalibrationSample
            {
                handLocal = handLocal,
                tipLocal = tipLocal,
                headLocal = headLocal,
                tSeconds = Time.time
            };
        }

        int secondsLeft = Mathf.CeilToInt(Mathf.Max(0f, explorationTimer));
        float displayPeak = Mathf.Max(0f, currentMaxMetric);
        SetText(string.Format("{0}\nTiempo restante: {1}s | Max: {2:0.00} m", currentInstruction, secondsLeft, displayPeak));

        if (explorationTimer <= 0f)
        {
            FinishRecordReach();
        }
    }

    private void FinishRecordReach()
    {
        if (bestSample == null)
        {
            bestSample = new CalibrationSample
            {
                handLocal = ToReferenceLocal(hand.position),
                tipLocal = ToReferenceLocal(swordTip.position),
                headLocal = ToReferenceLocal(head.position),
                tSeconds = Time.time
            };
            currentMaxMetric = currentUsesHead ? -bestSample.headLocal.z : bestSample.tipLocal.magnitude;
        }

        currentDir.repetitions.Add(bestSample);
        currentRep++;

        Debug.Log(string.Format("[Calibration] {0} — Max reach recorded: {1:0.000} m | tip: {2} hand: {3} head: {4}",
            currentDir.direction, currentMaxMetric,
            F(bestSample.tipLocal), F(bestSample.handLocal), F(bestSample.headLocal)));

        ShowTargetSphere(false, Vector3.zero);
        phase = Phase.RecordedPause;
        countdownTimer = recordedPauseSeconds;
        SetText(string.Format("{0}\nMax alcanzado: {1:0.00} m", recordedText, Mathf.Max(0f, currentMaxMetric)));
    }

    private void UpdateRecordedPause()
    {
        countdownTimer -= Time.deltaTime;
        if (countdownTimer <= 0f)
        {
            NextStep();
        }
    }

    // Advancing between directions
    private void StartStep(int index)
    {
        currentStepIndex = index;
        Step st = sequence[index];

        currentRep = 0;
        currentInstruction = st.text;
        currentAimLocal = st.aim;
        currentUsesHead = st.useHead;

        currentDir = new DirectionMeasurement();
        currentDir.direction = st.dir;
        currentDir.usedForPlacement = st.placement;
        profile.directions.Add(currentDir);

        ShowArrow(st.showArrow);
        ShowTargetSphere(st.showTargetSphere, GetTargetPositionForDirection(st.dir));
        BeginRepCountdown();
    }

    private void NextStep()
    {
        int next = currentStepIndex + 1;
        if (next >= sequence.Count) { Finish(); return; }
        StartStep(next);
    }

    private void Finish()
    {
        phase = Phase.Finished;
        ShowArrow(false);
        ShowTargetSphere(false, Vector3.zero);

        profile.ComputeMedians();
        CalibrationProfileStore.Save(profile);

        string summary = "[Calibration] COMPLETADO ✔  (sujeto " + profile.subjectId + ")\n";
        foreach (var d in profile.directions)
        {
            if (d.usedForPlacement)
                summary += string.Format("{0}: Alcance de la punta {1:0.000} m  |  mano {2:0.000} m  (placement)\n",
                    d.direction, d.tipReachMagnitude, d.handReachMagnitude);
            else
                summary += string.Format("{0}: Movimiento hacia atrás de la cabeza {1:0.000} m  (solo métrica)\n",
                    d.direction, -d.headReachMedianLocal.z);
        }
        summary += "Guardado en: " + CalibrationProfileStore.FullPath();
        Debug.Log(summary);

        SetText(finishedText);
        countdownTimer = finishedPauseSeconds;
    }

    private void UpdateFinished()
    {
        countdownTimer -= Time.deltaTime;
        if (countdownTimer <= 0f)
        {
            RestartCalibration();
        }
    }

    // Guard
    public void CaptureGuard()
    {
        profile.referenceHeadPosition = head.position;
        profile.referenceHandPosition = hand.position;
        profile.referenceTipPosition = swordTip.position;
        profile.guardHandDistance = Vector3.Distance(hand.position, head.position);

        Vector3 fwd = head.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 1e-6f) fwd = Vector3.forward;
        fwd.Normalize();
        profile.referenceHeadRotation = Quaternion.LookRotation(fwd, Vector3.up);

        guardCaptured = true;
        Debug.Log("[Calibration] Guard captured.");
    }

    public Vector3 ToReferenceLocal(Vector3 worldPoint)
    {
        if (!guardCaptured) return Vector3.zero;
        return Quaternion.Inverse(profile.referenceHeadRotation)
               * (worldPoint - profile.referenceHeadPosition);
    }

    // 3D arrow 
    private void BuildArrow()
    {
        arrowObj = new GameObject("CalibArrow");
        arrowObj.transform.SetParent(transform, false);

        MeshFilter mf = arrowObj.AddComponent<MeshFilter>();
        mf.mesh = BuildArrowMesh();

        MeshRenderer mr = arrowObj.AddComponent<MeshRenderer>();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        Material mat = arrowMaterial;
        if (mat == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Color");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            mat = new Material(sh);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", arrowColor);
            else mat.color = arrowColor;
        }
        mr.sharedMaterial = mat;

        arrowObj.SetActive(false);
    }

    private Mesh BuildArrowMesh()
    {
        float shaftLen = 0.20f, shaftR = 0.02f;
        float headLen = 0.13f, headR = 0.055f;
        int seg = 16;

        List<Vector3> v = new List<Vector3>();
        List<int> t = new List<int>();

        float z0 = 0f, z1 = shaftLen, r = shaftR;
        int b = v.Count;
        v.Add(new Vector3(-r, -r, z0)); v.Add(new Vector3(r, -r, z0));
        v.Add(new Vector3(r, r, z0)); v.Add(new Vector3(-r, r, z0));
        v.Add(new Vector3(-r, -r, z1)); v.Add(new Vector3(r, -r, z1));
        v.Add(new Vector3(r, r, z1)); v.Add(new Vector3(-r, r, z1));
        int[] box = { 0,2,1, 0,3,2,  4,5,6, 4,6,7,  0,1,5, 0,5,4,
                      2,3,7, 2,7,6,  1,2,6, 1,6,5,  3,0,4, 3,4,7 };
        foreach (int i in box) t.Add(b + i);

        float zb = shaftLen, za = shaftLen + headLen;
        int apex = v.Count; v.Add(new Vector3(0, 0, za));
        int baseC = v.Count; v.Add(new Vector3(0, 0, zb));
        int ring = v.Count;
        for (int i = 0; i < seg; i++)
        {
            float a = (float)i / seg * Mathf.PI * 2f;
            v.Add(new Vector3(Mathf.Cos(a) * headR, Mathf.Sin(a) * headR, zb));
        }
        for (int i = 0; i < seg; i++)
        {
            int cur = ring + i;
            int nxt = ring + (i + 1) % seg;
            t.Add(apex); t.Add(cur); t.Add(nxt);
            t.Add(baseC); t.Add(nxt); t.Add(cur);
        }

        Mesh m = new Mesh();
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private void ShowArrow(bool show)
    {
        if (arrowObj == null) return;
        arrowObj.SetActive(show);
        if (!show || !guardCaptured) return;

        Quaternion grot = profile.referenceHeadRotation;
        Vector3 gpos = profile.referenceHeadPosition;
        Vector3 aimWorld = grot * currentAimLocal.normalized;

        arrowObj.transform.position = gpos + grot * new Vector3(0f, -0.45f, arrowDistance);
        arrowObj.transform.rotation = Quaternion.LookRotation(aimWorld, Vector3.up);
        arrowObj.transform.localScale = Vector3.one * arrowScale;
    }

    private Vector3 GetTargetPositionForDirection(FencingDirection dir)
    {
        switch (dir)
        {
            case FencingDirection.ForwardCentral: return targetForwardCentral;
            case FencingDirection.HighInside:     return targetHighInside;
            case FencingDirection.HighOutside:    return targetHighOutside;
            case FencingDirection.LowInside:      return targetLowInside;
            case FencingDirection.LowOutside:     return targetLowOutside;
            default:                              return Vector3.zero;
        }
    }

    private void ShowTargetSphere(bool show, Vector3 targetPos)
    {
        if (targetSpherePrefab == null)
        {
            if (targetSphereInstance != null) targetSphereInstance.SetActive(false);
            return;
        }

        if (targetSphereInstance == null)
        {
            targetSphereInstance = Instantiate(targetSpherePrefab);
            targetSphereInstance.name = "CalibrationTargetSphere";
        }

        if (!show)
        {
            targetSphereInstance.SetActive(false);
            return;
        }

        Vector3 origin = guardCaptured ? profile.referenceHeadPosition : (head != null ? head.position : Vector3.zero);
        Quaternion rot = guardCaptured ? profile.referenceHeadRotation : (head != null ? Quaternion.Euler(0, head.eulerAngles.y, 0) : Quaternion.identity);
        Vector3 fwd = rot * Vector3.forward;
        Vector3 right = rot * Vector3.right;

        Vector3 worldPos = new Vector3(origin.x, 0f, origin.z) + right * targetPos.x + fwd * targetPos.z + Vector3.up * targetPos.y;
        targetSphereInstance.transform.position = worldPos;
        targetSphereInstance.SetActive(true);
    }

    void OnDestroy()
    {
        if (targetSphereInstance != null)
        {
            Destroy(targetSphereInstance);
        }
    }

    // Utility
    private void ResetHold()
    {
        holdTimer = 0f;
        holdAnchorW = currentUsesHead ? head.position : hand.position;
        sumHand = sumTip = sumHead = Vector3.zero;
        sampleCount = 0;
    }

    private void SetText(string t)
    {
        if (instructionsText == null) return;

        // During the whole calibration keep the active subject visible, so the
        // operator notices immediately if it was not changed between participants.
        if (showSubjectInText && phase != Phase.SubjectSelect)
            instructionsText.text = "[" + SubjectSession.SubjectId + "]   " + t;
        else
            instructionsText.text = t;
    }

    private bool ReferencesValid()
    {
        if (head == null || hand == null || swordTip == null)
        {
            Debug.LogError("[Calibration] Missing references: assign Head, Hand, Sword Tip in the Inspector.");
            return false;
        }
        if (instructionsText == null)
            Debug.LogWarning("[Calibration] InstructionsText not assigned (the flow works anyway).");
        return true;
    }

    private static string F(Vector3 v)
    {
        return string.Format("({0:0.000}, {1:0.000}, {2:0.000})", v.x, v.y, v.z);
    }

    void OnDrawGizmos()
    {
        if (!Application.isPlaying || !guardCaptured || profile == null) return;

        Gizmos.color = Color.cyan; Gizmos.DrawSphere(profile.referenceHeadPosition, 0.03f);
        Gizmos.color = Color.yellow; Gizmos.DrawSphere(profile.referenceHandPosition, 0.025f);
        Gizmos.color = Color.red; Gizmos.DrawSphere(profile.referenceTipPosition, 0.025f);
    }
}