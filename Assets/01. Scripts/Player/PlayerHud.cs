// 화면 가운데 조준점과 F 길게 누르기 게이지, 오른쪽 위 가진 돈을 보여 주는 플레이어 HUD. 조작 안내는 설명 패널(InfoPanel)이 맡는다
using Dosirak.Shop;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dosirak.Player
{
    public class PlayerHud : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private PlayerController controller;
        [SerializeField] private GameObject crosshair;
        // 조준점 둘레에서 시계 방향으로 차는 원형 게이지(Image, Filled Radial 360).
        [SerializeField] private Image carryGauge;
        [SerializeField] private Wallet wallet;
        [SerializeField] private TMP_Text money;

        private void LateUpdate()
        {
            // 커서를 풀어 둔 동안에는 조준점을 숨긴다.
            var active = controller.IsActive;
            crosshair.SetActive(active);
            if (carryGauge != null)
            {
                var progress = active ? interactor.CarryProgress : 0f;
                carryGauge.gameObject.SetActive(progress > 0f);
                carryGauge.fillAmount = progress;
            }
            if (wallet == null) return;
            var moneyText = Wallet.Format(wallet.Money);
            if (money.text != moneyText) money.text = moneyText;
        }
    }
}
