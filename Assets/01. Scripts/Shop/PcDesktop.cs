// 가게 PC 화면. 켜면 카메라가 모니터 앞으로 다가가고, 잠깐 부팅한 뒤 앱 아이콘이 있는 바탕화면을 띄운다
using System.Collections.Generic;
using Dosirak.Data;
using Dosirak.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Dosirak.Shop
{
    public class PcDesktop : MonoBehaviour
    {
        private enum State { Off, ZoomIn, Boot, Desktop, ZoomOut }

        [SerializeField] private InputActionAsset actions;
        [SerializeField] private PlayerController controller;
        [SerializeField] private Camera cam;
        [SerializeField] private ShopWindow window;
        [Header("시점")]
        [Tooltip("모니터 화면 가운데. 앞(z)이 화면 안쪽을 본다.")]
        [SerializeField] private Transform viewAnchor;
        [Tooltip("모니터 화면의 가로, 세로(m).")]
        [SerializeField] private Vector2 screenSize = new Vector2(0.5f, 0.3f);
        [Tooltip("다가간 뒤 모니터 화면이 게임 화면에서 차지하는 비율.")]
        [SerializeField] private float fill = 0.85f;
        [SerializeField] private float zoomSeconds = 0.6f;
        [Header("화면")]
        [Tooltip("모니터 화면 자리에 맞춰 놓는 UI 영역. 부팅 화면과 바탕화면, 앱 창이 이 안에 있다.")]
        [SerializeField] private RectTransform screen;
        [SerializeField] private GameObject boot;
        [Tooltip("Filled Horizontal 로딩 막대.")]
        [SerializeField] private Image bootBar;
        [SerializeField] private float bootSeconds = 0.9f;
        [SerializeField] private GameObject desktop;
        [Header("앱")]
        [SerializeField] private Button ingredientApp;
        [SerializeField] private string ingredientTitle = "재료 주문";
        [SerializeField] private List<ShopCategory> ingredientCategories = new List<ShopCategory> { ShopCategory.Ingredient };
        [SerializeField] private Button shopApp;
        [SerializeField] private string shopTitle = "상점";
        [SerializeField] private List<ShopCategory> shopCategories = new List<ShopCategory> { ShopCategory.Equipment, ShopCategory.Interior, ShopCategory.Finish };

        private InputAction closeMenu;
        private State state;
        private float timer;
        // 켜기 전 카메라 자리. 끄면 여기로 돌아간 뒤 로컬 자리를 되돌린다.
        private Vector3 homePosition;
        private Quaternion homeRotation;
        private Vector3 localPosition;
        private Quaternion localRotation;
        private Vector3 viewPosition;
        private Quaternion viewRotation;

        private void Awake()
        {
            closeMenu = actions.FindActionMap("Player", true).FindAction("CloseMenu", true);
            screen.gameObject.SetActive(false);
            ingredientApp.onClick.AddListener(() => window.Open(ingredientTitle, ingredientCategories));
            shopApp.onClick.AddListener(() => window.Open(shopTitle, shopCategories));
        }

        public void Open()
        {
            if (state != State.Off) return;
            controller.MenuOpen = true;
            var t = cam.transform;
            localPosition = t.localPosition;
            localRotation = t.localRotation;
            homePosition = t.position;
            homeRotation = t.rotation;
            viewRotation = viewAnchor.rotation;
            viewPosition = viewAnchor.position - viewAnchor.forward * ViewDistance();
            Begin(State.ZoomIn);
        }

        private void Update()
        {
            switch (state)
            {
                case State.ZoomIn:
                    if (Move(homePosition, homeRotation, viewPosition, viewRotation)) StartBoot();
                    break;
                case State.Boot:
                    timer += Time.deltaTime;
                    bootBar.fillAmount = Mathf.Clamp01(timer / bootSeconds);
                    if (timer >= bootSeconds)
                    {
                        boot.SetActive(false);
                        desktop.SetActive(true);
                        state = State.Desktop;
                    }
                    else if (closeMenu.WasPressedThisFrame()) TurnOff();
                    break;
                case State.Desktop:
                    if (!closeMenu.WasPressedThisFrame()) break;
                    if (window.IsOpen) window.Close();
                    else TurnOff();
                    break;
                case State.ZoomOut:
                    if (!Move(viewPosition, viewRotation, homePosition, homeRotation)) break;
                    cam.transform.localPosition = localPosition;
                    cam.transform.localRotation = localRotation;
                    controller.MenuOpen = false;
                    state = State.Off;
                    break;
            }
        }

        // 모니터 화면이 가로와 세로 모두 fill 안에 들어오는 거리.
        private float ViewDistance()
        {
            var halfV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            var halfH = halfV * cam.aspect;
            return Mathf.Max(screenSize.y * 0.5f / halfV, screenSize.x * 0.5f / halfH) / fill;
        }

        private void Begin(State next)
        {
            state = next;
            timer = 0f;
        }

        // 부드럽게 출발하고 멈추며 옮긴다. 다 옮겼으면 true.
        private bool Move(Vector3 fromPosition, Quaternion fromRotation, Vector3 toPosition, Quaternion toRotation)
        {
            timer += zoomSeconds > 0f ? Time.deltaTime / zoomSeconds : 1f;
            var s = Mathf.SmoothStep(0f, 1f, timer);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(fromPosition, toPosition, s), Quaternion.Slerp(fromRotation, toRotation, s));
            return timer >= 1f;
        }

        private void StartBoot()
        {
            FitScreen();
            screen.gameObject.SetActive(true);
            boot.SetActive(true);
            desktop.SetActive(false);
            bootBar.fillAmount = 0f;
            Begin(State.Boot);
        }

        private void TurnOff()
        {
            if (window.IsOpen) window.Close();
            screen.gameObject.SetActive(false);
            Begin(State.ZoomOut);
        }

        // 모니터 화면 네 모서리를 화면 좌표로 바꿔 UI 영역을 그 자리에 맞춘다.
        private void FitScreen()
        {
            var parent = (RectTransform)screen.parent;
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            for (var i = 0; i < 4; i++)
            {
                var corner = viewAnchor.position
                    + viewAnchor.right * (screenSize.x * ((i & 1) == 0 ? -0.5f : 0.5f))
                    + viewAnchor.up * (screenSize.y * ((i & 2) == 0 ? -0.5f : 0.5f));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, cam.WorldToScreenPoint(corner), null, out var local);
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }
            screen.anchorMin = screen.anchorMax = screen.pivot = new Vector2(0.5f, 0.5f);
            screen.anchoredPosition = (min + max) * 0.5f;
            screen.sizeDelta = max - min;
        }
    }
}
