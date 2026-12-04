
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using UnityEngine.UI;
using System;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class PlayerPanel : PanelTemplate
    {    
        //Gets initialized by PlayerListViewport

        public Text playerName;

        public void DrawPanel(VRCPlayerApi p)
        {
            SetPlayer(p);

            playerName.text = Player.displayName;

            SetBorderColor();

            if (!gameObject.activeSelf) gameObject.SetActive(true);
        }
        public void ToggleSelectPlayer()
        {
            Selected = gmMenu.PlayerSelector.ToggleSelection(Player);
            SetBorderColor();
        }
        public void ClearSelectedPlayer()
        {
            Selected = false;
            SetBorderColor();
        }
    }
}
