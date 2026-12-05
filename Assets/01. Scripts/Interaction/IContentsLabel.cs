// 조준하면 오른쪽 패널에 내용물의 아이콘과 이름을 보여 주는 대상(택배 상자)의 인터페이스
using UnityEngine;

namespace Dosirak.Interaction
{
    public interface IContentsLabel
    {
        string ContentsName { get; }

        // 없으면 null.
        Texture2D ContentsIcon { get; }
    }
}
