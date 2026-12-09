using UnityEngine;
using WildBond.Core;

namespace WildBond.Player
{
    /// <summary>
    /// Third-person character movement: camera-relative walking/running, jumping, gravity.
    /// Input comes from keyboard (editor testing) or the on-screen touch controls (phone).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Transform cameraYawSource;
        public float walkSpeed = 4.2f;
        public float runSpeed = 7.5f;
        public float rotationSpeed = 12f;
        public float jumpSpeed = 8f;
        public float gravity = -24f;

        private CharacterController controller;
        private float verticalVelocity;
        private bool jumpWasDown;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        private void Update()
        {
            Vector2 keyboard = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            bool fromJoystick = VirtualInput.Move.sqrMagnitude > keyboard.sqrMagnitude;
            Vector2 input = Vector2.ClampMagnitude(fromJoystick ? VirtualInput.Move : keyboard, 1f);

            float yaw = cameraYawSource != null ? cameraYawSource.eulerAngles.y : transform.eulerAngles.y;
            Quaternion yawRotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 moveDirection = yawRotation * new Vector3(input.x, 0f, input.y);
            if (moveDirection.sqrMagnitude > 1f) moveDirection.Normalize();

            bool running = Input.GetKey(KeyCode.LeftShift) ||
                           (fromJoystick && VirtualInput.Move.magnitude > 0.92f);
            float speed = running ? runSpeed : walkSpeed;

            if (moveDirection.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
                float t = 1f - Mathf.Exp(-rotationSpeed * Time.deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, t);
            }

            bool grounded = controller.isGrounded;
            if (grounded && verticalVelocity < 0f) verticalVelocity = -2f;

            bool jumpDown = Input.GetKey(KeyCode.Space) || VirtualInput.JumpQueued;
            if (grounded && jumpDown && !jumpWasDown) verticalVelocity = jumpSpeed;
            jumpWasDown = jumpDown;
            VirtualInput.JumpQueued = false;

            verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = moveDirection * speed + Vector3.up * verticalVelocity;
            controller.Move(velocity * Time.deltaTime);
        }
    }
}
