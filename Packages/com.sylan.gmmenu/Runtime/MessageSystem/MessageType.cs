
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MessageType : UdonSharpBehaviour
    {
        [SerializeField] private MessageCategory category;
        [Tooltip("Lower means higher priority")]
        [Range(0, 1000)]
        [SerializeField] private int priority;

        [SerializeField] private float expireAfterRead = 0.0f;
        [SerializeField] private float expireAfterSent = 0.0f;

        // You can use '{player}' in messageText to include the message sender's name
        [SerializeField] private string messageText;
        [SerializeField] private string statusText;
        [SerializeField] private GameObject hudIcon;

        internal MessageCategory Category => category;
        internal int Priority => priority;
        internal float ExpireAfterRead => expireAfterRead;
        internal float ExpireAfterSent => expireAfterSent;
        internal string MessageText => messageText;
        internal string StatusText => statusText;
        internal GameObject HudIcon => hudIcon;

        internal bool IsEnabled() => gameObject.activeInHierarchy;
    }
}
