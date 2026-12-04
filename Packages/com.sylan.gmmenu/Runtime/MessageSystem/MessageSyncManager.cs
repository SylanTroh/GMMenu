using System;
using UdonSharp;
using UnityEngine;
using UnityEngine.Serialization;
using VRC.SDK3.Data;
using VRC.SDKBase;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MessageSyncManager : GMMenuPart
    {
        [SerializeField] private Transform messageTypesRoot;
        private MessageData _localMessageData = null;
        private MessageData[] _messageData = new MessageData[0];
        private int[] _messageCategories = new int[0];

        private readonly DataDictionary _playerObjectCache = new DataDictionary();

        // Message Type Arrays
        private int[] _typeCategory = new int[0];
        private bool[] _typeIsToggleMessage = new bool[0];
        private int[] _typePriority = new int[0];
        private float[] _typeExpireAfterRead = new float[0];
        private float[] _typeExpireAfterSent = new float[0];
        private float[] _typeStatusExpireAfterRead = new float[0];
        private string[] _typeMessageText = new string[0];
        private string[] _typeStatusText = new string[0];
        private string[] _typeIconKey = new string[0];
        // Message Category Arrays
        private string[] _categoryNames = new string[0];
        private bool _typesRegistered;

        // Listeners
        private UdonSharpBehaviour[] _messageUpdateEventListeners = new UdonSharpBehaviour[0];

        private UdonSharpBehaviour[] _messageListeners = new UdonSharpBehaviour[0];
        private string[] _messageListenerEventNames = new string[0];
        private int[] _messageListenerTypes = new int[0];
        private int[] _messageListenerCategories = new int[0];

        private double _localJoinTime;
        private bool _hasLocalJoinTime;

        private bool _isForwardingMessage;
        private VRCPlayerApi _receivedMessageSender;
        private double _receivedMessageSentTime;
        private int _receivedMessageType = MessageData.MESSAGE_NULL;

        void Start()
        {
            EnsureRegistered();
            _localJoinTime = Networking.GetServerTimeInSeconds();
            _hasLocalJoinTime = true;
        }

        ///////////////////////////////////////
        /// Message Types
        ///////////////////////////////////////

        private void EnsureRegistered()
        {
            if (_typesRegistered) return;
            _typesRegistered = true;
            RegisterMessageTypes();
        }

        private void RegisterMessageTypes()
        {
            MessageType[] messageTypes = messageTypesRoot.GetComponentsInChildren<MessageType>(true);
            foreach (MessageType type in messageTypes)
            {
                type.SetTypeIndex(RegisterMessageType(
                    type.Category(),
                    type.IsToggleMessage(),
                    type.Priority(),
                    type.ExpireAfterRead(),
                    type.ExpireAfterSent(),
                    type.StatusExpireAfterRead(),
                    type.MessageText(),
                    type.StatusText(),
                    type.HudIcon() != null ? type.HudIcon().name : ""));
            }
        }

        private int RegisterMessageType(string category, bool isToggleMessage, int priority,
            float expireAfterRead, float expireAfterSent, float statusExpireAfterRead,
            string messageText, string statusText, string iconKey)
        {
            Utils.ArrayUtils.Append(ref _typeCategory, RegisterCategory(category));
            Utils.ArrayUtils.Append(ref _typeIsToggleMessage, isToggleMessage);
            Utils.ArrayUtils.Append(ref _typePriority, priority);
            Utils.ArrayUtils.Append(ref _typeExpireAfterRead, expireAfterRead);
            Utils.ArrayUtils.Append(ref _typeExpireAfterSent, expireAfterSent);
            Utils.ArrayUtils.Append(ref _typeStatusExpireAfterRead, statusExpireAfterRead);
            Utils.ArrayUtils.Append(ref _typeMessageText, messageText);
            Utils.ArrayUtils.Append(ref _typeStatusText, statusText);
            Utils.ArrayUtils.Append(ref _typeIconKey, iconKey);
            return _typeCategory.Length - 1;
        }

        private int RegisterCategory(string categoryName)
        {
            if (!string.IsNullOrEmpty(categoryName))
            {
                for (int i = 0; i < _categoryNames.Length; i++)
                {
                    if (_categoryNames[i] == categoryName) return i;
                }
            }
            Utils.ArrayUtils.Append(ref _categoryNames, categoryName);
            return _categoryNames.Length - 1;
        }

        internal int GetTypeCount() => _typeCategory.Length;
        internal int GetCategoryCount()
        {
            // In case MessageData calls start first
            EnsureRegistered();
            return _categoryNames.Length;
        }
        internal bool TryGetCategoryIndex(string categoryName, out int category)
        {
            EnsureRegistered();
            for (category = 0; category < _categoryNames.Length; category++)
            {
                if (_categoryNames[category] == categoryName) return true;
            }
            category = -1;
            return false;
        }
        internal bool TryGetTypeIndex(MessageType type, out int typeIndex)
        {
            EnsureRegistered();
            typeIndex = type.GetTypeIndex();
            return typeIndex >= 0 && typeIndex < GetTypeCount();
        }
        internal int GetTypeCategory(int type) => _typeCategory[type];
        internal bool GetTypeIsToggleMessage(int type) => _typeIsToggleMessage[type];
        internal int GetTypePriority(int type) => _typePriority[type];
        internal float GetTypeExpireAfterRead(int type) => _typeExpireAfterRead[type];
        internal float GetTypeExpireAfterSent(int type) => _typeExpireAfterSent[type];
        internal float GetTypeStatusExpireAfterRead(int type) => _typeStatusExpireAfterRead[type];
        internal string GetTypeMessageText(int type) => _typeMessageText[type];
        internal string GetTypeStatusText(int type) => _typeStatusText[type];
        internal string GetTypeIconKey(int type) => _typeIconKey[type];

        public string PrintMessage(int type, string playerName)
            => GetTypeMessageText(type).Replace("{player}", playerName);

        private bool IsValidType(int type)
        {
            if (type >= 0 && type < GetTypeCount()) return true;
            Debug.LogError($"[MessageSyncManager] Invalid message type {type}.");
            return false;
        }

        ///////////////////////////////////////
        /// Player Message Data
        ///////////////////////////////////////

        public void RegisterMessageData(VRCPlayerApi player, MessageData messageData)
        {
            if(player == Networking.LocalPlayer) _localMessageData = messageData;
            Utils.PlayerObjectCache.RegisterPlayerObject(_playerObjectCache,player,messageData);
        }
        public override void OnPlayerLeft(VRCPlayerApi player)
        {
            Utils.PlayerObjectCache.DeregisterPlayerObject(_playerObjectCache,player);
            SendMessageUpdateEvent();
        }

        //Set or Get the contents of a message
        public MessageData GetMessageData(VRCPlayerApi player)
        {
            if (Utils.PlayerObjectCache.GetPlayerObject(_playerObjectCache, player, out MessageData messageData))
            {
                return messageData;
            }
            return null;
        }
        public MessageData GetLocalMessageData() => _localMessageData;

        [Obsolete("Use GetMessageData() instead")]
        public MessageData GetMessageByOwner(VRCPlayerApi player) => GetMessageData(player);
        [Obsolete("Use GetLocalMessageData() instead")]
        public MessageData GetLocalMessage() => GetLocalMessageData();

        ///////////////////////////////////////
        /// Sending
        ///////////////////////////////////////

        public void SendLocalMessage(int type)
        {
            if (_localMessageData == null) return;
            if (!IsValidType(type)) return;
            _localMessageData.Send(type);
        }
        public void ClearLocalMessage(int type)
        {
            if (_localMessageData == null) return;
            if (!IsValidType(type)) return;
            _localMessageData.ClearCategory(GetTypeCategory(type));
        }

        ///////////////////////////////////////
        /// Message Sorting
        ///////////////////////////////////////

        internal int GetMessageCount() => _messageCategories.Length;
        internal MessageData GetMessageData(int index) => _messageData[index];
        internal int GetMessageCategory(int index) => _messageCategories[index];

        private double GetMessageSortKey(MessageData message, int category, double currentTime)
        {
            int type = message.GetActiveEntryType(category);
            double isRead = message.IsActiveEntryRead(category) ? 1e10 : 0.0;
            double age = Networking.CalculateServerDeltaTime(currentTime, message.GetActiveEntrySentTime(category));

            int priority = Mathf.Clamp(GetTypePriority(type), 0, 1000);
            return priority * 1e12 + isRead - age;
        }

        private void SortMessages()
        {
            int categoryCount = GetCategoryCount();
            var count = _playerObjectCache.Count * categoryCount;
            double[] keys = new double[count];
            int[] sortOrder = new int[count];
            MessageData[] messages = new MessageData[count];
            int[] categories = new int[count];
            double currentTime = Networking.GetServerTimeInSeconds();

            count = 0;
            var messageList = _playerObjectCache.GetValues();
            for (int i = 0; i < messageList.Count; i++)
            {
                var message = (MessageData)messageList[i].Reference;
                for (int category = 0; category < categoryCount; category++)
                {
                    if (message.GetActiveEntryType(category) == MessageData.MESSAGE_NULL) continue;
                    keys[count] = GetMessageSortKey(message, category, currentTime);
                    sortOrder[count] = count;
                    messages[count] = message;
                    categories[count] = category;
                    count++;
                }
            }
            _messageData = new MessageData[count];
            _messageCategories = new int[count];
            // These casts are required for the Udon compiler to choose the right (exposed) method
            Array.Sort((Array)keys, (Array)sortOrder, 0, count);
            for (int i = 0; i < count; i++)
            {
                _messageData[i] = messages[sortOrder[i]];
                _messageCategories[i] = categories[sortOrder[i]];
            }
        }

        ///////////////////////////////////////
        /// Message Update Events
        ///////////////////////////////////////

        public void SendNewMessageEvent()
        {
            SortMessages();
            Utils.Events.SendEvent("OnNewMessage", _messageUpdateEventListeners);
        }
        public void SendMessageUpdateEvent()
        {
            SortMessages();
            Utils.Events.SendEvent("OnMessageUpdate", _messageUpdateEventListeners);
        }
        public void AddListener(UdonSharpBehaviour b)
        {
            Utils.ArrayUtils.Append(ref _messageUpdateEventListeners, b);
        }

        ///////////////////////////////////////
        /// Message Listeners
        ///////////////////////////////////////

        private const int LISTEN_TO_ANY = -1;

        public void AddMessageTypeListener(MessageType type, UdonSharpBehaviour listener, string eventName)
        {
            if (type == null || !TryGetTypeIndex(type, out int typeIndex))
            {
                Debug.LogError($"[MessageSyncManager] Cannot add a message listener for an unregistered MessageType: {type}.");
                return;
            }
            RegisterMessageListener(typeIndex, LISTEN_TO_ANY, listener, eventName);
        }

        public void AddMessageCategoryListener(string categoryName, UdonSharpBehaviour listener, string eventName)
        {
            if (!TryGetCategoryIndex(categoryName, out int category))
            {
                Debug.LogError($"[MessageSyncManager]  Cannot add a message listener for an unregistered message category: {categoryName}.");
                return;
            }
            RegisterMessageListener(LISTEN_TO_ANY, category, listener, eventName);
        }

        public void AddMessageListener(UdonSharpBehaviour listener, string eventName)
            => RegisterMessageListener(LISTEN_TO_ANY, LISTEN_TO_ANY, listener, eventName);

        private void RegisterMessageListener(int type, int category, UdonSharpBehaviour listener, string eventName)
        {
            if (listener == null)
            {
                Debug.LogError("[MessageSyncManager] Tried to add message listener to a null behaviour.");
                return;
            }
            if (string.IsNullOrEmpty(eventName))
            {
                Debug.LogError("[MessageSyncManager] Tried to add message listener without an event name.");
                return;
            }
            Utils.ArrayUtils.Append(ref _messageListeners, listener);
            Utils.ArrayUtils.Append(ref _messageListenerEventNames, eventName);
            Utils.ArrayUtils.Append(ref _messageListenerTypes, type);
            Utils.ArrayUtils.Append(ref _messageListenerCategories, category);
        }

        public VRCPlayerApi GetReceivedMessageSender() => IsForwardingMessageEvent() ? _receivedMessageSender : null;
        public double GetReceivedMessageSentTime() => IsForwardingMessageEvent() ? _receivedMessageSentTime : 0;
        public int GetReceivedMessageType() => IsForwardingMessageEvent() ? _receivedMessageType : MessageData.MESSAGE_NULL;
        public bool IsReceivedMessageOfType(MessageType type) => GetReceivedMessageType() == type.GetTypeIndex();

        private bool IsForwardingMessageEvent()
        {
            if (_isForwardingMessage) return true;
            Debug.LogError("[MessageSyncManager] Tried to get received message outside of message forwarding loop.");
            return false;
        }

        internal void ForwardMessageToListeners(VRCPlayerApi sender, int type, double sentTime)
        {
            if (!_hasLocalJoinTime) return;
            if (Networking.CalculateServerDeltaTime(sentTime, _localJoinTime) < 0) return;

            int category = GetTypeCategory(type);
            _isForwardingMessage = true;
            _receivedMessageSender = sender;
            _receivedMessageSentTime = sentTime;
            _receivedMessageType = type;
            for (int i = 0; i < _messageListeners.Length; i++)
            {
                if (!CheckIfListening(i, type, category)) continue;
                _messageListeners[i].SendCustomEvent(_messageListenerEventNames[i]);
            }
            _receivedMessageSender = null;
            _receivedMessageSentTime = 0;
            _receivedMessageType = MessageData.MESSAGE_NULL;
            _isForwardingMessage = false;
        }

        private bool CheckIfListening(int listener, int type, int category)
        {
            int listenerType = _messageListenerTypes[listener];
            int listenerCategory = _messageListenerCategories[listener];
            return (listenerType == LISTEN_TO_ANY || listenerType == type)
                && (listenerCategory == LISTEN_TO_ANY || listenerCategory == category);
        }

        // Quicksort is no longer necessary ;_;
        // [RecursiveMethod]
        // private void QuickSortMessages(MessageData[] arr,int start, int end)
        // {
        //     if (!Utilities.IsValid(arr)) return;
        //
        //     int i = 0;
        //     if (start < end)
        //     {
        //         i = PartitionMessages(arr,start, end);
        //
        //         QuickSortMessages(arr, start, i - 1);
        //         QuickSortMessages(arr, i + 1, end);
        //     }
        // }
        // private int PartitionMessages(MessageData[] arr, int start, int end)
        // {
        //     MessageData temp;
        //     MessageData p = arr[end];
        //     int i = start - 1;
        //
        //     for (int j = start; j <= end - 1; j++)
        //     {
        //         if (CompareMessageTime(arr[j], p) == -1)
        //         {
        //             i++;
        //             temp = arr[i];
        //             arr[i] = arr[j];
        //             arr[j] = temp;
        //         }
        //     }
        //
        //     temp = arr[i + 1];
        //     arr[i + 1] = arr[end];
        //     arr[end] = temp;
        //     return i + 1;
        // }
    }
}
