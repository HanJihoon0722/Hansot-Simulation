// 1인칭 이동(걷기, 달리기, 점프, 앉기), 시선 회전, 커서 잠금을 처리하는 플레이어 컴포넌트
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dosirak.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private Transform cameraRoot;
        [SerializeField] private float moveSpeed = 3f;
        [SerializeField] private float sprintSpeed = 5f;
        [SerializeField] private float crouchSpeed = 1.5f;
        [SerializeField] private float lookSensitivity = 0.1f;
        [SerializeField] private float gravity = -9.81f;
        [SerializeField] private float jumpHeight = 0.6f;
        // 서 있을 때와 앉았을 때의 키. 눈높이는 키와 함께 내려가고, 머리 위와의 차이(standHeight - standEyeHeight)는 그대로다.
        [SerializeField] private float standHeight = 1.8f;
        [SerializeField] private float crouchHeight = 1.1f;
        [SerializeField] private float standEyeHeight = 1.65f;
        // 앉고 일어서는 속도(m/s).
        [SerializeField] private float crouchTransitionSpeed = 4f;

        private CharacterController controller;
        private InputActionMap map;
        private InputAction move;
        private InputAction look;
        private InputAction toggleCursor;
        private InputAction sprint;
        private InputAction jump;
        private InputAction crouch;
        private float pitch;
        private float verticalSpeed;
        private float height;

        public bool IsActive => Cursor.lockState == CursorLockMode.Locked;
        // 켜져 있는 동안 마우스로 시선을 돌리지 않는다. 기구를 마우스로 돌리는 동안 쓴다.
        public bool LookLocked { get; set; }
        // 구매 창 같은 메뉴가 열려 있는 동안 커서를 풀어 두고, Tab으로 다시 잠그지 않는다.
        public bool MenuOpen
        {
            get => menuOpen;
            set
            {
                menuOpen = value;
                SetCursorLocked(!value);
            }
        }

        private bool menuOpen;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            map = actions.FindActionMap("Player", true);
            move = map.FindAction("Move", true);
            look = map.FindAction("Look", true);
            toggleCursor = map.FindAction("ToggleCursor", true);
            sprint = map.FindAction("Sprint", true);
            jump = map.FindAction("Jump", true);
            crouch = map.FindAction("Crouch", true);
            height = standHeight;
        }

        private void OnEnable()
        {
            map.Enable();
            SetCursorLocked(true);
        }

        private void OnDisable()
        {
            map.Disable();
            SetCursorLocked(false);
        }

        private void Update()
        {
            if (!menuOpen && toggleCursor.WasPressedThisFrame()) SetCursorLocked(!IsActive);
            if (!IsActive) return;

            var lookDelta = LookLocked ? Vector2.zero : look.ReadValue<Vector2>() * lookSensitivity;
            transform.Rotate(0f, lookDelta.x, 0f);
            pitch = Mathf.Clamp(pitch - lookDelta.y, -85f, 85f);
            cameraRoot.localEulerAngles = new Vector3(pitch, 0f, 0f);

            // 앉기 키를 떼도 머리 위가 막혀 있으면 일어서지 않는다.
            var crouching = crouch.IsPressed() || (height < standHeight && !CanStand());
            height = Mathf.MoveTowards(height, crouching ? crouchHeight : standHeight, crouchTransitionSpeed * Time.deltaTime);
            controller.height = height;
            controller.center = new Vector3(0f, height * 0.5f, 0f);
            cameraRoot.localPosition = new Vector3(0f, height - (standHeight - standEyeHeight), 0f);

            var input = move.ReadValue<Vector2>();
            var speed = crouching ? crouchSpeed : sprint.IsPressed() ? sprintSpeed : moveSpeed;
            var velocity = (transform.right * input.x + transform.forward * input.y) * speed;
            if (controller.isGrounded)
            {
                verticalSpeed = -1f;
                if (jump.WasPressedThisFrame() && !crouching) verticalSpeed = Mathf.Sqrt(-2f * gravity * jumpHeight);
            }
            else verticalSpeed += gravity * Time.deltaTime;
            velocity.y = verticalSpeed;
            controller.Move(velocity * Time.deltaTime);
        }

        // 지금 키에서 서 있는 키까지 머리 위 공간이 비어 있는지. 플레이어 자신은 Ignore Raycast 층이라 검사에 잡히지 않는다.
        private bool CanStand()
        {
            var radius = controller.radius;
            var from = transform.position + Vector3.up * (height - radius);
            return !Physics.SphereCast(from, radius * 0.95f, Vector3.up, out _, standHeight - height, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
