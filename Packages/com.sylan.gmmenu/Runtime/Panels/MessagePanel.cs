
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using UnityEngine.UI;
using System;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MessagePanel : PanelTemplate
    {
        private MessageData _messageData;
        private int _entryId;

        [SerializeField] Text alertMessage;
        [SerializeField] Text timePassed;
        [SerializeField] GameObject markReadButton;
        [SerializeField] GameObject undoReadButton;

        public void DrawPanel(MessageData m, int category)
        {
            _messageData = m;
            _entryId = _messageData.GetActiveEntryId(category);
            SetPlayer(_messageData.Owner());

            bool isRead = _messageData.IsActiveEntryRead(category);
            alertMessage.text = "";
            if (isRead)
            { 
                alertMessage.text += "(GM Present)\n";
                IsActive = false;
            }
            else IsActive = true;
            SetBorderColor();

            alertMessage.text += _messageData.PrintMessage(category);

            timePassed.text = PrettyPrintTime(_messageData.GetActiveEntrySentTime(category));
            SetMarkReadButton(isRead);

            if(!gameObject.activeSelf) gameObject.SetActive(true);
        }
        void SetMarkReadButton(bool isRead)
        {
            markReadButton.SetActive(!isRead);
            undoReadButton.SetActive(isRead);
        }
        //Button Onclick funtions
        public void MarkRead() => _messageData.MarkRead(_entryId);
        public void UndoRead() => _messageData.MarkUnread(_entryId);

        string PrettyPrintTime(int sentTime)
        {
            float timePassed = (Networking.GetServerTimeInMilliseconds() - sentTime) / 1000.0f;
            if (timePassed < 60) return Math.Floor(timePassed).ToString() + "s";
            timePassed /= 60;
            if (timePassed < 60) return Math.Floor(timePassed).ToString() + "m";
            timePassed /= 60;
            return Math.Floor(timePassed).ToString() + "h";
        }
    }
}
