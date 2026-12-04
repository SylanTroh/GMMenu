using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class PlayerActionsPanel : GMMenuPart
    {
        [SerializeField] private Text status;
        [SerializeField] private string statusCategory = "PlayerRequest";
        private int _category;
        private float _nextStatusRefreshTime = -1f;
        void Start()
        {
            statusCategory = "PlayerRequest";
            if (!gmMenu.MessageSyncManager.TryGetCategoryIndex(statusCategory, out _category))
            {
                Debug.LogError($"[PlayerActionsPanel] No message category named {statusCategory}.");
                return;
            }

            SendCustomEventDelayedFrames(nameof(EnableNewMessageListener), 1);
        }
        public void EnableNewMessageListener()
        {
            gmMenu.MessageSyncManager.AddListener(this);
        }

        public void OnNewMessage() => SetStatus();
        public void OnMessageUpdate() => SetStatus();

        private void SetStatus()
        {
            status.text = BuildStatusText();
        }

        private string BuildStatusText()
        {
            MessageData message = gmMenu.MessageSyncManager.GetLocalMessageData();
            if (message == null) return "";
            int type = message.GetActiveEntryType(_category);
            if (type == MessageData.MESSAGE_NULL) return "";
            string statusText = gmMenu.MessageSyncManager.GetTypeStatusText(type);
            if (string.IsNullOrEmpty(statusText)) return "";
            if (!message.IsActiveEntryRead(_category)) return statusText + " Waiting for GM";

            float readAge = (float)Networking.CalculateServerDeltaTime(Networking.GetServerTimeInSeconds(), message.GetActiveEntryReadTime(_category));
            float remainingTime = gmMenu.MessageSyncManager.GetTypeStatusExpireAfterRead(type) - readAge;
            if (remainingTime <= 0f) return "";
            ScheduleStatusRefresh(remainingTime);
            return statusText + " GM Present";
        }

        private void ScheduleStatusRefresh(float delay)
        {
            float refreshTime = Time.time + delay;
            if (_nextStatusRefreshTime >= 0f && refreshTime >= _nextStatusRefreshTime) return;
            _nextStatusRefreshTime = refreshTime;
            SendCustomEventDelayedSeconds(nameof(_RefreshStatus), delay);
        }

        private const float STATUS_REFRESH_TOLERANCE = 0.1f;
        public void _RefreshStatus()
        {
            if (_nextStatusRefreshTime < 0f || Time.time + STATUS_REFRESH_TOLERANCE < _nextStatusRefreshTime) return;
            _nextStatusRefreshTime = -1f;
            SetStatus();
        }
    }
}
