using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Sylan.GMMenu
{
    /// <summary>
    /// This is a test script to help test message events in ClientSim.
    /// Basically, network events don't run on remote players in ClientSim,
    /// And while that's fine for messages, it's annoying if we want to test
    /// An event that is supposed to be triggered when you receive a message.
    /// Fake messages get added to the logs, but will not appear in the Alerts menu.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class FakeMessageSender : GMMenuPart
    {
        [SerializeField] private MessageType messageType;

        [Tooltip("Display name of the player to impersonate. Leave empty to use any other player in the instance.")]
        [SerializeField]
        private string standInName = "";

        private int _fakeId = 1;

        public override void Interact() => Send();

        public void Send()
        {
            VRCPlayerApi sender = FindSender();
            if (!Utilities.IsValid(sender))
            {
                Debug.LogError("[FakeMessageSender] No valid sender found.");
                return;
            }

            if (!gmMenu.MessageSyncManager.TryGetTypeIndex(messageType, out int typeIndex))
            {
                Debug.LogError($"[FakeMessageSender] MessageType {messageType} is not registered.");
                return;
            }

            double sentTime = Networking.GetServerTimeInSeconds();
            gmMenu.MessageLog.AppendLogEntry(sender, _fakeId++, typeIndex, sentTime);
            gmMenu.MessageSyncManager.ForwardMessageToListeners(sender, typeIndex, sentTime);
            gmMenu.MessageSyncManager.SendNewMessageEvent();
        }

        private VRCPlayerApi FindSender()
        {
            VRCPlayerApi local = Networking.LocalPlayer;
            VRCPlayerApi[] players = new VRCPlayerApi[VRCPlayerApi.GetPlayerCount()];
            VRCPlayerApi.GetPlayers(players);
            for (int i = 0; i < players.Length; i++)
            {
                VRCPlayerApi player = players[i];
                if (!Utilities.IsValid(player) || player.isLocal) continue;
                if (string.IsNullOrEmpty(standInName) || player.displayName == standInName) return player;
            }

            return local;
        }
    }
}
