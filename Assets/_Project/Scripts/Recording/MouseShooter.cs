using AMI.Recording;
using AMI.Scoring;
using AMI.Sessions;
using AMI.Targets;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AMI.Shooting
{
    /// <summary>Turns a left mouse click into a recorded, scored shot, if the session allows it.</summary>
    public class MouseShooter : MonoBehaviour
    {
        [SerializeField] private SessionManager session;
        [SerializeField] private ShotRecorder recorder;
        [SerializeField] private CircleTarget target;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Transform muzzle;

        private void Awake()
        {
            if (viewCamera == null) viewCamera = Camera.main;
        }

        private void Update()
        {
            if (!Input.GetMouseButtonDown(0)) return;
            if (IsPointerOverUi()) return;

            TryFire(Input.mousePosition);
        }

        public bool TryFire(Vector2 screenPosition)
        {
            if (session == null || recorder == null || target == null || viewCamera == null || muzzle == null)
            {
                Debug.LogWarning("MouseShooter: a reference is missing in the Inspector.");
                return false;
            }

            if (!session.CanShoot) return false;

            Ray ray = viewCamera.ScreenPointToRay(screenPosition);
            if (!target.TryGetImpactPoint(ray, out Vector3 impactPoint)) return false;

            ScoreResult score = target.Evaluate(impactPoint);
            Vector3 local = target.transform.InverseTransformPoint(impactPoint);

            ShotRecord shot = new ShotRecord(
                session.SessionId,
                session.ShotsFired + 1,
                session.ElapsedSeconds,
                screenPosition,
                muzzle.position,
                impactPoint,
                new Vector2(local.x, local.y),
                score);

            // Record first, then count: if this is the 10th shot, the session ends only after it is stored.
            if (!recorder.TryRecord(shot)) return false;
            session.RegisterShot();

            Debug.Log($"Shot {shot.ShotOrder}: {shot.ZoneName} {shot.Points} pts at {shot.ElapsedSeconds:F2}s | " +
                      $"mouse {shot.MouseScreenPosition} | offset {shot.ImpactOffsetFromCenter} | total {recorder.TotalScore}");
            return true;
        }

        private static bool IsPointerOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}