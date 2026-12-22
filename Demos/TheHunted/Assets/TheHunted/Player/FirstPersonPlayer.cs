using UnityEngine;
using UnityEngine.InputSystem;

namespace TheHunted
{
    /// <summary>First-person walking, running, crouching and looking, with a flashlight on F.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonPlayer : MonoBehaviour
    {
        public Transform Head;
        public Light Flashlight;
        public float WalkSpeed = 2.2f;
        public float RunSpeed = 4.5f;
        public float CrouchSpeed = 1.1f;
        public float LookSensitivity = 0.08f;
        public float StandHeight = 1.8f;
        public float CrouchHeight = 1.0f;

        // Metres per second squared.
        private const float Gravity = -9.81f;

        // How quickly the body eases between standing and crouching height.
        private const float CrouchEase = 8f;

        // The eyes sit this far below the top of the body.
        private const float EyeDrop = 0.12f;

        private CharacterController body;
        private float pitch;
        private float fallSpeed;

        private void Awake()
        {
            body = GetComponent<CharacterController>();
            LockCursor(true);
        }

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keys == null || mouse == null)
            {
                return;
            }

            if (keys.escapeKey.wasPressedThisFrame)
            {
                LockCursor(false);
            }
            else if (mouse.leftButton.wasPressedThisFrame)
            {
                LockCursor(true);
            }

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Look(mouse.delta.ReadValue());
            }

            bool crouching = keys.leftCtrlKey.isPressed || keys.cKey.isPressed;
            Crouch(crouching);
            Move(keys, crouching);

            if (keys.fKey.wasPressedThisFrame && Flashlight != null)
            {
                Flashlight.enabled = !Flashlight.enabled;
            }
        }

        private void Look(Vector2 delta)
        {
            transform.Rotate(0f, delta.x * LookSensitivity, 0f);
            pitch = Mathf.Clamp(pitch - delta.y * LookSensitivity, -85f, 85f);
            Head.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }

        private void Move(Keyboard keys, bool crouching)
        {
            Vector3 input = new Vector3(Axis(keys.dKey.isPressed, keys.aKey.isPressed), 0f, Axis(keys.wKey.isPressed, keys.sKey.isPressed));
            float speed = crouching ? CrouchSpeed : keys.leftShiftKey.isPressed ? RunSpeed : WalkSpeed;
            Vector3 walk = transform.TransformDirection(Vector3.ClampMagnitude(input, 1f)) * speed;

            if (body.isGrounded && fallSpeed < 0f)
            {
                fallSpeed = -1f;
            }

            fallSpeed += Gravity * Time.deltaTime;
            body.Move((walk + Vector3.up * fallSpeed) * Time.deltaTime);
        }

        // Eases the body's height, keeping the feet on the floor and the eyes near the top.
        private void Crouch(bool crouching)
        {
            float height = Mathf.Lerp(body.height, crouching ? CrouchHeight : StandHeight, CrouchEase * Time.deltaTime);
            body.height = height;
            body.center = new Vector3(0f, height / 2f, 0f);
            Head.localPosition = new Vector3(0f, height - EyeDrop, 0f);
        }

        private static float Axis(bool positive, bool negative)
        {
            return (positive ? 1f : 0f) - (negative ? 1f : 0f);
        }

        private static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
