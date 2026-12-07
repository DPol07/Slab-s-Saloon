using SlabsSaloon.Table;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SlabsSaloon.Player
{
    /// <summary>
    /// Simple first-person explorer for the saloon prototype.
    /// WASD move, mouse look, Shift sprint, 1-7 sit at a seat, any move key to stand, Esc frees the cursor.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("References")]
        public Transform cameraPivot;
        public CardTable table;

        [Header("Movement")]
        public float walkSpeed = 2.4f;
        public float sprintSpeed = 4.2f;
        public float gravity = -9.81f;

        [Header("Look")]
        public float lookSensitivity = 0.08f;
        public float minPitch = -80f;
        public float maxPitch = 80f;

        [Header("Eye heights")]
        public float standingEyeHeight = 1.65f;
        public float seatedEyeHeight = 1.2f;

        [Header("UI")]
        public bool showHelp = true;

        CharacterController _controller;
        float _yaw;
        float _pitch;
        float _verticalVelocity;
        int _seatIndex = -1;
        bool _cursorLocked;
        float _eyeHeight;

        public bool IsSeated => _seatIndex >= 0;

        void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _yaw = transform.eulerAngles.y;
            if (cameraPivot != null)
            {
                float x = cameraPivot.localEulerAngles.x;
                _pitch = x > 180f ? x - 360f : x;
            }
            _eyeHeight = standingEyeHeight;
        }

        void Start() => SetCursorLocked(true);

        void OnDisable() => SetCursorLocked(false);

        void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null) return;

            if (keyboard.escapeKey.wasPressedThisFrame) SetCursorLocked(false);
            else if (!_cursorLocked && mouse != null && mouse.leftButton.wasPressedThisFrame) SetCursorLocked(true);

            if (keyboard.hKey.wasPressedThisFrame) showHelp = !showHelp;

            for (int i = 0; i < CardTable.MaxSeats; i++)
            {
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame) SitAt(i);
            }

            Vector2 look = Vector2.zero;
            if (_cursorLocked && mouse != null) look = mouse.delta.ReadValue() * lookSensitivity;
            _yaw += look.x;
            _pitch = Mathf.Clamp(_pitch - look.y, minPitch, maxPitch);

            Vector2 move = Vector2.zero;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) move.y += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) move.y -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) move.x += 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) move.x -= 1f;

            if (IsSeated && move.sqrMagnitude > 0f) StandUp();

            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
                Vector3 lp = cameraPivot.localPosition;
                float targetEye = IsSeated ? seatedEyeHeight : standingEyeHeight;
                _eyeHeight = Mathf.Lerp(_eyeHeight, targetEye, 1f - Mathf.Exp(-12f * Time.deltaTime));
                cameraPivot.localPosition = new Vector3(lp.x, _eyeHeight, lp.z);
            }

            if (IsSeated) return;

            bool sprint = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            Vector3 planar = transform.right * move.x + transform.forward * move.y;
            if (planar.sqrMagnitude > 1f) planar.Normalize();
            planar *= sprint ? sprintSpeed : walkSpeed;

            if (_controller.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -1f;
            _verticalVelocity += gravity * Time.deltaTime;

            _controller.Move((planar + Vector3.up * _verticalVelocity) * Time.deltaTime);
        }

        public void SitAt(int index)
        {
            var seat = table != null ? table.GetSeat(index) : null;
            if (seat == null || seat.seatView == null) return;

            _controller.enabled = false;
            Vector3 eye = seat.seatView.position;
            transform.position = new Vector3(eye.x, eye.y - seatedEyeHeight, eye.z);
            _eyeHeight = seatedEyeHeight;

            Vector3 e = seat.seatView.rotation.eulerAngles;
            _yaw = e.y;
            _pitch = e.x > 180f ? e.x - 360f : e.x;
            _seatIndex = index;
        }

        public void StandUp()
        {
            var seat = table != null ? table.GetSeat(_seatIndex) : null;
            _seatIndex = -1;
            if (seat != null && seat.standPoint != null)
            {
                transform.position = seat.standPoint.position;
            }
            _controller.enabled = true;
            _verticalVelocity = 0f;
        }

        void SetCursorLocked(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        GUIStyle _style;

        void OnGUI()
        {
            if (!showHelp) return;
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };
                _style.normal.textColor = new Color(1f, 0.92f, 0.75f);
            }
            string seatText = IsSeated ? $"Seated at seat {_seatIndex + 1}  ·  " : "";
            string text = seatText + "<b>WASD</b> move  ·  <b>Mouse</b> look  ·  <b>Shift</b> sprint  ·  <b>1–7</b> sit at seat  ·  <b>Esc</b> free cursor  ·  <b>H</b> hide help";
            var rect = new Rect(16, Screen.height - 36, Screen.width - 32, 24);
            var shadow = new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height);
            var c = _style.normal.textColor;
            _style.normal.textColor = new Color(0, 0, 0, 0.8f);
            GUI.Label(shadow, text, _style);
            _style.normal.textColor = c;
            GUI.Label(rect, text, _style);
        }
    }
}
