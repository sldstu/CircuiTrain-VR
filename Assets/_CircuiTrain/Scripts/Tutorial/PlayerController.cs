using UnityEngine;
using UnityEngine.InputSystem;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// First-person movement for the learner walking around the house: WASD, mouse look, Shift to
    /// sprint. No jumping and no physics props — this is a workplace, not a platformer, and the
    /// walk speed is deliberately slow enough that crossing a room feels like crossing a room.
    ///
    /// <para>The cursor locks when play starts so mouse look works. TAB switches between locked
    /// (crosshair, mouse looks) and free (cursor visible, UI clickable); ESC is the emergency
    /// release. Both are driven by <see cref="MissionInput"/>, which owns the key order — this
    /// component only reports and applies the state.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField]
        [Tooltip("Comfortable indoor walking pace.")]
        private float walkSpeed = 2.5f;

        [SerializeField] private float sprintSpeed = 4.2f;

        [SerializeField]
        [Tooltip("Held against the floor so the controller stays grounded on thresholds.")]
        private float gravity = -12f;

        [Header("Look")]
        [SerializeField] private Transform head;
        [SerializeField] private float lookSensitivity = 0.09f;
        [SerializeField] private float maxPitch = 85f;

        private CharacterController controller;
        private float pitch;
        private float verticalSpeed;

        /// <summary>True while the cursor is captured for mouse look.</summary>
        public bool CursorLocked => Cursor.lockState == CursorLockMode.Locked;

        /// <summary>Locks or frees the cursor. Mouse look and WASD only run while it is locked.</summary>
        public void SetCursorLocked(bool locked)
        {
            LockCursor(locked);
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (head == null)
            {
                var camera = GetComponentInChildren<Camera>();
                head = camera != null ? camera.transform : transform;
            }
        }

        private void Start()
        {
            LockCursor(true);
        }

        private void OnDisable()
        {
            LockCursor(false);
        }

        private void Update()
        {
            if (CursorLocked)
            {
                Look(Mouse.current);
            }

            Move(Keyboard.current);
        }

        private void Look(Mouse mouse)
        {
            if (mouse == null || head == null)
            {
                return;
            }

            Vector2 delta = mouse.delta.ReadValue() * lookSensitivity;
            transform.Rotate(Vector3.up, delta.x, Space.World);

            pitch = Mathf.Clamp(pitch - delta.y, -maxPitch, maxPitch);
            head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void Move(Keyboard keyboard)
        {
            Vector2 input = Vector2.zero;
            bool sprinting = false;

            if (keyboard != null && CursorLocked)
            {
                if (keyboard.wKey.isPressed) input.y += 1f;
                if (keyboard.sKey.isPressed) input.y -= 1f;
                if (keyboard.dKey.isPressed) input.x += 1f;
                if (keyboard.aKey.isPressed) input.x -= 1f;
                sprinting = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            }

            Vector3 direction = transform.right * input.x + transform.forward * input.y;
            if (direction.sqrMagnitude > 1f)
            {
                direction.Normalize();
            }

            verticalSpeed = controller.isGrounded && verticalSpeed < 0f
                ? -2f
                : verticalSpeed + gravity * Time.deltaTime;

            Vector3 velocity = direction * (sprinting ? sprintSpeed : walkSpeed);
            velocity.y = verticalSpeed;
            controller.Move(velocity * Time.deltaTime);
        }

        private static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        /// <summary>Builder-facing setup. Not used at runtime.</summary>
        public void Configure(Transform headTransform)
        {
            head = headTransform;
        }
    }
}
