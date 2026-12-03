// 화면 가운데 조준점과 아래쪽 조작 안내 문구를 보여 주는 플레이어 HUD
using TMPro;
using UnityEngine;

namespace Dosirak.Player
{
    public class PlayerHud : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private PlayerController controller;
        [SerializeField] private GameObject crosshair;
        [SerializeField] private TMP_Text prompt;
        [SerializeField] private GameObject promptPanel;

        private void LateUpdate()
        {
            // 커서를 풀어 둔 동안에는 조준점과 안내를 숨긴다.
            var active = controller.IsActive;
            crosshair.SetActive(active);
            var text = active ? interactor.Prompt : "";
            promptPanel.SetActive(text.Length > 0);
            if (prompt.text != text) prompt.text = text;
        }
    }
}
