using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Menyediakan pembacaan input pointer, tap, dan hold terpusat untuk seluruh objek gameplay.
    /// </summary>
    public static class GameplayInput
    {
#if ENABLE_INPUT_SYSTEM
        public static Key PrimaryKey = Key.Z;
        public static Key SecondaryKey = Key.X;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        public static KeyCode LegacyPrimaryKey = KeyCode.Z;
        public static KeyCode LegacySecondaryKey = KeyCode.X;
#endif
        public static bool AllowMouseButtons = true;

        private static int lastConsumedTapFrame = -1;

        /// <summary>
        /// Mengembalikan true jika ada input tap pada frame ini yang belum dikonsumsi oleh note lain.
        /// </summary>
        public static bool HasUnconsumedTapThisFrame()
        {
            return lastConsumedTapFrame != Time.frameCount && IsTapPressedThisFrame();
        }

        /// <summary>
        /// Menandai input tap pada frame saat ini sudah dikonsumsi agar note bertumpuk tidak ikut terpukul.
        /// </summary>
        public static void ConsumeTapThisFrame()
        {
            lastConsumedTapFrame = Time.frameCount;
        }

        /// <summary>
        /// Membaca posisi kursor pointer di layar dalam koordinat piksel.
        /// </summary>
        public static Vector2 GetPointerScreenPosition()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                return Mouse.current.position.ReadValue();
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.mousePosition;
#else
            return Vector2.zero;
#endif
        }

        /// <summary>
        /// Mengonversi posisi kursor pointer layar ke posisi world pada bidang targetZ.
        /// </summary>
        public static bool TryGetPointerWorldPosition(Camera cam, float targetZ, out Vector3 worldPosition)
        {
            if (cam == null)
            {
                cam = Camera.main;
            }

            if (cam == null)
            {
                worldPosition = Vector3.zero;
                return false;
            }

            Vector2 screenPosition = GetPointerScreenPosition();
            float depth = Mathf.Abs(cam.transform.position.z - targetZ);
            worldPosition = cam.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, depth));
            worldPosition.z = targetZ;
            return true;
        }

        /// <summary>
        /// Mendeteksi apakah tombol tap (Z, X, atau klik kiri mouse) baru ditekan pada frame ini.
        /// </summary>
        public static bool IsTapPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (IsKeyPressedThisFrame(keyboard, PrimaryKey) || IsKeyPressedThisFrame(keyboard, SecondaryKey))
                {
                    return true;
                }
            }

            if (AllowMouseButtons && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(LegacyPrimaryKey) || Input.GetKeyDown(LegacySecondaryKey))
            {
                return true;
            }

            if (AllowMouseButtons && Input.GetMouseButtonDown(0))
            {
                return true;
            }
#endif
            return false;
        }

        /// <summary>
        /// Mendeteksi apakah tombol hold (Z, X, atau klik kiri mouse) sedang ditahan.
        /// </summary>
        public static bool IsHoldPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (IsKeyHeld(keyboard, PrimaryKey) || IsKeyHeld(keyboard, SecondaryKey))
                {
                    return true;
                }
            }

            if (AllowMouseButtons && Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKey(LegacyPrimaryKey) || Input.GetKey(LegacySecondaryKey))
            {
                return true;
            }

            if (AllowMouseButtons && Input.GetMouseButton(0))
            {
                return true;
            }
#endif
            return false;
        }

#if ENABLE_INPUT_SYSTEM
        private static bool IsKeyPressedThisFrame(Keyboard keyboard, Key key)
        {
            if (key == Key.None)
            {
                return false;
            }

            KeyControl control = keyboard[key];
            return control != null && control.wasPressedThisFrame;
        }

        private static bool IsKeyHeld(Keyboard keyboard, Key key)
        {
            if (key == Key.None)
            {
                return false;
            }

            KeyControl control = keyboard[key];
            return control != null && control.isPressed;
        }
#endif
    }
}
