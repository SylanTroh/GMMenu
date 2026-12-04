using System;
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Data;
using VRC.SDKBase;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MessageLog : GMMenuPart
    {
        private const int LOG_CAPACITY = 1024;

        private int[] _logPlayerIds = new int[0];
        private int[] _logIds = new int[0];
        private int[] _logTypes = new int[0];
        private double[] _logSentTimes = new double[0];
        private int[] _namePlayerIds = new int[0];
        private string[] _names = new string[0];

        private readonly DataDictionary _latestLoggedIds = new DataDictionary();
        private readonly DataDictionary _playerNames = new DataDictionary();
        private UdonSharpBehaviour[] _logUpdateEventListeners = new UdonSharpBehaviour[0];
        private int _messagesSinceLastCleanup;

        internal void AppendLogEntry(VRCPlayerApi sender, int id, int type, double sentTime)
        {
            int playerId = sender.playerId;
            if (_latestLoggedIds.TryGetValue(playerId, TokenType.Int, out DataToken latestId) && id <= latestId.Int) return;
            _latestLoggedIds.SetValue(playerId, id);
            if (!_playerNames.ContainsKey(playerId)) AddPlayerName(playerId, sender.displayName);

            if (_logIds.Length == LOG_CAPACITY) RemoveOldestEntry();
            Utils.ArrayUtils.Append(ref _logPlayerIds, playerId);
            Utils.ArrayUtils.Append(ref _logIds, id);
            Utils.ArrayUtils.Append(ref _logTypes, type);
            Utils.ArrayUtils.Append(ref _logSentTimes, sentTime);
            Debug.Log($"[MessageLog] {GetPlayerName(playerId)} ({playerId}) #{id}: {gmMenu.MessageSyncManager.PrintMessage(type, GetPlayerName(playerId))}");
            SendLogUpdateEvent();

            _messagesSinceLastCleanup++;
            if (_messagesSinceLastCleanup < LOG_CAPACITY) return;
            _messagesSinceLastCleanup = 0;
            CleanupUnusedPlayerNames();
        }

        internal int GetLogCount() => _logIds.Length;
        internal int GetLogPlayerId(int index) => _logPlayerIds[index];
        internal int GetLogId(int index) => _logIds[index];
        internal int GetLogType(int index) => _logTypes[index];
        internal double GetLogSentTime(int index) => _logSentTimes[index];

        internal string GetPlayerName(int playerId)
        {
            if (_playerNames.TryGetValue(playerId, TokenType.String, out DataToken name)) return name.String;
            return $"#{playerId}";
        }

        private void AddPlayerName(int playerId, string name)
        {
            Utils.ArrayUtils.Append(ref _namePlayerIds, playerId);
            Utils.ArrayUtils.Append(ref _names, name);
            _playerNames.SetValue(playerId, name);
        }

        private void RemoveOldestEntry()
        {
            Utils.ArrayUtils.RemoveAt(ref _logPlayerIds, 0);
            Utils.ArrayUtils.RemoveAt(ref _logIds, 0);
            Utils.ArrayUtils.RemoveAt(ref _logTypes, 0);
            Utils.ArrayUtils.RemoveAt(ref _logSentTimes, 0);
        }

        public void AddListener(UdonSharpBehaviour b)
        {
            Utils.ArrayUtils.Append(ref _logUpdateEventListeners, b);
        }

        private void SendLogUpdateEvent()
        {
            Utils.Events.SendEvent("OnLogUpdate", _logUpdateEventListeners);
        }

        /// <summary>
        /// This is to prevent the player name list from growing without bound.
        /// This is unlikely to actually ever be an issue, but it made me nervous.
        /// </summary>
        private void CleanupUnusedPlayerNames()
        {
            RebuildLatestLoggedIds();
            int keptCount = 0;
            for (int i = 0; i < _namePlayerIds.Length; i++)
            {
                if (!_latestLoggedIds.ContainsKey(_namePlayerIds[i])) continue;
                _namePlayerIds[keptCount] = _namePlayerIds[i];
                _names[keptCount] = _names[i];
                keptCount++;
            }
            int[] keptPlayerIds = new int[keptCount];
            string[] keptNames = new string[keptCount];
            Array.Copy(_namePlayerIds, keptPlayerIds, keptCount);
            Array.Copy(_names, keptNames, keptCount);
            _namePlayerIds = keptPlayerIds;
            _names = keptNames;
            RebuildPlayerNames();
        }

        private void RebuildLatestLoggedIds()
        {
            _latestLoggedIds.Clear();
            for (int i = 0; i < _logIds.Length; i++) _latestLoggedIds.SetValue(_logPlayerIds[i], _logIds[i]);
        }

        private void RebuildPlayerNames()
        {
            _playerNames.Clear();
            for (int i = 0; i < _namePlayerIds.Length; i++) _playerNames.SetValue(_namePlayerIds[i], _names[i]);
        }
    }
}
