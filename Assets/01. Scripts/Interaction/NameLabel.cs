// 이름만 보여 주면 되는 기구(작업대, 냉장고, 쓰레기통 등)의 설명 패널 이름표
using UnityEngine;

namespace Dosirak.Interaction
{
    public class NameLabel : MonoBehaviour, IInfoSource
    {
        [SerializeField] private string displayName;

        public void Describe(InfoSheet sheet) => sheet.Title = displayName;
    }
}
