using UdonSharp;
using UnityEngine;
using UnityEngine.Serialization;
using VRC.SDKBase;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class AlertListViewport : GMMenuPart
    {
        [FormerlySerializedAs("AlertTemplate")]
        [SerializeField] private GameObject alertTemplate;
        [FormerlySerializedAs("AlertListContent")]
        [SerializeField] private Transform alertListContent;

        private MessageSyncManager _messageSyncManager;
        private GMMenuToggle _menuToggle;

        private MessagePanel[] _panels = new MessagePanel[0];
 
        private void Start()
        {
            _menuToggle = gmMenu.GMMenuToggle;
            _messageSyncManager = gmMenu.MessageSyncManager;

            _menuToggle.AddListener(this);
            _messageSyncManager.AddListener(this);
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
            int count = _messageSyncManager.GetSortedMessageCount();
            for (int i = 0; i < count; i++)
            {
                if (i >= _panels.Length) InstantiateMessagePanel();
                _panels[i].DrawPanel(_messageSyncManager.GetMessageData(i), _messageSyncManager.GetMessageCategory(i));
            }
            for (int i = count; i < _panels.Length; i++)
            {
                _panels[i].gameObject.SetActive(false);
            }
        }
        public void UpdateViewportContinuous()
        {
            UpdateViewport();
            if(_menuToggle.MenuState()) SendCustomEventDelayedSeconds(nameof(UpdateViewportContinuous), 5.0f);
        }

        private void InstantiateMessagePanel()
        {
            var panel = Instantiate(alertTemplate, alertListContent).transform;
            Utils.ArrayUtils.Append(ref _panels, panel.GetComponent<MessagePanel>());
        }
    }
}
