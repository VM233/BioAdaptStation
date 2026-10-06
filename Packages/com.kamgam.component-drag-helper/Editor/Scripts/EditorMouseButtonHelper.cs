using System;
using System.Runtime.InteropServices;
using UnityEditor;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Kamgam.ComponentDragHelper
{
    public class EditorMouseButtonHelper
    {
#if UNITY_EDITOR_WIN
        // Windows P/Invoke
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

#elif UNITY_EDITOR_OSX
        // macOS NSEvent method signatures
        [DllImport("/System/Library/Frameworks/AppKit.framework/AppKit")]
        private static extern IntPtr objc_getClass(string className);

        [DllImport("/System/Library/Frameworks/AppKit.framework/AppKit")]
        private static extern IntPtr class_getClassMethod(IntPtr cls, IntPtr selector);

        [DllImport("/System/Library/Frameworks/AppKit.framework/AppKit")]
        private static extern IntPtr sel_registerName(string name);

        [DllImport("/System/Library/Frameworks/AppKit.framework/AppKit")]
        private static extern IntPtr objc_msgSend(IntPtr receiver, IntPtr selector);
#endif

        public static bool IsValid = false;
        public static bool IsLeftButtonPressed;
        public static bool IsRightButtonPressed;

        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            EditorApplication.update += onEditorUpdate;
            IsValid = false;
        }

        private static void onEditorUpdate()
        {
            bool button0State = false;
            bool button1State = false;
            
            try
            {
#if UNITY_EDITOR_WIN
                // Windows: Use GetAsyncKeyState
                button0State = (GetAsyncKeyState(0x01) & 0x8000) != 0; // left
                button1State = (GetAsyncKeyState(0x02) & 0x8000) != 0; // right
#elif UNITY_EDITOR_OSX
                // macOS: Use NSEvent pressedMouseButtons
                IntPtr nsEventClass = objc_getClass("NSEvent");
                IntPtr selector = sel_registerName("pressedMouseButtons");
                IntPtr pressedButtonsPtr = objc_msgSend(nsEventClass, selector);
                uint pressedButtons = (uint)pressedButtonsPtr.ToInt64();
                button0State = (pressedButtons & (1u << 0)) != 0; // left
                button1State = (pressedButtons & (1u << 1)) != 0; // right
#endif
                IsValid = true;
            }
            catch
            {
                IsValid = false;
                
                // Fallback: event polling failed
#if ENABLE_INPUT_SYSTEM
                // Notice that the state only changes from true to false after a drag after the mouse was moved.
                // Still better than nothing though.
                if (Mouse.current != null)
                {
                    button0State = Mouse.current.leftButton.isPressed;
                    button1State = Mouse.current.rightButton.isPressed;
                    IsValid = true;
                }
#endif
            }

            IsLeftButtonPressed = button0State;
            IsRightButtonPressed = button1State;
        }
    }
}