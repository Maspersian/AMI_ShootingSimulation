using AMI.Sessions;
using AMI.Targets;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AMI.Players
{
    /// <summary>
    /// Turns the shooter's pistol arm toward the mouse aim point.
    /// Visual only: it never changes shot data, scoring or recording.
    /// </summary>
    public class ShooterAimController : MonoBehaviour
    {
        [SerializeField] private Transform armPivot;
        [SerializeField] private SessionManager session;
        [SerializeField] private CircleTarget target;
        [SerializeField] private Camera viewCamera;

        [Tooltip("Largest angle away from straight ahead, in degrees.")]
        [SerializeField, Range(10f, 89f)] private float maxAimAngle = 75f;

        [Tooltip("How quickly the arm follows the mouse. 0 = instantly, 18 = smooth.")]
        [SerializeField] private float followSpeed = 18f;

        [Tooltip("Distance used when the mouse ray does not reach the target plane.")]
        [SerializeField] private float fallbackAimDistance = 60f;

        private void Awake()
        {
            if (viewCamera == null) viewCamera = Camera.main;
        }

        // LateUpdate: runs after the other scripts have handled this frame's click.
        private void LateUpdate()
        {
            if (armPivot == null || viewCamera == null) return;

            Vector3 forward = transform.forward;
            Vector3 direction = forward;

            if (ShouldAim(out Vector3 mouse))
            {
                Ray ray = viewCamera.ScreenPointToRay(mouse);
                Vector3 aimPoint = (target != null && target.TryGetImpactPoint(ray, out Vector3 hit))
                    ? hit
                    : ray.GetPoint(fallbackAimDistance);

                direction = aimPoint - armPivot.position;
            }

            direction = ClampToCone(direction, forward, maxAimAngle);
            Quaternion desired = Quaternion.LookRotation(direction, Vector3.up);

            armPivot.rotation = followSpeed <= 0f
                ? desired
                : Quaternion.Slerp(armPivot.rotation, desired, 1f - Mathf.Exp(-followSpeed * Time.deltaTime));
        }

        private bool ShouldAim(out Vector3 mouse)
        {
            mouse = Input.mousePosition;

            if (session == null || !session.CanShoot || !Application.isFocused) return false;

            bool insideWindow = mouse.x >= 0f && mouse.y >= 0f && mouse.x <= Screen.width && mouse.y <= Screen.height;
            if (!insideWindow) return false;

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            return !overUi;
        }

        private static Vector3 ClampToCone(Vector3 direction, Vector3 forward, float maxAngle)
        {
            if (direction.sqrMagnitude < 0.0001f) return forward;

            direction.Normalize();
            float angle = Vector3.Angle(forward, direction);
            if (angle <= maxAngle) return direction;

            return Vector3.Slerp(forward, direction, maxAngle / angle);
        }
    }
}