using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class AlertListViewport : GMMenuPart
    {
        [SerializeField] GameObject AlertTemplate;
        [SerializeField] Transform AlertListContent;
        MessageSyncManager messageSyncManager;
        GMMenuToggle menuToggle;
        Teleporter teleporter;
        WatchCamera watchCamera;

        MessagePanel[] panels = new MessagePanel[0];
 
        private void Start()
        {
            menuToggle = gmMenu.GMMenuToggle;
            messageSyncManager = gmMenu.MessageSyncManager;
            teleporter = gmMenu.Teleporter;
            watchCamera = gmMenu.WatchCamera;

            menuToggle.AddListener(this);
            messageSyncManager.AddListener(this);
        }

        // Events
        public void OnMenuToggleOn()
        {
            UpdateViewportContinuous();
        }
        public void OnNewMessage()
        {
            UpdateViewport();
        }
        public void OnMessageUpdate()
        {
            UpdateViewport();
        }
        //UI Functions
        public void UpdateViewport()
        {
            //Todo: Port Hud Functions
            //MessageData[] messages = messageSyncManager.GetMessages();
            //ClearViewport();
            //ShowMessages(messages);
        }
        public void UpdateViewportContinuous()
        {
            UpdateViewport();
            if(menuToggle.MenuState()) SendCustomEventDelayedSeconds(nameof(UpdateViewportContinuous), 5.0f);
        }

        private void ClearViewport()
        {
            foreach (Transform a in AlertListContent)
            {
                Destroy(a.gameObject);
            }
        }

        private void ShowMessages(MessageData[] messages)
        {
            if (!Utilities.IsValid(messages)) return;
            int messageNum = 0;
            foreach (MessageData message in messages)
            {
                if (!Utilities.IsValid(message)) continue;
                if (!Utilities.IsValid(message.Owner())) continue;
                //if (message.owner.isLocal) continue;
                if (message.IsNull()) continue;
                if (messageNum >= panels.Length) InstansiateMessagePanel();
                panels[messageNum].DrawPanel(message);
                messageNum++;
            }
            for (int i = messageNum; i < panels.Length; i++)
            {
                panels[i].gameObject.SetActive(false);
            }
        }
        void InstansiateMessagePanel()
        {
            var panel = Instantiate(AlertTemplate, AlertListContent).transform;
            MessagePanel messagePanel = panel.GetComponent<MessagePanel>();
            messagePanel.teleporter = teleporter;
            messagePanel.messageSyncManager = messageSyncManager;
            messagePanel.watchCamera = watchCamera;
            Utils.ArrayUtils.Append(ref panels, messagePanel);
        }
    }
}
