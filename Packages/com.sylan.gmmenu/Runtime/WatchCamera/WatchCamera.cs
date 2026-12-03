using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class WatchCamera : GMMenuPart
    {
        // An arbitrary height that I used to calibrate the scale of the transform when first creating the menu.
        private const float REFERENCE_EYE_HEIGHT = 1.61f;

        private const float WATCH_CAMERA_HEIGHT = 0.55f;
        private const float WATCH_CAMERA_DISTANCE = 1.25f;
        private const float THUMBNAIL_CAMERA_DISTANCE = 0.6f;

        [SerializeField] private float watchUpdateInterval = 0.1f;

        private Camera watchCamera;
        private Camera thumbnailCamera;
        private bool _isWatching = false;
        private bool _isWatchUpdateScheduled = false;
        public GameObject watchCameraPanel;
        private UdonSharpBehaviour[] WatchCameraEventListeners = new UdonSharpBehaviour[0];

        [SerializeField] RenderTexture thumbnailTexture;
        [SerializeField] RenderTexture watchTexture;

        GMMenuToggle menuToggle;
        PlayerPermissions permissions;

        private VRCPlayerApi player;
        /// <summary>
        /// <para><see cref="playerList"/> and <see cref="playerIsUpdated"/> must always have matching lengths.</para>
        /// </summary>
        private VRCPlayerApi[] playerList = new VRCPlayerApi[0];
        /// <inheritdoc cref="playerList"/>
        bool[] playerIsUpdated = new bool[0];
        public int updatesPerFrame = 4;

        bool idsNeedUpdate = false;
        public void Start()
        {
            menuToggle = gmMenu.GMMenuToggle;
            permissions = gmMenu.PlayerPermissions;
            watchCamera = (Camera)transform.Find("WatchCamera").GetComponent(typeof(Camera));
            thumbnailCamera = (Camera)transform.Find("ThumbnailCamera").GetComponent(typeof(Camera));

            permissions.AddListener(this);
            menuToggle.AddListener(this);
        }
        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (!menuToggle.MenuState())
            {
                idsNeedUpdate = true;
                return;
            }
            UpdateThumbnailIds();
            UpdateThumbnailsOnce();
        }
        public override void OnPlayerLeft(VRCPlayerApi player)
        {
            if (!menuToggle.MenuState())
            {
                idsNeedUpdate = true;
                return;
            }
            UpdateThumbnailIds();
            UpdateThumbnailsOnce();
        }
        public void UpdateThumbnailIds()
        {
            int playerCount = VRCPlayerApi.GetPlayerCount();
            playerList = new VRCPlayerApi[playerCount];
            playerIsUpdated = new bool[playerCount];
            VRCPlayerApi.GetPlayers(playerList);
            SendUpdateThumbnailIDEvent();
        }
        public void WatchOn()
        {
            watchCameraPanel.SetActive(true);
            _isWatching = true;
            if (_isWatchUpdateScheduled)
            {
                UpdateWatchSingle();
                return;
            }
            _isWatchUpdateScheduled = true;
            _UpdateWatch();
        }
        public void WatchOff()
        {
            watchCameraPanel.SetActive(false);
            _isWatching = false;
        }
        public void WatchPlayer(VRCPlayerApi p)
        {
            player = p;
            WatchOn();
        }
        public void _UpdateWatch()
        {
            if (!_isWatching)
            {
                _isWatchUpdateScheduled = false;
                return;
            }
            UpdateWatchSingle();
            SendCustomEventDelayedSeconds(nameof(_UpdateWatch), watchUpdateInterval);
        }
        public void UpdateWatchSingle()
        {
            if (!Utilities.IsValid(player)) return;
            MoveWatchCamera();
            watchCamera.Render();
        }
        private void MoveWatchCamera()
        {
            Vector3 offset = new Vector3(0.0f, WATCH_CAMERA_HEIGHT, -WATCH_CAMERA_DISTANCE);
            PositionCamera(watchCamera, player, Utils.AvatarUtils.GetChestPosition(player), offset);
        }
        public void UpdateThumbnailsOnce()
        {
            if (permissions.getPermissionLevel() < PlayerPermissions.PERMISSION_FACILITATOR) return;
            Debug.Log("[WatchCamera]: Updating Thumbnails");
            playerIsUpdated = new bool[playerIsUpdated.Length];
            _UpdateThumbnail();
        }
        public void _UpdateThumbnail()
        {
            int numUpdates = 0;
            for (int i = 0; i < playerList.Length; i++)
            {
                if (playerIsUpdated[i]) continue;
                var player = playerList[i];
                if (!Utilities.IsValid(player)) continue;
                MoveThumbnailCamera(player, i);
                thumbnailCamera.Render();
                playerIsUpdated[i] = true;
                numUpdates++;
                if (numUpdates >= updatesPerFrame)
                {
                    if (i == playerList.Length - 1) return;
                    SendCustomEventDelayedFrames(nameof(_UpdateThumbnail), 1);
                    return;
                }
            }
        }
        private void MoveThumbnailCamera(VRCPlayerApi player, int i)
        {
            thumbnailCamera.rect = new Rect((i % 9) * 0.1111111f, (i / 9) * 0.1111111f, 0.1111111f, 0.1111111f);
            Vector3 offset = new Vector3(0.0f, 0.0f, THUMBNAIL_CAMERA_DISTANCE);
            PositionCamera(thumbnailCamera, player, Utils.AvatarUtils.GetHeadPosition(player), offset);
        }
        private void PositionCamera(Camera camera, VRCPlayerApi player, Vector3 target, Vector3 offset)
        {
            float scale = Utils.AvatarUtils.AvatarHeight(player) / REFERENCE_EYE_HEIGHT;
            Quaternion facing = Quaternion.Euler(0.0f, Utils.AvatarUtils.GetHeadRotation(player).eulerAngles.y, 0.0f);
            camera.transform.position = target + facing * (offset * scale);
            camera.transform.LookAt(target);
        }
        public static void SetThumbnailUV(RawImage image, int i)
        {
            image.uvRect = new Rect((i % 9) * 0.1111111f, (i / 9) * 0.1111111f, 0.1111111f, 0.1111111f);
        }
        public int GetThumbnailID(VRCPlayerApi player)
        {
            for (int i = 0; i < playerList.Length; i++)
            {
                if (playerList[i] == player) return i;
            }
            return 0;
        }
        public void OnMenuToggleOn()
        {
            if(idsNeedUpdate) UpdateThumbnailIds();
            UpdateThumbnailsOnce();
        }
        public void OnMenuToggleOff()
        {
            WatchOff();
        }
        public void OnPermissionUpdate()
        {
            UpdateThumbnailsOnce();
        }
        private void SendUpdateThumbnailIDEvent()
        {
            Utils.Events.SendEvent("OnUpdateThumbnailID", WatchCameraEventListeners);
        }
        public void AddListener(UdonSharpBehaviour b)
        {
            Utils.ArrayUtils.Append(ref WatchCameraEventListeners, b);
        }
    }
}
