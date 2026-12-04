using UdonSharp;
using VRC.Dynamics;
using VRC.SDKBase;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class ContactMessageSender : MessageSender
    {
        public override void OnContactEnter(ContactEnterInfo contactInfo)
        {
            if (!Utilities.IsValid(contactInfo.contactSender)) return;
            VRCPlayerApi player = contactInfo.contactSender.player;
            if (!Utilities.IsValid(player) || !player.isLocal) return;
            SendMessage();
        }
    }
}
