using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System.Collections.Generic;

public class FaceTracker : MonoBehaviour
{
    [Header("AR Components")]
    [SerializeField] private ARFaceManager arFaceManager;

    [Header("Debug Settings")]
    [SerializeField] private bool showDebugInfo = true;
    [SerializeField] private bool showLandmarks = false;

    public System.Action<ARFace> OnFaceDetected;
    public System.Action OnFaceLost;
    public System.Action<Vector3[]> OnLandmarksUpdated;

    private ARFace currentFace;
    private bool isFaceDetected = false;

    public Vector3[] FaceLandmarks { get; private set; }
    public bool IsFaceDetected => isFaceDetected;
    public ARFace CurrentFace => currentFace;

    public enum Gender { Unknown, Male, Female }
    public Gender DetectedGender { get; private set; } = Gender.Unknown;

    void Start()
    {
        if (arFaceManager == null)
        {
            arFaceManager = FindObjectOfType<ARFaceManager>();
            if (arFaceManager == null)
            {
                Debug.LogError("❌ ARFaceManager not found!");
                return;
            }
        }

        Debug.Log("🎯 FaceTracker initialized");
    }

    void OnEnable()
    {
        if (arFaceManager != null)
        {
            arFaceManager.facesChanged += OnFacesChanged;
        }
    }

    void OnDisable()
    {
        if (arFaceManager != null)
        {
            arFaceManager.facesChanged -= OnFacesChanged;
        }
    }

    void OnFacesChanged(ARFacesChangedEventArgs args)
    {
        if (args.added.Count > 0)
        {
            currentFace = args.added[0];
            isFaceDetected = true;

            if (showDebugInfo)
            {
                Debug.Log("✅ Face detected!");
            }

            DetectGender();
            OnFaceDetected?.Invoke(currentFace);
        }

        if (args.updated.Count > 0)
        {
            currentFace = args.updated[0];
            UpdateFaceLandmarks();
        }

        if (args.removed.Count > 0)
        {
            currentFace = null;
            isFaceDetected = false;
            DetectedGender = Gender.Unknown;

            if (showDebugInfo)
            {
                Debug.Log("❌ Face lost!");
            }

            OnFaceLost?.Invoke();
        }
    }

    void UpdateFaceLandmarks()
    {
        if (currentFace == null) return;

        FaceLandmarks = currentFace.vertices.ToArray();

        if (showDebugInfo && Time.frameCount % 60 == 0)
        {
            Debug.Log($"📍 Tracking {FaceLandmarks.Length} landmarks");
        }

        OnLandmarksUpdated?.Invoke(FaceLandmarks);
    }

    void DetectGender()
    {
        if (currentFace == null) return;

        var vertices = currentFace.vertices;
        if (vertices.Length < 468) return;

        Vector3 leftCheek = vertices[234];
        Vector3 rightCheek = vertices[454];
        Vector3 topHead = vertices[10];
        Vector3 chin = vertices[152];
        Vector3 leftEye = vertices[33];
        Vector3 rightEye = vertices[263];

        float jawWidth = Vector3.Distance(leftCheek, rightCheek);
        float faceHeight = Vector3.Distance(topHead, chin);
        float eyeDistance = Vector3.Distance(leftEye, rightEye);

        float jawToHeightRatio = jawWidth / faceHeight;
        float eyeToJawRatio = eyeDistance / jawWidth;

        if (jawToHeightRatio > 0.72f && eyeToJawRatio < 0.48f)
        {
            DetectedGender = Gender.Male;
        }
        else if (jawToHeightRatio < 0.68f && eyeToJawRatio > 0.50f)
        {
            DetectedGender = Gender.Female;
        }
        else
        {
            DetectedGender = Gender.Unknown;
        }

        if (showDebugInfo)
        {
            Debug.Log($"🔍 Gender: {DetectedGender}");
        }
    }

    public Mesh GetFaceMesh()
    {
        if (currentFace == null) return null;
        MeshFilter meshFilter = currentFace.GetComponent<MeshFilter>();
        return meshFilter?.mesh;
    }

    public Vector3 GetFacePosition()
    {
        return currentFace != null ? currentFace.transform.position : Vector3.zero;
    }

    public Quaternion GetFaceRotation()
    {
        return currentFace != null ? currentFace.transform.rotation : Quaternion.identity;
    }

    public Transform GetFaceTransform()
    {
        return currentFace?.transform;
    }

    public Vector3 GetLandmark(int index)
    {
        if (FaceLandmarks == null || index < 0 || index >= FaceLandmarks.Length)
        {
            return Vector3.zero;
        }
        return FaceLandmarks[index];
    }

    void OnDrawGizmos()
    {
        if (!showLandmarks || FaceLandmarks == null || currentFace == null) return;

        Gizmos.color = Color.green;
        foreach (var landmark in FaceLandmarks)
        {
            Vector3 worldPos = currentFace.transform.TransformPoint(landmark);
            Gizmos.DrawSphere(worldPos, 0.002f);
        }
    }
}