// 왼쪽 클릭으로 1개씩 꺼내 주고, 꺼낸 것을 다시 받을 수 있는 대상의 인터페이스
using Dosirak.Cooking;
using Dosirak.Data;

namespace Dosirak.Interaction
{
    public interface IPieceSource
    {
        // 다음에 꺼낼 것의 종류. 꺼낼 것이 없으면 null.
        ItemData NextKind { get; }

        // tool은 손에 든 물건(주걱, 봉투 등)이다. 맨손이면 null.
        bool CanTake(Item tool);

        Item TakeOne(Item tool);

        // 꺼냈던 것을 다시 넣을 수 있는지 (봉지에 가라아게, 더미에 빈 보울).
        bool CanReturn(Item item);

        void Return(Item item);
    }
}
