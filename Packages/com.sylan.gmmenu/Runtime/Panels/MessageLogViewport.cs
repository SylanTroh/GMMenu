using System;
using TMPro;
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MessageLogViewport : GMMenuPart
    {
        [SerializeField] private RectTransform logContent;
        [SerializeField] private RectTransform rowTemplate;
        [SerializeField] private Color evenRowColor = new Color(0.6f, 0.298f, 0.549f, 0.5f);
        [SerializeField] private Color oddRowColor = new Color(0.5f, 0.248f, 0.458f, 0.5f);

        private GMMenuToggle _menuToggle;
        private ScrollRect _scrollRect;
        private RectTransform _viewport;
        private TextMeshProUGUI[] _rowTexts = new TextMeshProUGUI[0];
        private RectTransform[] _rowTransforms = new RectTransform[0];
        private Image[] _rowImages = new Image[0];
        private float _rowHeight;
        private int _firstDrawnIndex = -1;
        private bool _needsUpdate;

        private int _currentLogCount;
        private int _stripeParity;

        private void Start()
        {
            _menuToggle = gmMenu.GMMenuToggle;
            _scrollRect = GetComponent<ScrollRect>();
            _viewport = (RectTransform)transform;
            _rowHeight = rowTemplate.rect.height;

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
            logContent.gameObject.SetActive(isVisible);
            _scrollRect.verticalScrollbar.gameObject.SetActive(isVisible);
            if (isVisible) DrawLogs(true);
        }

        private bool IsContentVisible() => logContent.gameObject.activeSelf;
        private bool IsVisible() => IsContentVisible() && _menuToggle.MenuState() && gmMenu.MenuTabManager.IsOpen(this);

        // Events
        public void OnMenuTabUpdate()
        {
            if(!IsContentVisible() || !gmMenu.MenuTabManager.IsOpen(this)) return;
                ToggleLogView();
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
            DrawLogs(false);
        }

        public void OnLogScroll()
        {
            if (!IsVisible()) return;
            DrawVisibleRows();
        }

        private void DrawLogs(bool scrollToBottom)
        {
            float viewportHeight = _viewport.rect.height;
            float scrollOffset = logContent.anchoredPosition.y;
            bool isAtBottom = scrollToBottom || scrollOffset + viewportHeight >= logContent.sizeDelta.y - _rowHeight * 0.5f;

            int count = gmMenu.MessageLog.GetLogCount();

            // Make the stripe pattern stable both at the bottom and when scrolled up
            if(isAtBottom) _stripeParity ^= (count - _currentLogCount) & 1;
            _currentLogCount = count;

            float contentHeight = count * _rowHeight;
            logContent.sizeDelta = new Vector2(logContent.sizeDelta.x, contentHeight);
            if (isAtBottom)
            {
                _scrollRect.StopMovement();
                _scrollRect.verticalNormalizedPosition = 0f;
            }

            _firstDrawnIndex = -1;
            DrawVisibleRows();
        }

        private void DrawVisibleRows()
        {
            MessageLog messageLog = gmMenu.MessageLog;
            int count = messageLog.GetLogCount();
            int firstIndex = Mathf.Clamp(Mathf.FloorToInt(logContent.anchoredPosition.y / _rowHeight), 0, count);
            if (firstIndex == _firstDrawnIndex) return;
            _firstDrawnIndex = firstIndex;

            int rowCount = Mathf.CeilToInt(_viewport.rect.height / _rowHeight) + 1;
            double currentServerTime = Networking.GetServerTimeInSeconds();
            DateTime currentLocalTime = DateTime.Now;
            for (int row = 0; row < rowCount; row++)
            {
                if (row >= _rowTransforms.Length) InstantiateRow();
                int index = firstIndex + row;
                if (index >= count)
                {
                    _rowTransforms[row].gameObject.SetActive(false);
                    continue;
                }
                _rowTransforms[row].anchoredPosition = new Vector2(0f, -index * _rowHeight);
                _rowImages[row].color = ((index ^ _stripeParity) & 1) == 0 ? evenRowColor : oddRowColor;
                _rowTexts[row].text = FormatLogEntry(messageLog, index, currentServerTime, currentLocalTime);
                _rowTransforms[row].gameObject.SetActive(true);
            }
            for (int row = rowCount; row < _rowTransforms.Length; row++)
            {
                _rowTransforms[row].gameObject.SetActive(false);
            }
        }

        private string FormatLogEntry(MessageLog messageLog, int index, double currentServerTime, DateTime currentLocalTime)
        {
            DateTime sentTime = currentLocalTime.AddSeconds(-Networking.CalculateServerDeltaTime(currentServerTime, messageLog.GetLogSentTime(index)));
            string playerName = messageLog.GetPlayerName(messageLog.GetLogPlayerId(index));
            return $"[{sentTime.ToString("HH:mm")}] {gmMenu.MessageSyncManager.PrintMessage(messageLog.GetLogType(index), playerName)}";
        }

        private void InstantiateRow()
        {
            GameObject row = Instantiate(rowTemplate.gameObject, logContent);
            Utils.ArrayUtils.Append(ref _rowTexts, row.GetComponentInChildren<TextMeshProUGUI>(true));
            Utils.ArrayUtils.Append(ref _rowTransforms, (RectTransform)row.transform);
            Utils.ArrayUtils.Append(ref _rowImages, row.GetComponent<Image>());
        }
    }
}
