using UdonSharp;
using UnityEngine;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MessageSender : GMMenuPart
    {
        [SerializeField] private MessageType messageType;
        [Tooltip("The amount of time in seconds before a second message can be sent.")]
        [SerializeField] private float cooldown = 0f;

        private float _nextSendTime;

        protected void SendMessage()
        {
            if (Time.time < _nextSendTime) return;
            _nextSendTime = Time.time + cooldown;
            gmMenu.MessageSyncManager.SendMessage(messageType.GetTypeIndex());
        }
    }
}
