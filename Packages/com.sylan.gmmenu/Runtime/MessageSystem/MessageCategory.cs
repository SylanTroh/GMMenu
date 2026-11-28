using UdonSharp;
using UnityEngine;

namespace Sylan.GMMenu
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MessageCategory : UdonSharpBehaviour
    {
        [SerializeField] private string categoryName;
        [SerializeField] private int capacity = 1;

        internal string CategoryName => categoryName;
        internal int Capacity => capacity;
    }
}
