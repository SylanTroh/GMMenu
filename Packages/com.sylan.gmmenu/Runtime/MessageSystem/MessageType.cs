using UdonSharp;
using UnityEngine;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MessageType : UdonSharpBehaviour
    {
        [SerializeField] private string category;
        [SerializeField] private int categoryCapacity = 1;
        [Tooltip("Lower means higher priority")]
        [Range(0, 1000)]
        [SerializeField] private int priority;

        [SerializeField] private float expireAfterRead = 300f;
        [SerializeField] private float expireAfterSent = 0f;
        [SerializeField] private float statusExpireAfterRead = 60f;

        // You can use '{player}' in messageText to include the message sender's name
        [SerializeField] private string messageText;
        [SerializeField] private string statusText;
        [SerializeField] private GameObject hudIcon;

        private int _typeIndex = -1;

        internal string Category => category;
        internal int CategoryCapacity => categoryCapacity;
        internal int Priority => priority;
        internal float ExpireAfterRead => expireAfterRead;
        internal float ExpireAfterSent => expireAfterSent;
        internal float StatusExpireAfterRead => statusExpireAfterRead;
        internal string MessageText => messageText;
        internal string StatusText => statusText;
        internal GameObject HudIcon => hudIcon;

        internal bool IsEnabled() => gameObject.activeInHierarchy;

        internal void SetTypeIndex(int typeIndex)  => _typeIndex = typeIndex;
        internal int GetTypeIndex() => _typeIndex;
    }
}
