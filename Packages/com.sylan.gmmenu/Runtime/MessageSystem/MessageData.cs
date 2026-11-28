using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class MessageData : GMMenuPart
    {
        const float TIME_NULL = -1.0f;

        public const int MESSAGE_NULL = -1;

        private MessageSyncManager _messageSyncManager;

        [UdonSynced, FieldChangeCallback(nameof(message))]
        private int _message = MESSAGE_NULL;

        [UdonSynced] private int[] _messageTypes = new int[0];
        [UdonSynced] private int[] _messageIds = new int[0];
        [UdonSynced] private int[] _messageSentTimes = new int[0];
        [UdonSynced] private int   _nextId = 0;
        [UdonSynced] private int[] _readPlayers = new int[0];
        [UdonSynced] private int[] _readIds = new int[0];
        [UdonSynced] private int[] _readTimes = new int[0];

        public float timeReceived = TIME_NULL;
        public float timeRead = TIME_NULL;

        public bool isReadLocal = true;
        public bool isReadRemote = true;

        void Start()
        {
            _messageSyncManager = gmMenu.MessageSyncManager;
            _messageSyncManager.RegisterMessageData(Networking.GetOwner(gameObject), this);
        }

        public VRCPlayerApi Owner() => Networking.GetOwner(gameObject);

        public int message
        {
            set
            {
                Debug.Log("Set Message: " + value);
                _message = value;
                RequestSerialization();
                isReadLocal = false;
                isReadRemote = false;
                timeReceived = TIME_NULL;
                if (value == MESSAGE_NULL)
                {
                    timeRead = TIME_NULL;
                    _messageSyncManager.SendMessageUpdateEvent();
                    return;
                }
                timeReceived = Time.time;
                SendOnNewMessageEvent();
            }
            get => _message;
        }
        internal MessageType GetMessageType()
        {
            if (message == MESSAGE_NULL) return null;
            return _messageSyncManager.GetMessageType(_message);
        }
        internal bool IsNull() => _message == MESSAGE_NULL;

        public string PrintMessage()
        {
            var type = GetMessageType();
            if (type == null) return "Invalid Message.";
            return type.MessageText.Replace("{player}", Owner().displayName);
        }
        public bool IsRead()
        {
            return isReadLocal || isReadRemote;
        }
        public void SyncReadStatus(bool isRead)
        {
            isReadLocal = isRead;
            if (isReadRemote)
            {
                _messageSyncManager.SendMessageUpdateEvent();
                return;
            }
            if (isRead)
            {
                SendOnReadRemoteEvent();
                SetReadTime();
                _messageSyncManager.SendMessageUpdateEvent();
                SendOnMessageStaleEvent();
                return;
            }
            SendOnUndoReadRemoteEvent();
            ResetReadTime();
        }
        void SetReadTime()
        {
            if(timeRead == TIME_NULL) timeRead = Time.time;
        }
        void ResetReadTime()
        {
            timeRead = TIME_NULL;
        }
        //Events
        public void SendOnNewMessageEvent()
        {
            Debug.Log("[GMMenu]: OnNewMessage");
            _messageSyncManager.OnNewMessage(this);
        }
        public void SendOnReadRemoteEvent()
        {
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(OnReadRemote));
        }
        public void OnReadRemote()
        {
            if (!isReadLocal) isReadRemote = true;
            _messageSyncManager.SendMessageUpdateEvent();
            SetReadTime();
            SendOnMessageStaleEvent();
        }
        public void SendOnUndoReadRemoteEvent()
        {
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(OnUndoReadRemote));
        }
        public void OnUndoReadRemote()
        {
            isReadRemote = false;
            if (isReadLocal) SendOnReadRemoteEvent();
            _messageSyncManager.SendMessageUpdateEvent();
        }
        public void SendOnMessageStaleEvent()
        {
            if (!Networking.IsOwner(gameObject)) return;
            if (IsNull()) return;
            var staleTime = GetMessageType().ExpireAfterRead;
            if (staleTime <= 0f) return;
            //Add one to avoid floating point precision messing with comparison
            SendCustomEventDelayedSeconds(nameof(OnMessageStale), staleTime + 1.0f);
        }
        public void OnMessageStale()
        {
            if (!Networking.IsOwner(gameObject)) return;
            if (IsNull()) return;
            if (!IsRead()) return;
            var staleTime = GetMessageType().ExpireAfterRead;
            if (staleTime <= 0f) return;
            var timePassed = Time.time - timeRead;
            if (timePassed <= staleTime)
            {
                SendCustomEventDelayedSeconds(nameof(OnMessageStale), staleTime - timePassed + 1.0f);
                return;
            }
            message = MESSAGE_NULL;
        }
    }
}
