using UdonSharp;
using UnityEngine;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MenuTabManager : GMMenuPart
    {
        private MenuTab[] _menuTabs = new MenuTab[0];
        private MenuTab _openTab;
        private UdonSharpBehaviour[] _menuTabEventListeners = new UdonSharpBehaviour[0];

        private void Start()
        {
            gmMenu.GMMenuToggle.AddListener(this);
        }

        internal void RegisterMenuTab(MenuTab menuTab)
        {
            Utils.ArrayUtils.Append(ref _menuTabs, menuTab);
        }

        internal void OpenTab(MenuTab menuTab)
        {
            foreach (MenuTab tab in _menuTabs)
            {
                tab.GetPanel().SetActive(tab == menuTab);
            }
            _openTab = menuTab;
            SendMenuTabUpdateEvent();
        }

        internal bool IsOpen(Component component)
        {
            if (_openTab == null) return false;
            return component.transform.IsChildOf(_openTab.GetPanel().transform);
        }

        private MenuTab GetFirstActiveTab()
        {
            MenuTab firstTab = null;
            foreach (MenuTab tab in _menuTabs)
            {
                if (!tab.IsActive()) continue;
                if (firstTab == null || tab.transform.GetSiblingIndex() < firstTab.transform.GetSiblingIndex())
                    firstTab = tab;
            }
            return firstTab;
        }

        // Events
        public void OnMenuToggleOn() => OpenTab(GetFirstActiveTab());

        public void AddListener(UdonSharpBehaviour b)
        {
            Utils.ArrayUtils.Append(ref _menuTabEventListeners, b);
        }

        private void SendMenuTabUpdateEvent()
        {
            Utils.Events.SendEvent("OnMenuTabUpdate", _menuTabEventListeners);
        }
    }
}
