using System;
using UnityEngine;
using UnityEngine.UI;

namespace AMI.UI
{
    /// <summary>Modal confirmation dialog. A full-screen blocker stops clicks reaching the scene while it is open.</summary>
    public class ConfirmDialog
    {
        private readonly GameObject root;
        private readonly Text messageText;
        private readonly Text confirmLabel;
        private Action onConfirm;
        private Action onCancel;

        public bool IsOpen => root.activeSelf;

        public ConfirmDialog(Transform canvasRoot)
        {
            RectTransform blocker = UiFactory.CreatePanel(canvasRoot, "DialogBlocker", new Color(0f, 0f, 0f, 0.65f), true);
            UiFactory.Stretch(blocker);
            root = blocker.gameObject;

            Vector2 center = new Vector2(0.5f, 0.5f);
            RectTransform box = UiFactory.CreatePanel(blocker, "DialogBox", new Color(0.12f, 0.14f, 0.2f, 1f), true);
            UiFactory.SetRect(box, center, center, Vector2.zero, new Vector2(900f, 380f));

            Text title = UiFactory.CreateText(box, "Title", "WARNING", 44, TextAnchor.MiddleCenter, new Color(1f, 0.7f, 0.2f));
            UiFactory.SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                              new Vector2(0f, -25f), new Vector2(860f, 60f));

            messageText = UiFactory.CreateText(box, "Message", string.Empty, 32, TextAnchor.MiddleCenter, Color.white);
            messageText.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiFactory.SetRect(messageText.rectTransform, center, center, new Vector2(0f, 25f), new Vector2(820f, 160f));

            Button confirm = UiFactory.CreateButton(box, "ConfirmButton", "CONFIRM", new Vector2(380f, 70f), () => Close(true));
            UiFactory.SetRect(confirm.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                              new Vector2(-200f, 35f), new Vector2(380f, 70f));
            confirmLabel = confirm.GetComponentInChildren<Text>();

            Button cancel = UiFactory.CreateButton(box, "CancelButton", "CANCEL", new Vector2(300f, 70f), () => Close(false));
            UiFactory.SetRect(cancel.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                              new Vector2(200f, 35f), new Vector2(300f, 70f));

            root.SetActive(false);
        }

        public void Show(string message, string confirmText, Action confirmAction, Action cancelAction)
        {
            messageText.text = message;
            confirmLabel.text = confirmText;
            onConfirm = confirmAction;
            onCancel = cancelAction;
            root.SetActive(true);
            root.transform.SetAsLastSibling();
        }

        private void Close(bool confirmed)
        {
            Action callback = confirmed ? onConfirm : onCancel;
            onConfirm = null;
            onCancel = null;
            root.SetActive(false);
            callback?.Invoke();
        }
    }
}