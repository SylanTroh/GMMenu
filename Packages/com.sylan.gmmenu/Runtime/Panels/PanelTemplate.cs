
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using UnityEngine.UI;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class PanelTemplate : GMMenuPart
    {
        [SerializeField] protected RawImage image;
        [SerializeField] protected Image backgroundImage;

        protected Color ActiveColor = new Color(0.6f, 0.298f, 0.549f, 0.75f);
        protected Color SelectedColor = new Color(1.0f, 0.8f, 0.969f, 0.75f);
        protected Color InactiveColor = new Color(0.6f, 0.298f, 0.549f, 0.4f);

        protected VRCPlayerApi Player;
        protected bool IsActive = true;
        protected bool Selected = false;

        protected void SetPlayer(VRCPlayerApi player)
        {
            Player = player;
            name = player.playerId.ToString();
            transform.localRotation = Quaternion.identity;
            WatchCamera.SetThumbnailUV(image, gmMenu.WatchCamera.GetThumbnailID(player));
        }

        //Button Onclick functions
        public void TeleportToPlayer()
        {
            if (!Utilities.IsValid(Player))
            {
                Debug.LogWarning("[PanelTemplate] Invalid Teleport Target");
                return;
            }
            gmMenu.Teleporter.TeleportToPlayer(Player);
        }
        public void UndoTeleport() => gmMenu.Teleporter.UndoTeleport();
        public void WatchCameraEnable()
        {
            if (!Utilities.IsValid(Player))
            {
                Debug.LogWarning("[PanelTemplate] Invalid Watch Target");
                return;
            }
            gmMenu.WatchCamera.WatchPlayer(Player);
        }

        protected void SetBorderColor()
        {
            if (Selected)
                backgroundImage.color = SelectedColor;
            else if (!IsActive)
                backgroundImage.color = InactiveColor;
            else
                backgroundImage.color = ActiveColor;
        }
    }
}
