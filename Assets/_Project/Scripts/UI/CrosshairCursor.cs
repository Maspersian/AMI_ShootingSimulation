using AMI.Sessions;
using AMI.Utilities;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AMI.UI
{
    /// <summary>Replaces the mouse cursor with a crosshair while the shooter can shoot.</summary>
    public class CrosshairCursor : MonoBehaviour
    {
        [SerializeField] private SessionManager session;
        [SerializeField] private float sizeInCanvasUnits = 64f;
        [SerializeField] private Color crosshairColor = Color.white;

        private Image crosshair;
        private RectTransform crosshairRect;
        private bool systemCursorHidden;

        private void Awake()
        {
            Canvas canvas = UiFactory.CreateCanvas("CrosshairCanvas");
            canvas.transform.SetParent(transform, false);
            canvas.sortingOrder = 100; // above the game interface

            GameObject go = new GameObject("Crosshair", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);

            crosshair = go.GetComponent<Image>();
            crosshair.sprite = CrosshairSprite.Get();
            crosshair.color = crosshairColor;
            crosshair.raycastTarget = false;

            crosshairRect = go.GetComponent<RectTransform>();
            crosshairRect.sizeDelta = new Vector2(sizeInCanvasUnits, sizeInCanvasUnits);
            crosshairRect.pivot = new Vector2(0.5f, 0.5f);

            crosshair.enabled = false;
        }

        private void Update()
        {
            bool show = session != null && session.CanShoot && Application.isFocused && IsMouseOverAimArea();

            crosshair.enabled = show;
            if (show) crosshairRect.position = Input.mousePosition;

            SetSystemCursorHidden(show);
        }

        private static bool IsMouseOverAimArea()
        {
            Vector3 mouse = Input.mousePosition;
            bool insideWindow = mouse.x >= 0f && mouse.y >= 0f && mouse.x <= Screen.width && mouse.y <= Screen.height;
            if (!insideWindow) return false;

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            return !overUi;
        }

        private void SetSystemCursorHidden(bool hidden)
        {
            if (systemCursorHidden == hidden) return;
            systemCursorHidden = hidden;
            Cursor.visible = !hidden;
        }

        private void OnDisable()
        {
            SetSystemCursorHidden(false);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) SetSystemCursorHidden(false);
        }
    }
}