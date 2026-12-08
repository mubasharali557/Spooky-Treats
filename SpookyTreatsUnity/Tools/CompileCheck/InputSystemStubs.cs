// Stubs for the new Input System package, used when checking with -define:ENABLE_INPUT_SYSTEM.
#if ENABLE_INPUT_SYSTEM
namespace UnityEngine.InputSystem
{
    namespace Controls { public class ButtonControl { public bool wasPressedThisFrame => false; } }
    public class Keyboard { public static Keyboard current => null; public Controls.ButtonControl escapeKey => null; }
}
namespace UnityEngine.InputSystem.UI
{
    public class InputSystemUIInputModule : UnityEngine.EventSystems.BaseInputModule { }
}
#endif
