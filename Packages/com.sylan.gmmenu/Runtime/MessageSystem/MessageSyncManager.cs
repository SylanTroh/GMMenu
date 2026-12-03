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
        private MessageType[] _messageTypes;
        private MessageData _localMessageData = null;
        private UdonSharpBehaviour[] _newMessageEventListeners = new UdonSharpBehaviour[0];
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

        private void EnsureRegistered()
        {
            if (_typesRegistered) return;
            _typesRegistered = true;
            RegisterMessageTypes();
        }

        private void RegisterMessageTypes()
        {
            _messageTypes = messageTypesRoot.GetComponentsInChildren<MessageType>(true);
            foreach (MessageType type in _messageTypes)
            {
                type.SetTypeIndex(RegisterMessageType(
                    type.Category,
                    type.IsToggleMessage,
                    type.Priority,
                    type.ExpireAfterRead,
                    type.ExpireAfterSent,
                    type.StatusExpireAfterRead,
                    type.MessageText,
                    type.StatusText,
                    type.HudIcon != null ? type.HudIcon.name : ""));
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

        void Start()
        {
            EnsureRegistered();
        }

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

        internal MessageType GetMessageType(int index)
        {
            if (index < 0 || index >= _messageTypes.Length)
            {
                Debug.LogError($"[MessageSyncManager] Tried to get invalid message index {index}.");
                return null;
            }
            return _messageTypes[index];
        }
        internal MessageType GetLocalMessageType()
        {
            if (_localMessageData == null) return null;
            return _localMessageData.GetMessageType();
        }

        [Obsolete("Use GetMessageData().message instead.")]
        public int GetLocalMessageValue()
        {
            if (_localMessageData == null) return MessageData.MESSAGE_NULL;
            return _localMessageData.message;
        }

        internal void SetLocalMessage(MessageType type)
        {
            if (_localMessageData == null) return;
            if (!type.IsEnabled()) return;
            int index = type.GetTypeIndex();
            if (index < 0 || index >= _messageTypes.Length)
            {
                Debug.LogError($"[MessageSyncManager] Tried to set invalid message index {type.name}: {index}.");
                return;
            }
            _localMessageData.message = index;
        }
        internal void ClearLocalMessage()
        {
            if (_localMessageData == null) return;
            _localMessageData.message = MessageData.MESSAGE_NULL;
        }

        [Obsolete("Use SetLocalMessage() or ClearLocalMessage() instead")]
        public void SetMessage(VRCPlayerApi player, int typeIndex)
        {
            if (typeIndex == MessageData.MESSAGE_NULL)
            {
                ClearLocalMessage();
                return;
            }
            MessageType type = GetMessageType(typeIndex);
            if (type == null) return;
            SetLocalMessage(type);
        }

        internal int GetSortedMessageCount() => _messageCategories.Length;
        internal MessageData GetMessageData(int index) => _messageData[index];
        internal int GetMessageCategory(int index) => _messageCategories[index];

        private double GetMessageSortKey(MessageData message, int category, int currentTime)
        {
            int type = message.GetActiveEntryType(category);
            double isRead = message.IsActiveEntryRead(category) ? 1e10 : 0.0;
            int age = currentTime - message.GetActiveEntrySentTime(category);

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
            int currentTime = Networking.GetServerTimeInMilliseconds();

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

        //Events
        public void OnNewMessage(MessageData m)
        {
            SendNewMessageEvent();
        }
        public void SendNewMessageEvent()
        {
            SortMessages();
            Utils.Events.SendEvent("OnNewMessage", _newMessageEventListeners);
        }
        public void SendMessageUpdateEvent()
        {
            SortMessages();
            Utils.Events.SendEvent("OnMessageUpdate", _newMessageEventListeners);
        }
        public void AddListener(UdonSharpBehaviour b)
        {
            Utils.ArrayUtils.Append(ref _newMessageEventListeners, b);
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
