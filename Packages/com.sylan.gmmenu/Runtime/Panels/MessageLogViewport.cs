using System;
using TMPro;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MessageLogViewport : GMMenuPart
    {
        private const int MAX_LINE_COUNT = 50;

        [SerializeField] private TextMeshProUGUI logText;

        private GMMenuToggle _menuToggle;
        private bool _needsUpdate;

        private void Start()
        {
            _menuToggle = gmMenu.GMMenuToggle;

            gmMenu.MenuTabManager.AddListener(this);
            gmMenu.MessageLog.AddListener(this);
        }

        public void ToggleLogView()
        {
            bool isLogVisible = !IsContentVisible();
            ToggleViewportContent(isLogVisible);
            gmMenu.AlertListViewport.ToggleViewportContent(!isLogVisible);
        }

        internal void ToggleViewportContent(bool isVisible)
        {
            logText.gameObject.SetActive(isVisible);
            if (isVisible) DrawLogs();
        }

        private bool IsContentVisible() => logText.gameObject.activeSelf;
        private bool IsVisible() => IsContentVisible() && _menuToggle.MenuState() && gmMenu.MenuTabManager.IsOpen(this);

        // Events
        public void OnMenuTabUpdate()
        {
            if (IsVisible()) DrawLogs();
        }

        public void OnLogUpdate()
        {
            if (!IsVisible()) return;
            if (_needsUpdate) return;
            _needsUpdate = true;
            SendCustomEventDelayedFrames(nameof(_DrawLogs), 1);
        }

        public void _DrawLogs()
        {
            _needsUpdate = false;
            if (!IsVisible()) return;
            DrawLogs();
        }

        private void DrawLogs()
        {
            MessageLog messageLog = gmMenu.MessageLog;
            MessageSyncManager messageSyncManager = gmMenu.MessageSyncManager;
            int count = messageLog.GetLogCount();
            int firstIndex = Mathf.Max(0, count - MAX_LINE_COUNT);
            double currentServerTime = Networking.GetServerTimeInSeconds();
            DateTime currentLocalTime = DateTime.Now;

            string text = "";
            for (int i = firstIndex; i < count; i++)
            {
                DateTime sentTime = currentLocalTime.AddSeconds(-Networking.CalculateServerDeltaTime(currentServerTime, messageLog.GetLogSentTime(i)));
                string playerName = messageLog.GetPlayerName(messageLog.GetLogPlayerId(i));
                if (i > firstIndex) text += "\n";
                text += $"[{sentTime.ToString("HH:mm")}] {messageSyncManager.PrintMessage(messageLog.GetLogType(i), playerName)}";
            }
            logText.text = text;
        }
    }
}
