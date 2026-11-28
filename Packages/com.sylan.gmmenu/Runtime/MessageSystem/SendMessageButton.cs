using UdonSharp;
using UnityEngine;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class SendMessageButton : GMMenuPart
    {
        [SerializeField] private MessageType messageType;

        public void _Toggle()
        {
            if (gmMenu.MessageSyncManager.GetLocalMessageType() == messageType)
                gmMenu.MessageSyncManager.ClearLocalMessage();
            else
                gmMenu.MessageSyncManager.SetLocalMessage(messageType);
        }

        public void OnEnable()
        {
            gameObject.SetActive(messageType.IsEnabled());
        }
    }
}
