using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MessageHUD : GMMenuPart
    {
        private MessageSyncManager _messageSyncManager;
        private PlayerPermissions permissions;

        public GameObject hudSilent;
        public GameObject hudRoll;
        public GameObject hudQuestion;
        public GameObject hudEmergency;
        public GameObject hudGMRadio;

        public GameObject hudNewMessage;
        int numberOfBlinks = 0;

        public GameObject hud;
        public Transform messageIcons;

        void Start()
        {
            permissions = gmMenu.PlayerPermissions;
            _messageSyncManager = gmMenu.MessageSyncManager;

            _messageSyncManager.AddListener(this);
            permissions.AddListener(this);
        }
        void UpdateHUDGM()
        {
            DisableHUD();
            MessageData firstUnreadMessage = _messageSyncManager.GetFirstUnreadMessage();
            if (firstUnreadMessage == null) return;
            ShowIcon(firstUnreadMessage);
        }
        void UpdateHUDLocal()
        {
            DisableHUD();
            var message = _messageSyncManager.GetLocalMessageData();
            if (message == null) return;
            if (message.IsRead()) return;
            ShowIcon(message);
        }

        private void ShowIcon(MessageData message)
        {
            if (message == null) return;
            var type = _messageSyncManager.GetMessageType(message.message);
            if (type == null) return;
            if(type.HudIcon ==  null) return;

            hud.SetActive(true);
            type.HudIcon.SetActive(true);
        }
        void UpdateHUD()
        {
            if(permissions.getPermissionLevel() == PlayerPermissions.PERMISSION_DEACTIVATED)
                DisableHUD();
            else if (permissions.getPermissionLevel() == PlayerPermissions.PERMISSION_GM)
                UpdateHUDGM();
            else
                UpdateHUDLocal();
        }
        void DisableHUD()
        {
            foreach (Transform t in messageIcons)
                t.gameObject.SetActive(false);
            hud.SetActive(false);
        }
        public void OnNewMessage()
        {
            UpdateHUD();
            if (permissions.getPermissionLevel() < 2) return;

            if (numberOfBlinks != 0)
            {
                numberOfBlinks = Mathf.Min(numberOfBlinks+3,4);
                return;
            }
            numberOfBlinks = 3;
            SendCustomEventDelayedSeconds(nameof(NewMessageOff), 2.0f);
            hudNewMessage.SetActive(true);

        }
        public void NewMessageOff()
        {
            numberOfBlinks--;
            if(numberOfBlinks == 0) hudNewMessage.SetActive(false);
            else SendCustomEventDelayedSeconds(nameof(NewMessageOff), 2.0f);
        }
        public void OnMessageUpdate()
        {
            UpdateHUD();
        }
        public void OnPermissionUpdate()
        {
            UpdateHUD();
        }
    }
}
