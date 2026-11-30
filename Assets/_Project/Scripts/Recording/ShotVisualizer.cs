using AMI.Recording;
using AMI.Targets;
using UnityEngine;

namespace AMI.Shooting
{
    /// <summary>Draws a flat impact mark and a short-lived bullet trail for every recorded shot.</summary>
    public class ShotVisualizer : MonoBehaviour
    {
        [SerializeField] private ShotRecorder recorder;
        [SerializeField] private CircleTarget target;
        [SerializeField] private Material trailMaterial;
        [SerializeField] private Material markMaterial;
        [SerializeField] private float trailWidth = 0.03f;
        [SerializeField] private float markDiameter = 0.1f;
        [SerializeField] private float trailVisibleSeconds = 1.5f;
        [Tooltip("Moves marks slightly toward the camera so they sit in front of the rings.")]
        [SerializeField] private float markOffsetTowardCamera = 0.05f;

        private Transform markContainer;

        private void Awake()
        {
            markContainer = new GameObject("ShotMarks").transform;
        }

        private void OnEnable()
        {
            if (recorder == null) return;
            recorder.ShotRecorded += Show;
            recorder.Cleared += ClearMarks;
        }

        private void OnDisable()
        {
            if (recorder == null) return;
            recorder.ShotRecorded -= Show;
            recorder.Cleared -= ClearMarks;
        }

        private void Show(ShotRecord shot)
        {
            Vector3 markPosition = shot.ImpactPoint;
            Quaternion markRotation = Quaternion.Euler(90f, 0f, 0f);

            if (target != null)
            {
                markPosition -= target.Normal * markOffsetTowardCamera;
                markRotation = target.transform.rotation * markRotation;
            }

            CreateMark(shot.ShotOrder, markPosition, markRotation);
            CreateTrail(shot.TrajectoryStart, markPosition);
        }

        private void CreateMark(int order, Vector3 position, Quaternion rotation)
        {
            GameObject mark = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mark.name = $"Mark_{order:00}";
            Destroy(mark.GetComponent<Collider>());

            mark.transform.SetParent(markContainer, true);
            mark.transform.SetPositionAndRotation(position, rotation);
            mark.transform.localScale = new Vector3(markDiameter, 0.005f, markDiameter);

            Renderer markRenderer = mark.GetComponent<Renderer>();
            markRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (markMaterial != null) markRenderer.sharedMaterial = markMaterial;
        }

        private void CreateTrail(Vector3 start, Vector3 end)
        {
            GameObject trail = new GameObject("Trail");
            LineRenderer line = trail.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            line.startWidth = trailWidth;
            line.endWidth = trailWidth;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (trailMaterial != null) line.sharedMaterial = trailMaterial;

            Destroy(trail, trailVisibleSeconds);
        }

        private void ClearMarks()
        {
            if (markContainer == null) return;
            foreach (Transform child in markContainer)
            {
                Destroy(child.gameObject);
            }
        }
    }
}