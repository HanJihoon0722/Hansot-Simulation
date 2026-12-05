// 조준하면 설명 패널에 보일 내용을 스스로 채우는 대상의 인터페이스
namespace Dosirak.Interaction
{
    public interface IInfoSource
    {
        // 참이면 자기 아래에 걸린 물건을 조준해도 자기가 설명한다 (튀김기 칸에 걸린 바구니).
        bool CoversHeldItems => false;

        void Describe(InfoSheet sheet);
    }
}
