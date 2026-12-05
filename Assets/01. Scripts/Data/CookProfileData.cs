// 조리 시간에 따른 익힘 구간(덜 익음, 적당함, 탐)과 단계별 겉모습을 정의하는 데이터. 튀김 종류마다 하나씩 만든다
using UnityEngine;

namespace Dosirak.Data
{
    public enum Doneness { Raw, Good, Burnt }

    [CreateAssetMenu(menuName = "Dosirak/Cook Profile")]
    public class CookProfileData : ScriptableObject
    {
        [SerializeField] private float goodFrom = 6f;
        [SerializeField] private float burntFrom = 12f;
        [Tooltip("튀김 진행 게이지가 가득 차는 시간(초). 게이지에는 goodFrom과 burntFrom 자리에 선만 긋는다.")]
        [SerializeField] private float gaugeSeconds = 20f;
        [Tooltip("익힘 단계가 바뀌는 순간 이전 단계 겉모습에서 새 단계로 섞는 시간(초). 단계 안에서는 겉모습이 바뀌지 않는다.")]
        [SerializeField] private float blendSeconds = 0.3f;
        [Tooltip("단계별 머티리얼. 비어 있으면 아래 단계별 색을 쓴다.")]
        [SerializeField] private Material rawMaterial;
        [SerializeField] private Material goodMaterial;
        [SerializeField] private Material burntMaterial;
        [SerializeField] private Color rawColor = new Color(0.93f, 0.85f, 0.75f);
        [SerializeField] private Color goodColor = new Color(0.79f, 0.54f, 0.24f);
        [SerializeField] private Color burntColor = new Color(0.25f, 0.15f, 0.08f);

        public float BlendSeconds => blendSeconds;
        public float GoodFrom => goodFrom;
        public float BurntFrom => burntFrom;
        public float GaugeSeconds => gaugeSeconds;

        public Doneness Evaluate(float cookSeconds)
        {
            if (cookSeconds < goodFrom) return Doneness.Raw;
            return cookSeconds < burntFrom ? Doneness.Good : Doneness.Burnt;
        }

        public Material MaterialOf(Doneness doneness) => doneness switch
        {
            Doneness.Raw => rawMaterial,
            Doneness.Good => goodMaterial,
            _ => burntMaterial,
        };

        public Color ColorOf(Doneness doneness) => doneness switch
        {
            Doneness.Raw => rawColor,
            Doneness.Good => goodColor,
            _ => burntColor,
        };
    }
}
