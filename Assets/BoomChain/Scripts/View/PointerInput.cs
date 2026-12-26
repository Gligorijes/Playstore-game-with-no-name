using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace BoomChain.View
{
    public struct PointerState
    {
        public bool Down;           // primary pointer (mouse or first touch) is held
        public bool Pressed;        // primary pointer went down this frame
        public bool Released;       // primary pointer went up this frame
        public Vector2 Position;

        // Second finger (touch screens only): used for pinch-zoom and two-finger pan.
        public int TouchCount;      // active fingers seen this frame (0/1/2)
        public bool SecondDown;
        public bool SecondPressed;
        public bool SecondReleased;
        public Vector2 SecondPosition;
    }

    /// <summary>
    /// Unified pointer input: mouse, first touch and (for pinch/pan) a second touch, plus mouse
    /// wheel scrolling and Escape. Works with the legacy Input Manager or the new Input System.
    /// </summary>
    public static class PointerInput
    {
        public static PointerState Poll()
        {
            PointerState s = new PointerState();
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount > 0)
            {
                Touch primary = Input.GetTouch(0);
                s.Position = primary.position;
                s.Down = primary.phase != TouchPhase.Ended && primary.phase != TouchPhase.Canceled;
                s.Pressed = primary.phase == TouchPhase.Began;
                s.Released = primary.phase == TouchPhase.Ended || primary.phase == TouchPhase.Canceled;
                s.TouchCount = 1;
                if (Input.touchCount > 1)
                {
                    Touch second = Input.GetTouch(1);
                    s.SecondPosition = second.position;
                    s.SecondDown = second.phase != TouchPhase.Ended && second.phase != TouchPhase.Canceled;
                    s.SecondPressed = second.phase == TouchPhase.Began;
                    s.SecondReleased = second.phase == TouchPhase.Ended || second.phase == TouchPhase.Canceled;
                    if (s.SecondDown) s.TouchCount = 2;
                }
                return s;
            }
            s.Position = Input.mousePosition;
            s.Down = Input.GetMouseButton(0);
            s.Pressed = Input.GetMouseButtonDown(0);
            s.Released = Input.GetMouseButtonUp(0);
            return s;
#elif ENABLE_INPUT_SYSTEM
            Touchscreen touch = Touchscreen.current;
            if (touch != null)
            {
                bool firstFound = false;
                for (int i = 0; i < touch.touches.Count; i++)
                {
                    TouchControl t = touch.touches[i];
                    bool active = t.press.isPressed || t.press.wasPressedThisFrame || t.press.wasReleasedThisFrame;
                    if (!active) continue;
                    if (!firstFound)
                    {
                        firstFound = true;
                        s.Position = t.position.ReadValue();
                        s.Down = t.press.isPressed;
                        s.Pressed = t.press.wasPressedThisFrame;
                        s.Released = t.press.wasReleasedThisFrame;
                        s.TouchCount = 1;
                    }
                    else
                    {
                        s.SecondPosition = t.position.ReadValue();
                        s.SecondDown = t.press.isPressed;
                        s.SecondPressed = t.press.wasPressedThisFrame;
                        s.SecondReleased = t.press.wasReleasedThisFrame;
                        if (s.SecondDown) s.TouchCount = 2;
                        break;
                    }
                }
                if (firstFound) return s;
            }
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                s.Position = mouse.position.ReadValue();
                s.Down = mouse.leftButton.isPressed;
                s.Pressed = mouse.leftButton.wasPressedThisFrame;
                s.Released = mouse.leftButton.wasReleasedThisFrame;
            }
            return s;
#else
            s.Position = Input.mousePosition;
            s.Down = Input.GetMouseButton(0);
            s.Pressed = Input.GetMouseButtonDown(0);
            s.Released = Input.GetMouseButtonUp(0);
            return s;
#endif
        }

        /// <summary>Escape (desktop) / Back (Android): pause/unpause in a run, close a page in the menu.</summary>
        public static bool EscapePressed()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#elif ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        /// <summary>Mouse wheel: positive = zoom in. Zero on touch devices without a wheel.</summary>
        public static float GetScroll()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Mouse.current != null ? Mouse.current.scroll.ReadValue().y / 120f : 0f;
#else
            return Input.mouseScrollDelta.y;
#endif
        }
    }
}
