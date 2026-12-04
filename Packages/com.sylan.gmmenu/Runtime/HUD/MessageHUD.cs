using UdonSharp;
using UnityEngine;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MessageHUD : GMMenuPart
    {
        private MessageSyncManager _messageSyncManager;
        private PlayerPermissions permissions;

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
        private void UpdateHUDGM() => ShowFirstUnreadIcon(false);
        private void UpdateHUDLocal() => ShowFirstUnreadIcon(true);

        private void ShowFirstUnreadIcon(bool isLocalOnly)
        {
            DisableHUD();
            MessageData localMessageData = _messageSyncManager.GetLocalMessageData();
            int count = _messageSyncManager.GetMessageCount();
            for (int i = 0; i < count; i++)
            {
                MessageData message = _messageSyncManager.GetMessageData(i);
                if (isLocalOnly && message != localMessageData) continue;
                int category = _messageSyncManager.GetMessageCategory(i);
                if (message.IsActiveEntryRead(category)) continue;
                if(ShowIcon(message.GetActiveEntryType(category))) return;
            }
        }

        private bool ShowIcon(int type)
        {
            string iconKey = _messageSyncManager.GetTypeIconKey(type);
            if (iconKey == "") return false;
            Transform icon = messageIcons.Find(iconKey);
            if (icon == null)
            {
                Debug.LogError($"[MessageHUD] No HUD icon named {iconKey} is configured.");
                return false;
            }
            hud.SetActive(true);
            icon.gameObject.SetActive(true);
            return true;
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
