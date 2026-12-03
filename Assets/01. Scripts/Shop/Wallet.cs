// 가진 돈을 들고 쓰는 일을 맡는 컴포넌트. 씬에 하나 둔다
using System;
using UnityEngine;

namespace Dosirak.Shop
{
    public class Wallet : MonoBehaviour
    {
        [SerializeField] private int startMoney = 1000000;

        public int Money { get; private set; }
        public event Action Changed;

        private void Awake() => Money = startMoney;

        public bool TrySpend(int amount)
        {
            if (amount > Money) return false;
            Money -= amount;
            Changed?.Invoke();
            return true;
        }

        public static string Format(int won) => $"{won:N0}원";
    }
}
