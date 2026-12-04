using UdonSharp;
using UnityEngine;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDKBase;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
    public class PlayerSummoner : GMMenuPart
    {
        private Teleporter _teleporter;
        private int _summonerId;

        void Start()
        {
            _teleporter = gmMenu.Teleporter;
            _teleporter.RegisterPlayerSummoner(Networking.GetOwner(gameObject),this);
        }

        [NetworkCallable]
        public void SummonPlayer()
        {
            VRCPlayerApi summoner = NetworkCalling.CallingPlayer;
            if(!Utilities.IsValid(summoner)) return;

            // Todo: If we ever sync permissions, we can add an optional permission check here

            _summonerId = summoner.playerId;
            _teleporter.SummonWarning(true);
            SendCustomEventDelayedSeconds(nameof(_TeleportEvent), 3f);
        }

        public void _TeleportEvent()
        {
            // Turn off first in case something fails
            _teleporter.SummonWarning(false);

            var teleportTarget = VRCPlayerApi.GetPlayerById(_summonerId);
            if (!Utilities.IsValid(teleportTarget)) return;
            _teleporter.TeleportToPlayer(teleportTarget);
        }
    }
}
