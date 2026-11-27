
using System.Threading;
using JetBrains.Annotations;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;
using UnityEngine.UI;
using VRC.Udon.Serialization.OdinSerializer.Utilities;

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
        public void SetMessageEmergency()
        {
            if(_messageSyncManager.GetLocalMessageValue() == MessageData.MESSAGE_URGENT)
                _messageSyncManager.SetMessage(Networking.LocalPlayer, MessageData.MESSAGE_NULL);
            else
                _messageSyncManager.SetMessage(Networking.LocalPlayer, MessageData.MESSAGE_URGENT);
            SetStatus();
        }
        public void SetMessageRoll()
        {
            if (_messageSyncManager.GetLocalMessageValue() == MessageData.MESSAGE_ROLL)
                _messageSyncManager.SetMessage(Networking.LocalPlayer, MessageData.MESSAGE_NULL);
            else
                _messageSyncManager.SetMessage(Networking.LocalPlayer, MessageData.MESSAGE_ROLL);
            SetStatus();
        }
        public void SetMessageQuestion()
        {
            if (_messageSyncManager.GetLocalMessageValue() == MessageData.MESSAGE_QUESTION)
                _messageSyncManager.SetMessage(Networking.LocalPlayer, MessageData.MESSAGE_NULL);
            else
                _messageSyncManager.SetMessage(Networking.LocalPlayer, MessageData.MESSAGE_QUESTION);
            SetStatus();
        }
        public void SetMessageSilent()
        {
            if (_messageSyncManager.GetLocalMessageValue() == MessageData.MESSAGE_SILENT)
                _messageSyncManager.SetMessage(Networking.LocalPlayer, MessageData.MESSAGE_NULL);
            else
                _messageSyncManager.SetMessage(Networking.LocalPlayer, MessageData.MESSAGE_SILENT);
            SetStatus();
        }
        public void SetMessageGMRadio()
        {
            if (_messageSyncManager.GetLocalMessageValue() == MessageData.MESSAGE_GMRADIO)
                _messageSyncManager.SetMessage(Networking.LocalPlayer, MessageData.MESSAGE_NULL);
            else
                _messageSyncManager.SetMessage(Networking.LocalPlayer, MessageData.MESSAGE_GMRADIO);
            SetStatus();
        }
        public void OnMessageUpdate()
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
            if (message.message == MessageData.MESSAGE_NULL)  return "";
            var type = _messageSyncManager.GetMessageType(message.message);
            if (type == null) return "";
            if (string.IsNullOrEmpty(status.text)) return "";

            if (message.IsRead())
            {
                if (Time.time - message.timeRead > type.StatusExpireAfterRead) return "";
                return type.StatusText + " GM Present";
            }

            return type.StatusText + " Waiting for GM";
        }
    }
}
