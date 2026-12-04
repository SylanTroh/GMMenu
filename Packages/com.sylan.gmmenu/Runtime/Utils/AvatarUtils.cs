using UnityEngine;
using VRC.SDKBase;

namespace Sylan.GMMenu.Utils
{
    public static class AvatarUtils
    {
        private const float CHEST_FRACTION = 0.75f;

        // Kept here just in case someone was using the old method
        public static float AvatarHeight(VRCPlayerApi player) => player.GetAvatarEyeHeightAsMeters();

        public static Vector3 GetHeadPosition(VRCPlayerApi player)
            => player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;

        public static Quaternion GetHeadRotation(VRCPlayerApi player)
            => player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).rotation;

        public static Vector3 GetChestPosition(VRCPlayerApi player)
        {
            Vector3 chestPosition = player.GetBonePosition(HumanBodyBones.Chest);
            if (IsBonePresent(chestPosition)) return chestPosition;
            return Vector3.Lerp(player.GetPosition(), GetHeadPosition(player), CHEST_FRACTION);
        }

        public static bool IsBonePresent(Vector3 bonePosition)
            => !(bonePosition.x == 0.0f && bonePosition.y == 0.0f && bonePosition.z == 0.0f);
    }
}
