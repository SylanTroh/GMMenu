using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Sylan.GMMenu
{
    /// <summary>
    /// You can use this pattern to listen to messages sent through the GM Menu's MessageSyncManager.
    /// This is just an example script, but to get this working on your scripts, you can add the registration line
    /// to Start(), and then add _OnMessageReceived to your script.
    /// </summary>
    [AddComponentMenu("")]
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class ExampleMessageListener : GMMenuPart
    {
        [SerializeField] private MessageType messageType;

        void Start()
        {
            // Use this to listen to a message of a specific message type.
            gmMenu.MessageSyncManager.AddMessageTypeListener(messageType, this, nameof(_OnMessageReceived));

            // Use this to listen to any message in a specific category.
            //gmMenu.MessageSyncManager.AddMessageCategoryListener("categoryName", this, nameof(_OnMessageReceived))

            // Use this to listen to any new message.
            //gmMenu.MessageSyncManager.AddMessageListener(this, nameof(_OnMessageReceived));
        }

        public void _OnMessageReceived()
        {
            // You can only get data about the received message inside the event callback you registered in Start.
            // If you try to use these methods somewhere else, you will get an error.
            VRCPlayerApi sender = gmMenu.MessageSyncManager.GetReceivedMessageSender();

            // Replace this with whatever you would like your script to do when it receives a message!
            Debug.Log($"[ExampleMessageListener] {sender.displayName} sent {messageType.name}.");
        }
    }
}
