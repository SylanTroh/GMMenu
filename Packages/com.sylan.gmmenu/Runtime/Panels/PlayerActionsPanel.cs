using JetBrains.Annotations;
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class PlayerActionsPanel : GMMenuPart
    {
        [NotNull] private MessageSyncManager _messageSyncManager;
        [SerializeField, NotNull] private Text status;
        void Start()
        {
            _messageSyncManager = gmMenu.MessageSyncManager;

            SendCustomEventDelayedSeconds(nameof(EnableNewMessageListener), 0.0f);
        }
        public void EnableNewMessageListener()
        {
            _messageSyncManager.AddListener(this);
        }

        public void OnNewMessage()
        {
            SetStatus();
        }
        public void OnUpdateMessage()
        {
            SetStatus();
        }
        private void SetStatus()
        {
            status.text = BuildStatusText();
        }

        private string BuildStatusText()
        {
            var message = _messageSyncManager.GetLocalMessageData();
            if (message == null) return "";
            if (message.IsEmpty())  return "";
            var type = message.GetMessageType();
            if (type == null) return "";
            if (string.IsNullOrEmpty(type.StatusText)) return "";

            if (message.IsRead())
            {
                if (Time.time - message.timeRead > type.StatusExpireAfterRead) return "";
                return type.StatusText + " GM Present";
            }

            return type.StatusText + " Waiting for GM";
        }
    }
}
