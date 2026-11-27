using UdonSharp;
using UnityEngine;
using VRC.SDK3.Data;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;
using static VRC.SDKBase.VRC_SceneDescriptor;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class Teleporter : GMMenuPart
    {
        private Vector3 _prevPos;
        private Quaternion _prevRot;
        private bool _teleportFlag;

        private PlayerMover _playerMover;

        [SerializeField] public GameObject summonWarning;

        private readonly DataDictionary _playerObjectCache = new DataDictionary();

        private UdonSharpBehaviour[] _teleportEventListeners = new UdonSharpBehaviour[0];
        void Start()
        {
            _playerMover = gmMenu.PlayerMover;
        }

        public void RegisterPlayerSummoner(VRCPlayerApi player, PlayerSummoner playerSummoner)
        {
            Utils.PlayerObjectCache.RegisterPlayerObject(_playerObjectCache,player,playerSummoner);
        }
        public override void OnPlayerLeft(VRCPlayerApi player)
        {
            Utils.PlayerObjectCache.DeregisterPlayerObject(_playerObjectCache,player);
        }
        public PlayerSummoner GetPlayerSummoner(VRCPlayerApi player)
        {
            if (Utils.PlayerObjectCache.GetPlayerObject(_playerObjectCache, player, out PlayerSummoner playerSummoner))
            {
                return playerSummoner;
            }
            return null;
        }
        public void TeleportTo(Vector3 teleportPos, Quaternion teleportRot, SpawnOrientation teleportOrientation = SpawnOrientation.AlignPlayerWithSpawnPoint)
        {
            _teleportFlag = true;
            _prevPos = Networking.LocalPlayer.GetPosition();
            _prevRot = Networking.LocalPlayer.GetRotation();
            if (_playerMover.noclip) _playerMover.station.position = teleportPos;
            Networking.LocalPlayer.TeleportTo(teleportPos, teleportRot, teleportOrientation);
            gmMenu.GMMenuToggle.UpdateRotationPC();
            SendTeleportEvent();
        }
        public void TeleportTo(Transform teleportTransform, SpawnOrientation teleportOrientation = SpawnOrientation.AlignPlayerWithSpawnPoint)
        {
            TeleportTo(teleportTransform.position,teleportTransform.rotation, teleportOrientation);
        }
        public void UndoTeleport()
        {
            if (!_teleportFlag) return;
            if (!Utilities.IsValid(_prevPos) || !Utilities.IsValid(_prevRot)) return;
            var playerPos = Networking.LocalPlayer.GetPosition();
            var playerRot = Networking.LocalPlayer.GetRotation();
            if (_playerMover.noclip) _playerMover.station.position = _prevPos;
            Networking.LocalPlayer.TeleportTo(_prevPos, _prevRot);
            _prevPos = playerPos;
            _prevRot = playerRot;
            gmMenu.GMMenuToggle.UpdateRotationPC();
            SendTeleportEvent();
        }
        public void TeleportToPlayer(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player))
            {
                Debug.Log("[Teleporter]: Invalid Player");
                return;
            }
            Debug.Log("[Teleporter]: Teleporting to " + player.displayName);
            TeleportTo(player.GetPosition(), player.GetRotation()); ;
        }
        //Events
        private void SendTeleportEvent()
        {
            Utils.Events.SendEvent("OnTeleport", _teleportEventListeners);
        }
        public void AddListener(UdonSharpBehaviour b)
        {
            Utils.ArrayUtils.Append(ref _teleportEventListeners, b);
        }
        public void SummonPlayer(VRCPlayerApi player)
        {
            PlayerSummoner summoner = GetPlayerSummoner(player);
            if (summoner == null) return;
            summoner.SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(PlayerSummoner.SummonPlayer));
        }

        public void SummonWarning(bool state)
        {
            summonWarning.SetActive(state);
        }
    }
}
