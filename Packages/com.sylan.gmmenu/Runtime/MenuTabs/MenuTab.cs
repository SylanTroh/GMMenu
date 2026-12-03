
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MenuTab : GMMenuPart
    {
        [Header("------Don't Touch------")]
        [SerializeField] private CanvasGroup panel;

        private ToggleByPermission _toggleByPermission;

        void Start()
        {
            _toggleByPermission = transform.GetComponent<ToggleByPermission>();
            gmMenu.MenuTabManager.RegisterMenuTab(this);
        }

        public bool IsActive()
        {
            if (!Utilities.IsValid(_toggleByPermission)) return true;
            return _toggleByPermission.IsActive();
        }

        internal CanvasGroup GetPanel() => panel;

        //Button Click
        public void OnClick()
        {
            gmMenu.MenuTabManager.OpenTab(this);
            gmMenu.PlayerSelector.ClearPlayers();
        }
    }
    public static class CanvasGroupExtensions
    {
        public static void SetActive(this CanvasGroup canvasGroup,bool value)
        {
            if (value)
            {
                canvasGroup.alpha = 1;
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = true;
                return;
            }
            canvasGroup.alpha = 0;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }
    }
}
