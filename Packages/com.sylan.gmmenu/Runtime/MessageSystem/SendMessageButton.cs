using UdonSharp;
using UnityEngine;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class SendMessageButton : GMMenuPart
    {
        [SerializeField] private MessageType messageType;

        public void _Toggle() => gmMenu.MessageSyncManager.SendLocalMessage(messageType.GetTypeIndex());

        public void OnEnable()
        {
            gameObject.SetActive(messageType.IsEnabled());
        }
    }
}
