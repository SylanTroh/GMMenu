using UdonSharp;
using UnityEngine;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class MessageData : GMMenuPart
    {
        const float TIME_NULL = -1.0f;

        public const int MESSAGE_NULL = -1;

        private MessageSyncManager _messageSyncManager;
        private MessageLog _messageLog;

        [UdonSynced, FieldChangeCallback(nameof(message))]
        private int _message = MESSAGE_NULL;

        // The total number of messages stored per-player is ENTRY_RING_BUFFER + GetCategoryCount()
        private const int ENTRY_RING_BUFFER = 8;

        [UdonSynced] private int[] _entryTypes = new int[0];
        [UdonSynced] private int[] _entryIds = new int[0];
        [UdonSynced] private int[] _entrySentTimes = new int[0];
        [UdonSynced] private int   _nextId = 1;
        [UdonSynced] private int[] _clearedIds = new int[0];
        [UdonSynced] private int[] _readIds = new int[0];
        [UdonSynced] private int[] _readTimes = new int[0];

        // One entry per-category
        private int[] _latestEntryIndices = new int[0];
        private int _lastSeenId;

        private float _nextExpireCheckTime = -1f;

        public float timeReceived = TIME_NULL;
        public float timeRead = TIME_NULL;

        public bool isReadLocal = true;
        public bool isReadRemote = true;

        void Start()
        {
            _messageSyncManager = gmMenu.MessageSyncManager;
            _messageLog = gmMenu.MessageLog;
            _messageSyncManager.RegisterMessageData(Networking.GetOwner(gameObject), this);
            if (Networking.IsOwner(gameObject))
            {
                int categoryCount = _messageSyncManager.GetCategoryCount();
                _clearedIds = new int[categoryCount];
                _readIds = new int[categoryCount];
                _readTimes = new int[categoryCount];
            }
            UpdateLatestEntryIndices();
        }

        public VRCPlayerApi Owner() => Networking.GetOwner(gameObject);

        internal void Send(int type)
        {
            int category = _messageSyncManager.GetTypeCategory(type);
            if (_messageSyncManager.GetTypeIsToggleMessage(type) && GetActiveEntryType(category) == type)
            {
                ClearCategory(category);
                return;
            }
            if (_entryIds.Length >= _messageSyncManager.GetCategoryCount() + ENTRY_RING_BUFFER) RemoveInactiveEntry();
            Utils.ArrayUtils.Append(ref _entryTypes, type);
            Utils.ArrayUtils.Append(ref _entryIds, _nextId);
            Utils.ArrayUtils.Append(ref _entrySentTimes, Networking.GetServerTimeInMilliseconds());
            _nextId++;
            ProcessChanges();
            RequestSerialization();
            ClearExpiredMessages();
        }

        internal void ClearCategory(int category)
        {
            _clearedIds[category] = _nextId - 1;
            ProcessChanges();
            RequestSerialization();
        }

        internal void MarkRead(int id)
        {
            if (Networking.IsOwner(gameObject)) RequestMarkRead(id);
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(RequestMarkRead), id);
        }

        internal void MarkUnread(int id)
        {
            if (Networking.IsOwner(gameObject)) RequestMarkUnread(id);
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(RequestMarkUnread), id);
        }

        [NetworkCallable]
        public void RequestMarkRead(int id)
        {
            if (!Networking.IsOwner(gameObject)) return;
            int index = FindEntryIndex(id);
            if (index < 0) return;
            int category = GetEntryCategory(index);
            if (id <= _readIds[category]) return;
            _readIds[category] = id;
            _readTimes[category] = Networking.GetServerTimeInMilliseconds();
            ProcessChanges();
            RequestSerialization();
            ClearExpiredMessages();
        }

        [NetworkCallable]
        public void RequestMarkUnread(int id)
        {
            if (!Networking.IsOwner(gameObject)) return;
            int index = FindEntryIndex(id);
            if (index < 0) return;
            int category = GetEntryCategory(index);
            if (_readIds[category] != id) return;
            _readIds[category] = id - 1;
            _readTimes[category] = 0;
            ProcessChanges();
            RequestSerialization();
        }

        private int FindEntryIndex(int id)
        {
            for (int i = 0; i < _entryIds.Length; i++)
            {
                if (_entryIds[i] == id) return i;
            }
            return -1;
        }

        public override void OnDeserialization()
        {
            ProcessChanges();
        }

        private void ProcessChanges()
        {
            UpdateLatestEntryIndices();
            VRCPlayerApi owner = Owner();
            bool hasNewActiveEntry = false;
            for (int i = 0; i < _entryIds.Length; i++)
            {
                if (_entryIds[i] <= _lastSeenId) continue;
                _messageLog.AppendLogEntry(owner, _entryIds[i], _entryTypes[i], _entrySentTimes[i]);
                if (GetActiveEntryIndex(GetEntryCategory(i)) == i) hasNewActiveEntry = true;
                _lastSeenId = _entryIds[i];
            }
            if (hasNewActiveEntry) _messageSyncManager.SendNewMessageEvent();
            else _messageSyncManager.SendMessageUpdateEvent();
        }

        private void UpdateLatestEntryIndices()
        {
            _latestEntryIndices = new int[_messageSyncManager.GetCategoryCount()];
            for (int i = 0; i < _latestEntryIndices.Length; i++) _latestEntryIndices[i] = -1;
            for (int i = 0; i < _entryIds.Length; i++)
                SetLatestEntryIndex(GetEntryCategory(i), i);
        }

        private void SetLatestEntryIndex(int category, int index)
        {
            _latestEntryIndices[category] = index;
        }

        private int GetEntryCategory(int index)
        {
            return _messageSyncManager.GetTypeCategory(_entryTypes[index]);
        }

        private int GetActiveEntryIndex(int category)
        {
            int latestIndex = _latestEntryIndices[category];
            // If no entry or entry has already been cleared
            if (latestIndex < 0 || _entryIds[latestIndex] <= _clearedIds[category]) return -1;
            return latestIndex;
        }

        internal int GetActiveEntryType(int category)
        {
            int activeIndex = GetActiveEntryIndex(category);
            if (activeIndex < 0) return MESSAGE_NULL;
            return _entryTypes[activeIndex];
        }

        internal int GetActiveEntryId(int category) => _entryIds[GetActiveEntryIndex(category)];
        internal int GetActiveEntrySentTime(int category) => _entrySentTimes[GetActiveEntryIndex(category)];
        internal bool IsActiveEntryRead(int category) => GetActiveEntryId(category) <= _readIds[category];

        private void ClearExpiredMessages()
        {
            int currentTime = Networking.GetServerTimeInMilliseconds();
            bool foundExpiredMessage = false;
            float nextExpireDelay = float.MaxValue;
            for (int category = 0; category < _latestEntryIndices.Length; category++)
            {
                if (GetActiveEntryIndex(category) < 0) continue;
                float remainingTime = GetRemainingActiveTime(category, currentTime);
                if (remainingTime <= 0f)
                {
                    _clearedIds[category] = _nextId - 1;
                    foundExpiredMessage = true;
                    continue;
                }
                nextExpireDelay = Mathf.Min(nextExpireDelay, remainingTime);
            }
            if (foundExpiredMessage)
            {
                ProcessChanges();
                RequestSerialization();
            }
            if (nextExpireDelay < float.MaxValue) ScheduleExpireCheck(nextExpireDelay);
        }

        private float GetRemainingActiveTime(int category, int currentTime)
        {
            int type = GetActiveEntryType(category);
            float remainingTime = float.MaxValue;

            float expireAfterSent = _messageSyncManager.GetTypeExpireAfterSent(type);
            if (expireAfterSent > 0f)
            {
                float sentAge = (currentTime - GetActiveEntrySentTime(category)) / 1000f;
                remainingTime = Mathf.Min(remainingTime, expireAfterSent - sentAge);
            }

            float expireAfterRead = _messageSyncManager.GetTypeExpireAfterRead(type);
            if (expireAfterRead > 0f && IsActiveEntryRead(category))
            {
                float readAge = (currentTime - _readTimes[category]) / 1000f;
                remainingTime = Mathf.Min(remainingTime, expireAfterRead - readAge);
            }
            return remainingTime;
        }

        private void ScheduleExpireCheck(float delay)
        {
            float checkTime = Time.time + delay;
            if (_nextExpireCheckTime >= 0f && checkTime >= _nextExpireCheckTime) return;
            _nextExpireCheckTime = checkTime;
            SendCustomEventDelayedSeconds(nameof(_CheckExpired), delay);
        }

        private const float EXPIRE_CHECK_TOLERANCE = 0.1f;
        public void _CheckExpired()
        {
            if (_nextExpireCheckTime < 0f || Time.time + EXPIRE_CHECK_TOLERANCE < _nextExpireCheckTime) return;
            _nextExpireCheckTime = -1f;
            ClearExpiredMessages();
        }

        private void RemoveInactiveEntry()
        {
            for (int i = 0; i < _entryIds.Length; i++)
            {
                if (GetActiveEntryIndex(GetEntryCategory(i)) == i) continue;
                RemoveEntry(i);
                return;
            }
            Debug.LogError($"[MessageData] No inactive entry available to remove.");
        }

        private void RemoveEntry(int index)
        {
            Utils.ArrayUtils.RemoveAt(ref _entryTypes, index);
            Utils.ArrayUtils.RemoveAt(ref _entryIds, index);
            Utils.ArrayUtils.RemoveAt(ref _entrySentTimes, index);
        }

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
