using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System.Collections.Generic;

namespace FaceMorphAR.FaceDetection
{
    /// <summary>
    /// Main face detection and tracking system using AR Foundation
    /// Detects face, tracks landmarks, and provides data for morphing
    /// </summary>
    public class FaceTracker : MonoBehaviour
    {
        [Header("AR Components")]
        [SerializeField] private ARFaceManager arFaceManager;

        [Header("Debug Settings")]
        [SerializeField] private bool showDebugInfo = true;
        [SerializeField] private bool showLandmarks = false;

        // Events for other systems to subscribe to
        public System.Action<ARFace> OnFaceDetected;
        public System.Action OnFaceLost;
        public System.Action<Vector3[]> OnLandmarksUpdated;

        // Current tracked face
        private ARFace currentFace;
        private bool isFaceDetected = false;

        // Face data
        public Vector3[] FaceLandmarks { get; private set; }
        public bool IsFaceDetected => isFaceDetected;
        public ARFace CurrentFace => currentFace;

        // Gender detection result
        public enum Gender { Unknown, Male, Female }
        public Gender DetectedGender { get; private set; } = Gender.Unknown;

        void Start()
        {
            // Find AR Face Manager if not assigned
            if (arFaceManager == null)
            {
                arFaceManager = FindObjectOfType<ARFaceManager>();
                if (arFaceManager == null)
                {
                    Debug.LogError("❌ ARFaceManager not found! Add it to XR Origin.");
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
            // Handle newly detected faces
            if (args.added.Count > 0)
            {
                currentFace = args.added[0];
                isFaceDetected = true;

                if (showDebugInfo)
                {
                    Debug.Log("✅ Face detected!");
                }

                // Detect gender from face proportions
                DetectGender();

                // Notify subscribers
                OnFaceDetected?.Invoke(currentFace);
            }

            // Handle updated face tracking
            if (args.updated.Count > 0)
            {
                currentFace = args.updated[0];
                UpdateFaceLandmarks();
            }

            // Handle lost faces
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

            // Get face mesh vertices (468 landmark points from ARCore/ARKit)
            FaceLandmarks = currentFace.vertices.ToArray();

            if (showDebugInfo && Time.frameCount % 60 == 0) // Log every 60 frames
            {
                Debug.Log($"📍 Tracking {FaceLandmarks.Length} face landmarks");
            }

            // Notify subscribers with new landmark positions
            OnLandmarksUpdated?.Invoke(FaceLandmarks);
        }

        void DetectGender()
        {
            if (currentFace == null) return;

            // Simple gender detection based on face proportions
            // This is a basic heuristic - more advanced detection would use ML

            var vertices = currentFace.vertices;
            if (vertices.Length < 468) return; // Need full face mesh

            // Calculate face measurements
            // These indices are approximate for ARCore/ARKit face mesh
            Vector3 leftCheek = vertices[234];   // Left face outline
            Vector3 rightCheek = vertices[454];  // Right face outline
            Vector3 topHead = vertices[10];      // Top of head
            Vector3 chin = vertices[152];        // Bottom of chin
            Vector3 leftEye = vertices[33];      // Left eye
            Vector3 rightEye = vertices[263];    // Right eye

            // Measurements
            float jawWidth = Vector3.Distance(leftCheek, rightCheek);
            float faceHeight = Vector3.Distance(topHead, chin);
            float eyeDistance = Vector3.Distance(leftEye, rightEye);

            // Ratios for gender detection
            float jawToHeightRatio = jawWidth / faceHeight;
            float eyeToJawRatio = eyeDistance / jawWidth;

            // Classification thresholds (these are approximations)
            // Male faces typically have: wider jaw, larger jaw/height ratio
            // Female faces typically have: narrower jaw, smaller jaw/height ratio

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
                // Ambiguous - could refine with more features
                DetectedGender = Gender.Unknown;
            }

            if (showDebugInfo)
            {
                Debug.Log($"🔍 Gender detected: {DetectedGender} (Jaw/Height: {jawToHeightRatio:F3}, Eye/Jaw: {eyeToJawRatio:F3})");
            }
        }

        // Public methods for other scripts to use

        /// <summary>
        /// Get the current face mesh for rendering/morphing
        /// </summary>
        public Mesh GetFaceMesh()
        {
            if (currentFace == null) return null;

            MeshFilter meshFilter = currentFace.GetComponent<MeshFilter>();
            return meshFilter?.mesh;
        }

        /// <summary>
        /// Get face position in world space
        /// </summary>
        public Vector3 GetFacePosition()
        {
            return currentFace != null ? currentFace.transform.position : Vector3.zero;
        }

        /// <summary>
        /// Get face rotation in world space
        /// </summary>
        public Quaternion GetFaceRotation()
        {
            return currentFace != null ? currentFace.transform.rotation : Quaternion.identity;
        }

        /// <summary>
        /// Get face transform for parenting objects
        /// </summary>
        public Transform GetFaceTransform()
        {
            return currentFace?.transform;
        }

        /// <summary>
        /// Get specific landmark by index (0-467)
        /// Common indices: 1=nose, 33=left eye, 263=right eye, 13=mouth
        /// </summary>
        public Vector3 GetLandmark(int index)
        {
            if (FaceLandmarks == null || index < 0 || index >= FaceLandmarks.Length)
            {
                return Vector3.zero;
            }
            return FaceLandmarks[index];
        }

        // Debug visualization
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
} 