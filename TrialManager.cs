using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
// Alias the XR types so they don’t collide with the new InputSystem
using XRInputDevice = UnityEngine.XR.InputDevice;
using XRInputDevices = UnityEngine.XR.InputDevices;
using XRCommonUsages = UnityEngine.XR.CommonUsages;

// Bring in the new Input System for keyboard
using UnityEngine.InputSystem;
using UnityEngine.XR;

public class TrialFlow : MonoBehaviour
{
    public enum Technique { Bailey, SIBM, DeadEye, Occularity, Control, SGD2, SIBM2 }
    public static Technique CurrentTechnique { get; private set; }

    public static GameObject CurrentTarget;

    [Header("Participant & Block Settings")]
    [Min(1)] public int participantNumber = 1;
    [Min(1)] public int trialsPerTechnique = 5;
    [Header("Rating Block Settings")]
    [Tooltip("How many rating trials to run per technique (after the main block)")]
    [Min(0)] public int ratingTrialsPerTechnique = 2;

    private bool _skipRequested = false;

    [Header("Latin-Square (auto)")]
    public int latinConditionIndex;
    private static readonly Technique[][] latinSquare = new Technique[][]
    {
        new [] { Technique.Bailey, Technique.SIBM,    Technique.DeadEye,   Technique.Occularity, Technique.Control, Technique.SGD2,  Technique.SIBM2 },
        new [] { Technique.SIBM,   Technique.DeadEye,  Technique.Occularity,Technique.Control,    Technique.SGD2,   Technique.SIBM2, Technique.Bailey   },
        new [] { Technique.DeadEye,Technique.Occularity,Technique.Control,   Technique.SGD2,      Technique.SIBM2,  Technique.Bailey, Technique.SIBM   },
        new [] { Technique.Occularity,Technique.Control, Technique.SGD2,      Technique.SIBM2,     Technique.Bailey, Technique.SIBM,   Technique.DeadEye },
        new [] { Technique.Control, Technique.SGD2,      Technique.SIBM2,     Technique.Bailey,     Technique.SIBM,   Technique.DeadEye,Technique.Occularity },
        new [] { Technique.SGD2,    Technique.SIBM2,    Technique.Bailey,    Technique.SIBM,       Technique.DeadEye,Technique.Occularity,Technique.Control   },
        new [] { Technique.SIBM2,   Technique.Bailey,    Technique.SIBM,      Technique.DeadEye,    Technique.Occularity,Technique.Control,  Technique.SGD2      },
        new [] { Technique.SIBM2,   Technique.SGD2,     Technique.Control,   Technique.Occularity, Technique.DeadEye, Technique.SIBM,    Technique.Bailey    },
        new [] { Technique.Bailey,   Technique.SIBM2,    Technique.SGD2,      Technique.Control,     Technique.Occularity, Technique.DeadEye,  Technique.SIBM      }, 
        new [] { Technique.SIBM,     Technique.Bailey,   Technique.SIBM2,     Technique.SGD2,        Technique.Control,     Technique.Occularity, Technique.DeadEye }, 
        new [] { Technique.DeadEye,  Technique.SIBM,     Technique.Bailey,    Technique.SIBM2,       Technique.SGD2,        Technique.Control,    Technique.Occularity }, 
        new [] { Technique.Occularity, Technique.DeadEye, Technique.SIBM,     Technique.Bailey,      Technique.SIBM2,       Technique.SGD2,       Technique.Control  }, 
        new [] { Technique.Control,  Technique.Occularity, Technique.DeadEye,  Technique.SIBM,        Technique.Bailey,      Technique.SIBM2,      Technique.SGD2     }, 
        new [] { Technique.SGD2,     Technique.Control,  Technique.Occularity, Technique.DeadEye,     Technique.SIBM,        Technique.Bailey,     Technique.SIBM2    }, 

    };

















    [Header("Expanded Trial Sequence")]
    public Technique[] techniqueSequence;
    public int numberOfTrials;

    [Serializable]
    public struct TechniqueKeyMap
    {
        public Technique technique;
        [Tooltip("0=Red,1=Yellow,2=Blue,3=Green,4=Magenta")] public int keyIndex;
    }
    [Header("Technique → Key Mapping")] public TechniqueKeyMap[] techniqueKeyMappings;

    [Header("Target Spawn Points per Technique")]
    public Transform[] key0Spawns, key1Spawns, key2Spawns, key3Spawns, key4Spawns;
    public Transform[] key5Spawns; // SGD2
    public Transform[] key6Spawns; // SIBM2
    [Header("Distractor Spawn Points")] public Transform[] distractorSpawns;

    [Header("Camera & UI")] public Camera targetCamera;
    public KeyTechniqueCycler cycler;
    public GameObject breakPanel;
    public Text instructionText;
    public Image instructionImage;
    public Text dotPromptText;
    public GameObject gazeDot;

    [Header("Placement Settings")] public LayerMask placementMask;
    public float surfaceOffset = 0.005f;
    private const float rayOriginOffset = 0.3f;
    private const float rayLength = 1.0f;

    [Tooltip("Sprite to show in the pilot instruction screen")] public Sprite pilotSprite;

    [Header("Gaze Interaction")] public GazeControlledDot gazeController;
    public Transform gazeSphere;
    public float gazeSphereX = 0.6f, gazeSphereZ = 2f;

    [Header("Key Icons & Names")] public Sprite[] keySprites;
    public string[] keyColorNames;

    [Header("Timing (s)")] public float gazeDuration = 3f;

    private int originalCullingMask;
    private CameraClearFlags originalClearFlags;
    private Color originalBG;

    private XRInputDevice _rightController;
    private Dictionary<Technique, Queue<Transform>> _spawnQueues;

    public static event Action OnBreakEnd;
    public static event Action OnTrialStarted;
    public static event Action OnTrialSkipped;

    private List<GameObject> _allOnions;

    void Awake()
    {
        latinConditionIndex = (participantNumber - 1) % latinSquare.Length;
        var row = latinSquare[latinConditionIndex];
        numberOfTrials = row.Length * trialsPerTechnique;
        techniqueSequence = new Technique[numberOfTrials];
        int idx = 0;
        _allOnions = GameObject.FindGameObjectsWithTag("Onion").ToList();
        foreach (var tech in row)
            for (int i = 0; i < trialsPerTechnique; i++)
                techniqueSequence[idx++] = tech;

        // Initialize per-technique spawn queues
        BuildSpawnQueues();

        if (targetCamera == null) targetCamera = Camera.main;
        originalCullingMask = targetCamera.cullingMask;
        originalClearFlags = targetCamera.clearFlags;
        originalBG = targetCamera.backgroundColor;
        ResetUI();

        if (gazeSphere && targetCamera)
        {
            gazeSphere.SetParent(targetCamera.transform, false);
            gazeSphere.localPosition = new Vector3(gazeSphereX, 0f, gazeSphereZ);
        }

        _rightController = XRInputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        if (!_rightController.isValid)
            XRInputDevices.deviceConnected += OnDeviceConnected;
    }
    private void BuildSpawnQueues()
    {
        _spawnQueues = new Dictionary<Technique, Queue<Transform>>();

        // 1) Map each Technique → its 5 Transforms
        var allSpawns = new Dictionary<Technique, Transform[]> {
            { Technique.DeadEye,     key0Spawns },
            { Technique.Occularity,       key1Spawns },
            { Technique.Bailey,    key2Spawns },
            { Technique.SIBM, key3Spawns },
            { Technique.Control,    key4Spawns },
            { Technique.SGD2,       key5Spawns },
            { Technique.SIBM2,      key6Spawns }
        };

        // 2) Shuffle & enqueue each one
        foreach (var kv in allSpawns)
        {
            var list = new List<Transform>(kv.Value ?? Array.Empty<Transform>());
            if (list.Count != trialsPerTechnique)
                Debug.LogWarning($"{kv.Key} has {list.Count} spawns; expected {trialsPerTechnique}.");

            // Fisher–Yates
            for (int i = 0; i < list.Count; i++)
            {
                int j = UnityEngine.Random.Range(i, list.Count);
                (list[i], list[j]) = (list[j], list[i]);
            }

            _spawnQueues[kv.Key] = new Queue<Transform>(list);
        }
    }
    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.sKey.wasPressedThisFrame)
        {
            _skipRequested = true;
            Debug.Log("[TrialFlow] Skip requested by operator");
        }
    }

    void OnDeviceConnected(XRInputDevice dev)
    {
        if ((dev.characteristics & UnityEngine.XR.InputDeviceCharacteristics.Right) != 0)
        {
            _rightController = dev;
            XRInputDevices.deviceConnected += OnDeviceConnected;
        }
    }

    void Start() => StartCoroutine(RunPilotThenTrials());

    private IEnumerator RunPilotThenTrials()
    {
        yield return PilotRoutine();
        yield return TrialRoutine();
        yield return RatingRoutine();
    }

    private void InitializeSpawnQueues()
    {
        _spawnQueues.Clear();
        var allSpawns = new Dictionary<Technique, Transform[]> {
            { Technique.Bailey,     key0Spawns },
            { Technique.SIBM,       key1Spawns },
            { Technique.DeadEye,    key2Spawns },
            { Technique.Occularity, key3Spawns },
            { Technique.Control,    key4Spawns },
            { Technique.SGD2,       key5Spawns },
            { Technique.SIBM2,      key6Spawns }
        };
        foreach (var kv in allSpawns)
        {
            var list = new List<Transform>(kv.Value ?? Array.Empty<Transform>());
            if (list.Count != trialsPerTechnique)
                Debug.LogWarning($"{kv.Key} has {list.Count} spawns; expected {trialsPerTechnique}.");
            for (int i = 0; i < list.Count; i++)
            {
                int j = UnityEngine.Random.Range(i, list.Count);
                (list[i], list[j]) = (list[j], list[i]);
            }
            _spawnQueues[kv.Key] = new Queue<Transform>(list);
        }
    }


    // Draw spawn-point gizmos in the editor
    private void OnDrawGizmos()
    {
#if UNITY_EDITOR
        DrawSpawnGizmos(key0Spawns, Color.red, "Key0");
        DrawSpawnGizmos(key1Spawns, Color.yellow, "Key1");
        DrawSpawnGizmos(key2Spawns, Color.green, "Key2");
        DrawSpawnGizmos(key3Spawns, Color.blue, "Key3");
        DrawSpawnGizmos(key4Spawns, Color.magenta, "Key4");
        DrawSpawnGizmos(distractorSpawns, Color.white, "Dist");
#endif
    }

#if UNITY_EDITOR
    private void DrawSpawnGizmos(Transform[] points, Color col, string label)
    {
        if (points == null) return;
        Gizmos.color = col;
        foreach (var t in points)
        {
            if (t == null) continue;
            Gizmos.DrawSphere(t.position, 0.05f);
            UnityEditor.Handles.color = col;
            UnityEditor.Handles.Label(t.position + Vector3.up * 0.05f, label);
        }
    }
#endif



    private IEnumerator PilotRoutine()
    {


        // 0) Prime physics & XR input just like in your TrialRoutine
        // 1) Instruction screen (identical to TrialRoutine’s first UI)
        SetUIState(showInstr: true, showImage: true, showDot: false);
        instructionText.text =
            "Find an onion\n\n" +
    "This is a practice trial, so take your time and look around.\n\n" +
    "Pull the Vive trigger to continue.\n" +
    "If you find an onion, pull the trigger again to confirm it.";
        instructionImage.sprite = pilotSprite;
        // camera → UI only
        int uiLayer = LayerMask.NameToLayer("UI");
        targetCamera.cullingMask = 1 << uiLayer;
        targetCamera.clearFlags = CameraClearFlags.SolidColor;
        targetCamera.backgroundColor = Color.black;

        // 2) Wait for first trigger pull
        yield return WaitForTriggerPress();

        // 3) Gaze phase (identical to TrialRoutine)
        SetUIState(showInstr: false, showImage: false, showDot: true);
        dotPromptText.text = $"Look at the dot for {gazeDuration:F1} s";
        yield return WaitForGaze();

        // 4) Exactly like TrialRoutine: hide UI & restore camera
        ResetUI();
        ResetCamera();

        // 5) Now the world is visible—user can search for the onion.
        //    Wait for that second trigger pull as “confirmation.”
        yield return WaitForTriggerPress();

        // 6) Cleanup UI/camera once more
        ResetUI();
        ResetCamera();

        // 7) Hand off into the real trials:
    }


    private IEnumerator RatingRoutine()
    {
        // 1) Reset your key‐spawn queues
        BuildSpawnQueues();

        // 2) Grab the 5‐technique order
        var row = latinSquare[latinConditionIndex];

        // 3) Loop over each technique
        foreach (var tech in row)
        {

            CurrentTechnique = tech;
            int keyIdx = Array.Find(techniqueKeyMappings, m => m.technique == tech).keyIndex;

            // 4) Repeat ratingTrialsPerTechnique times
            for (int rep = 0; rep < ratingTrialsPerTechnique; rep++)
            {

                CurrentTarget = cycler.keys[keyIdx];

                // A) Spawn & a physics step
                SpawnKeys(keyIdx);
                cycler.ClearTechnique();

                yield return new WaitForFixedUpdate();

                // B) Instruction UI (1st pull = start, 2nd pull later confirms)
                SetUIState(true, true, false);
                instructionText.text =
                    $"Find the Yellow Key\n\n" +
                    "Pull the trigger to continue.\n" +
                    "If you find the key, pull the trigger again to confirm it.";
                instructionImage.sprite = keySprites[keyIdx];
                // UI‐only camera
                {
                    int uiLayer = LayerMask.NameToLayer("UI");
                    targetCamera.cullingMask = 1 << uiLayer;
                    targetCamera.clearFlags = CameraClearFlags.SolidColor;
                    targetCamera.backgroundColor = Color.black;
                }
                yield return WaitForTriggerPress();

                // C) Gaze phase
                SetUIState(false, false, true);
                dotPromptText.text = $"Look at the dot for {gazeDuration:F1} s";
                yield return WaitForGaze();

                // D) Hide UI (we’ll let the world show)
                ResetUI();
                // restore original camera so you see the environment
                ResetCamera();
                // E) **Apply the technique** so the environment updates now
                cycler.ApplyTechnique(tech, keyIdx);
                OnTrialStarted?.Invoke();


                // F) **Confirmation pull** (participant now sees technique in action)
                yield return WaitForTriggerPress();
                OnBreakEnd?.Invoke();

            }
            SetUIState(true, false, false);
            instructionText.text =
    "How easy was it to find the key in the past 2 tries?\n\n" +
    "• Very Easy\n" +
    "• Easy\n" +
    "• Average\n" +
    "• Hard\n" +
    "• Very Hard\n\n" +
    "Speak your answer,\n" +
    "then pull the trigger to continue.";
            // UI‐only camera again
            {
                int uiLayer = LayerMask.NameToLayer("UI");
                targetCamera.cullingMask = 1 << uiLayer;
                targetCamera.clearFlags = CameraClearFlags.SolidColor;
                targetCamera.backgroundColor = Color.black;
            }
            yield return WaitForTriggerPress();

        }
        Debug.Log($"[TrialFlow] Completed {row.Length * ratingTrialsPerTechnique} rating trials (P{participantNumber}).");
        enabled = false;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
    Application.Quit();
#endif

        yield break;

    }


    private IEnumerator TrialRoutine()
    {
        for (int t = 0; t < numberOfTrials; t++)
        {
            _skipRequested = false;               // ← clear old skip

            var tech = techniqueSequence[t];
            CurrentTechnique = tech;
            int keyIdx = Array.Find(techniqueKeyMappings, m => m.technique == tech).keyIndex;
            CurrentTarget = cycler.keys[keyIdx];

            SpawnKeys(keyIdx);
            cycler.ClearTechnique();
            yield return new WaitForFixedUpdate();  // wait one physics step


            SetUIState(true, true, false);
            instructionText.text =
                $"Find the Yellow Key\n\n" +
                "Pull the Vive trigger to continue.\n" +
                "If you find the key, pull the trigger again to confirm it.";

            instructionImage.sprite = keySprites[keyIdx];
            targetCamera.cullingMask = 1 << LayerMask.NameToLayer("UI");
            targetCamera.clearFlags = CameraClearFlags.SolidColor;
            targetCamera.backgroundColor = Color.black;
            yield return WaitForTriggerPress();

            SetUIState(false, false, true);
            dotPromptText.text = $"Look at the dot for {gazeDuration:F1} s";
            yield return WaitForGaze();

            ResetUI();
            ResetCamera();

            cycler.ApplyTechnique(tech, keyIdx);
            OnTrialStarted?.Invoke();

            //   OnBreakEnd?.Invoke(); OnTrialStarted?.Invoke();

            yield return WaitForTriggerOrSkip();


            if (_skipRequested)
            {
                Debug.Log("[TrialFlow] Trial skipped.");
                OnTrialSkipped?.Invoke();
            }
            else
            {
                OnBreakEnd?.Invoke();
            }
            if (t == numberOfTrials - 1)
            {
                Debug.Log($"[TrialFlow] Completed {numberOfTrials} trials (P{participantNumber}).");
                enabled = false;

            }
        }
    }
    private IEnumerator WaitForTriggerOrSkip()
    {
        bool pressed;

        // first, wait for release (so we don't immediately re-detect)
        do
        {
            if (_skipRequested) yield break;
            XRInputDevices.GetDeviceAtXRNode(XRNode.RightHand)
                .TryGetFeatureValue(XRCommonUsages.triggerButton, out pressed);
            yield return null;
        } while (pressed);

        // now wait for press
        do
        {
            if (_skipRequested) yield break;
            XRInputDevices.GetDeviceAtXRNode(XRNode.RightHand)
                .TryGetFeatureValue(XRCommonUsages.triggerButton, out pressed);
            yield return null;
        } while (!pressed);

        // one more frame in case anything wants it
        yield return null;
    }

    private IEnumerator WaitForTriggerPress()
    {
        bool pressed;
        // first wait for it to be released
        do
        {
            _rightController.TryGetFeatureValue(XRCommonUsages.triggerButton, out pressed);
            yield return null;
        } while (pressed);

        // then wait for the press
        do
        {
            _rightController.TryGetFeatureValue(XRCommonUsages.triggerButton, out pressed);
            yield return null;
        } while (!pressed);

        yield return null;
    }

    private IEnumerator WaitForGaze()
    {
        bool gazed = false;
        Action onDone = () => gazed = true;
        gazeController.dwellTime = gazeDuration;
        gazeController.OnGazeComplete += onDone;
        while (!gazed) yield return null;
        gazeController.OnGazeComplete -= onDone;
    }

    private void SetUIState(bool showInstr, bool showImage, bool showDot)
    {
        breakPanel.SetActive(showInstr || showImage || showDot);
        instructionText.gameObject.SetActive(showInstr);
        instructionImage.gameObject.SetActive(showImage);
        dotPromptText.gameObject.SetActive(showDot);
        gazeDot.SetActive(showDot);
    }

    private void ResetUI()
    {
        breakPanel.SetActive(false);
        instructionText.gameObject.SetActive(false);
        instructionImage.gameObject.SetActive(false);
        dotPromptText.gameObject.SetActive(false);
        gazeDot.SetActive(false);
    }

    private void ResetCamera()
    {
        targetCamera.cullingMask = originalCullingMask;
        targetCamera.clearFlags = originalClearFlags;
        targetCamera.backgroundColor = originalBG;
    }
    // Insert this helper anywhere in your class:


    private void PlaceKeyFlatRobust(GameObject keyGo, Transform dest)
    {
        // RaycastAll downward to find every hit on placementMask
        Vector3 origin = dest.position + Vector3.up * rayOriginOffset;
        var hits = Physics.RaycastAll(origin, Vector3.down, rayLength, placementMask);
        if (hits.Length > 0)
        {
            // Pick the topmost hit (highest world-space Y)
            var topHit = hits.OrderByDescending(h => h.point.y).First();

            // Compute spawn position: bottom of the key on the surface + offset
            Vector3 spawnPos = topHit.point;
            if (keyGo.TryGetComponent<Collider>(out var col))
            {
                spawnPos.y += col.bounds.extents.y; // raise by half the key’s height
                spawnPos.y += surfaceOffset;        // plus a tiny lift
            }

            // Align the key flat: up = surface normal, forward ≈ dest.forward
            Vector3 forward = dest.rotation * Vector3.forward;
            Vector3 flatFwd = Vector3.ProjectOnPlane(forward, topHit.normal).normalized;
            Quaternion orient = Quaternion.LookRotation(flatFwd, topHit.normal);

            keyGo.transform.SetPositionAndRotation(spawnPos, orient);
        }
        else
        {
            // Fallback: flat to world-up if no valid surface found
            Vector3 p = dest.position + Vector3.up * surfaceOffset;
            Quaternion orient = Quaternion.LookRotation(dest.rotation * Vector3.forward, Vector3.up);
            keyGo.transform.SetPositionAndRotation(p, orient);
        }

        // Lock physics so nothing moves it afterward
        if (keyGo.TryGetComponent<Rigidbody>(out var rb))
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    private void SpawnKeys(int keyIdx)
    {
        int totalKeys = cycler.keys.Length;
        int distractorCount = totalKeys - 1;

        // Dequeue using the current technique
        Transform targetDest = _spawnQueues[CurrentTechnique].Dequeue();

        // Shuffle and pick distractor spots
        var allD = new List<Transform>(distractorSpawns);
        for (int i = 0; i < allD.Count; i++)
        {
            int j = UnityEngine.Random.Range(i, allD.Count);
            (allD[i], allD[j]) = (allD[j], allD[i]);
        }
        var usedDistractors = allD.GetRange(0, Mathf.Min(distractorCount, allD.Count));

        // Place every key flat
        int di = 0;
        foreach (var (keyGo, k) in cycler.keys.Select((go, i) => (go, i)))
        {
            Transform dest = (k == keyIdx) ? targetDest : usedDistractors[di++];
            PlaceKeyFlatRobust(keyGo, dest);
        }
    }




}