using UdonSharp;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using VRC.SDKBase;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class AlertListViewport : GMMenuPart
    {
        private const float TIME_UPDATE_INTERVAL = 1f;

        [FormerlySerializedAs("AlertTemplate")]
        [SerializeField] private GameObject alertTemplate;
        [FormerlySerializedAs("AlertListContent")]
        [SerializeField] private Transform alertListContent;

        private MessageSyncManager _messageSyncManager;
        private GMMenuToggle _menuToggle;
        private ScrollRect _scrollRect;

        private MessagePanel[] _panels = new MessagePanel[0];
        private bool _needsUpdate;
        private bool _isTimeUpdateScheduled;
 
        private void Start()
        {
            _menuToggle = gmMenu.GMMenuToggle;
            _messageSyncManager = gmMenu.MessageSyncManager;
            _scrollRect = GetComponent<ScrollRect>();

            gmMenu.MenuTabManager.AddListener(this);
            _messageSyncManager.AddListener(this);
        }

        internal void ToggleViewportContent(bool isVisible)
        {
            alertListContent.gameObject.SetActive(isVisible);
            _scrollRect.verticalScrollbar.gameObject.SetActive(isVisible);
            if (!isVisible) return;
            _scrollRect.verticalNormalizedPosition = 1f;
            UpdateViewport();
        }

        private bool IsContentVisible() => alertListContent.gameObject.activeSelf;
        private bool IsVisible() => IsContentVisible() && _menuToggle.MenuState() && gmMenu.MenuTabManager.IsOpen(this);

        // Events
        public void OnMenuTabUpdate()
        {
            if (IsVisible()) UpdateViewport();
        }
        public void OnNewMessage() => ScheduleViewportUpdate();
        public void OnMessageUpdate() => ScheduleViewportUpdate();

        private void ScheduleViewportUpdate()
        {
            if (!IsVisible()) return;
            if (_needsUpdate) return;
            _needsUpdate = true;
            SendCustomEventDelayedFrames(nameof(_UpdateViewport), 1);
        }
        //UI Functions
        public void _UpdateViewport()
        {
            _needsUpdate = false;
            if (!IsVisible()) return;
            UpdateViewport();
        }

        private void UpdateViewport()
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
            ScheduleTimeSinceSentUpdate();
        }

        private void ScheduleTimeSinceSentUpdate()
        {
            if (_isTimeUpdateScheduled) return;
            _isTimeUpdateScheduled = true;
            SendCustomEventDelayedSeconds(nameof(_UpdateTimeSinceSent), TIME_UPDATE_INTERVAL);
        }

        public void _UpdateTimeSinceSent()
        {
            _isTimeUpdateScheduled = false;
            if (!IsVisible()) return;
            foreach (MessagePanel panel in _panels)
            {
                if (panel.gameObject.activeSelf) panel.UpdateTimeSinceSent();
            }
            ScheduleTimeSinceSentUpdate();
        }

        private void InstantiateMessagePanel()
        {
            var panel = Instantiate(alertTemplate, alertListContent).transform;
            Utils.ArrayUtils.Append(ref _panels, panel.GetComponent<MessagePanel>());
        }
    }
}
