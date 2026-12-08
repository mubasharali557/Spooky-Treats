// Signature-only stand-ins for the parts of the Unity API the game uses, so every runtime script can be
// type-checked with plain Roslyn (C# 9, like Unity) on a machine without Unity. Bodies are dummies:
// this assembly is compiled, never run. Signatures mirror Unity 2022.3 / Unity 6.
#pragma warning disable CS0067, CS0626, CS0660, CS0661, CS1998
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
        public string name { get; set; }
        public static void Destroy(Object o) { }
        public static void DestroyImmediate(Object o) { }
        public static T[] FindObjectsByType<T>(FindObjectsSortMode m) where T : Object => null;
        public static void DontDestroyOnLoad(Object o) { }
        public static T FindFirstObjectByType<T>() where T : Object => default;
        public static bool operator ==(Object a, Object b) => true;
        public static bool operator !=(Object a, Object b) => false;
        public static implicit operator bool(Object o) => true;
    }

    public enum FindObjectsSortMode { None, InstanceID }

    public class Component : Object
    {
        public GameObject gameObject => null;
        public Transform transform => null;
        public string tag { get; set; }
        public T GetComponent<T>() => default;
        public T GetComponentInChildren<T>() => default;
        public T GetComponentInParent<T>() => default;
    }

    public class Behaviour : Component { public bool enabled { get; set; } public bool isActiveAndEnabled => true; }

    public class Coroutine { }
    public class YieldInstruction { }
    public sealed class WaitForSeconds : YieldInstruction { public WaitForSeconds(float s) { } }

    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(IEnumerator routine) => null;
        public void StopCoroutine(Coroutine c) { }
        public void StopCoroutine(string name) { }
        public void StopAllCoroutines() { }
    }

    public sealed class GameObject : Object
    {
        public GameObject(string name) { }
        public GameObject(string name, params Type[] components) { }
        public T AddComponent<T>() where T : Component => default;
        public T GetComponent<T>() => default;
        public T GetComponentInChildren<T>() => default;
        public Transform transform => null;
        public int layer { get; set; }
        public string tag { get; set; }
        public void SetActive(bool v) { }
    }

    public class Transform : Component, IEnumerable
    {
        public Vector3 position { get; set; }
        public Vector3 localPosition { get; set; }
        public Vector3 localScale { get; set; }
        public Quaternion localRotation { get; set; }
        public Transform parent { get; set; }
        public int childCount => 0;
        public void SetParent(Transform p, bool worldPositionStays) { }
        public void SetParent(Transform p) { }
        public void SetAsLastSibling() { }
        public void SetAsFirstSibling() { }
        public void SetSiblingIndex(int i) { }
        public int GetSiblingIndex() => 0;
        public Transform Find(string n) => null;
        public Transform GetChild(int i) => null;
        public Vector3 TransformPoint(Vector3 p) => p;
        public bool IsChildOf(Transform t) => true;
        public Vector3 InverseTransformPoint(Vector3 p) => p;
        public IEnumerator GetEnumerator() => null;
    }

    public sealed class RectTransform : Transform
    {
        public Vector2 anchorMin { get; set; }
        public Vector2 anchorMax { get; set; }
        public Vector2 pivot { get; set; }
        public Vector2 anchoredPosition { get; set; }
        public Vector2 sizeDelta { get; set; }
        public Vector2 offsetMin { get; set; }
        public Vector2 offsetMax { get; set; }
        public Rect rect => default;
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => default;
        public static Vector2 one => default;
        public static Vector2 up => default;
        public static Vector2 down => default;
        public static Vector2 left => default;
        public static Vector2 right => default;
        public float magnitude => 0;
        public float sqrMagnitude => 0;
        public Vector2 normalized => default;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a;
        public static Vector2 LerpUnclamped(Vector2 a, Vector2 b, float t) => a;
        public static float Distance(Vector2 a, Vector2 b) => 0;
        public static float Dot(Vector2 a, Vector2 b) => 0;
        public static Vector2 operator +(Vector2 a, Vector2 b) => a;
        public static Vector2 operator -(Vector2 a, Vector2 b) => a;
        public static Vector2 operator -(Vector2 a) => a;
        public static Vector2 operator *(Vector2 a, float k) => a;
        public static Vector2 operator *(float k, Vector2 a) => a;
        public static Vector2 operator /(Vector2 a, float k) => a;
        public static bool operator ==(Vector2 a, Vector2 b) => true;
        public static bool operator !=(Vector2 a, Vector2 b) => false;
        public static implicit operator Vector3(Vector2 v) => default;
        public static implicit operator Vector2(Vector3 v) => default;
        public override bool Equals(object o) => false;
        public override int GetHashCode() => 0;
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) { this.x = x; this.y = y; z = 0; }
        public static Vector3 zero => default;
        public static Vector3 one => default;
        public static Vector3 up => default;
        public static Vector3 right => default;
        public static Vector3 forward => default;
        public float magnitude => 0;
        public Vector3 normalized => default;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a;
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) => a;
        public static Vector3 Scale(Vector3 a, Vector3 b) => a;
        public static float Distance(Vector3 a, Vector3 b) => 0;
        public static Vector3 operator +(Vector3 a, Vector3 b) => a;
        public static Vector3 operator -(Vector3 a, Vector3 b) => a;
        public static Vector3 operator -(Vector3 a) => a;
        public static Vector3 operator *(Vector3 a, float k) => a;
        public static Vector3 operator *(float k, Vector3 a) => a;
        public static Vector3 operator /(Vector3 a, float k) => a;
        public static bool operator ==(Vector3 a, Vector3 b) => true;
        public static bool operator !=(Vector3 a, Vector3 b) => false;
        public override bool Equals(object o) => false;
        public override int GetHashCode() => 0;
    }

    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Vector4 zero => default;
    }

    public struct Quaternion
    {
        public static Quaternion identity => default;
        public static Quaternion Euler(float x, float y, float z) => default;
        public static Quaternion Euler(Vector3 e) => default;
        public Vector3 eulerAngles => default;
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1; }
        public static Color white => default;
        public static Color black => default;
        public static Color clear => default;
        public static Color red => default;
        public static Color yellow => default;
        public static Color Lerp(Color x, Color y, float t) => x;
        public static Color LerpUnclamped(Color x, Color y, float t) => x;
        public static Color HSVToRGB(float h, float s, float v) => default;
        public static Color operator *(Color c, float k) => c;
        public static Color operator *(float k, Color c) => c;
        public static Color operator *(Color x, Color y) => x;
        public static Color operator +(Color x, Color y) => x;
        public static Color operator -(Color x, Color y) => x;
        public static Color operator /(Color c, float k) => c;
        public static bool operator ==(Color a, Color b) => true;
        public static bool operator !=(Color a, Color b) => false;
        public static implicit operator Vector4(Color c) => default;
        public override bool Equals(object o) => false;
        public override int GetHashCode() => 0;
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static implicit operator Color(Color32 c) => default;
        public static implicit operator Color32(Color c) => default;
    }

    public struct Rect
    {
        public Rect(float x, float y, float w, float h) : this() { }
        public float x { get; set; }
        public float y { get; set; }
        public float width { get; set; }
        public float height { get; set; }
        public float xMin { get; set; }
        public float xMax { get; set; }
        public float yMin { get; set; }
        public float yMax { get; set; }
        public Vector2 center { get; set; }
        public Vector2 size { get; set; }
        public static bool operator ==(Rect a, Rect b) => true;
        public static bool operator !=(Rect a, Rect b) => false;
        public override bool Equals(object o) => false;
        public override int GetHashCode() => 0;
    }

    public static class Mathf
    {
        public const float PI = 3.14159274f;
        public const float Deg2Rad = PI / 180f;
        public const float Rad2Deg = 180f / PI;
        public const float Infinity = float.PositiveInfinity;
        public static float Clamp01(float v) => v;
        public static float Clamp(float v, float a, float b) => v;
        public static int Clamp(int v, int a, int b) => v;
        public static float Max(float a, float b) => a;
        public static float Max(params float[] v) => 0;
        public static float Min(float a, float b) => a;
        public static int Max(int a, int b) => a;
        public static int Min(int a, int b) => a;
        public static float Abs(float v) => v;
        public static int Abs(int v) => v;
        public static float Sign(float v) => v;
        public static float Sqrt(float v) => v;
        public static float Sin(float v) => v;
        public static float Cos(float v) => v;
        public static float Tan(float v) => v;
        public static float Atan2(float y, float x) => y;
        public static float Pow(float a, float b) => a;
        public static float Exp(float v) => v;
        public static float Log(float v) => v;
        public static float Floor(float v) => v;
        public static float Ceil(float v) => v;
        public static float Round(float v) => v;
        public static int FloorToInt(float v) => 0;
        public static int CeilToInt(float v) => 0;
        public static int RoundToInt(float v) => 0;
        public static float Lerp(float a, float b, float t) => a;
        public static float LerpUnclamped(float a, float b, float t) => a;
        public static float InverseLerp(float a, float b, float v) => a;
        public static float Repeat(float t, float len) => t;
        public static float PingPong(float t, float len) => t;
        public static float SmoothStep(float from, float to, float t) => t;
        public static float MoveTowards(float a, float b, float d) => a;
        public static float PerlinNoise(float x, float y) => 0;
    }

    public static class Random
    {
        public static float value => 0;
        public static float Range(float a, float b) => a;
        public static int Range(int a, int b) => a;
        public static Vector2 insideUnitCircle => default;
        public static void InitState(int seed) { }
    }

    public static class Time
    {
        public static float deltaTime => 0;
        public static float unscaledDeltaTime => 0;
        public static float time => 0;
        public static float unscaledTime => 0;
        public static float timeScale { get; set; }
        public static int frameCount => 0;
    }

    public static class SleepTimeout { public const int NeverSleep = -1; public const int SystemSetting = -2; }

    public enum ScreenOrientation { Portrait = 1, PortraitUpsideDown = 2, LandscapeLeft = 3, LandscapeRight = 4, AutoRotation = 5 }

    public static class Screen
    {
        public static int width => 0;
        public static int height => 0;
        public static float dpi => 0;
        public static Rect safeArea => default;
        public static int sleepTimeout { get; set; }
        public static ScreenOrientation orientation { get; set; }
        public static bool autorotateToPortrait { get; set; }
        public static bool autorotateToPortraitUpsideDown { get; set; }
        public static bool autorotateToLandscapeLeft { get; set; }
        public static bool autorotateToLandscapeRight { get; set; }
    }

    public static class SystemInfo
    {
        public static int systemMemorySize => 0;
        public static int processorCount => 0;
    }

    public static class Handheld
    {
        public static void Vibrate() { }
    }

    public class AndroidJavaObject : System.IDisposable
    {
        public AndroidJavaObject(string className, params object[] args) { }
        public void Call(string methodName, params object[] args) { }
        public T Call<T>(string methodName, params object[] args) => default;
        public T GetStatic<T>(string fieldName) => default;
        public void Dispose() { }
    }

    public class AndroidJavaClass : AndroidJavaObject
    {
        public AndroidJavaClass(string className) : base(className) { }
    }

    public static class Application
    {
        public static int targetFrameRate { get; set; }
        public static string dataPath => "";
        public static bool isPlaying => true;
        public static bool isMobilePlatform => false;
    }

    public enum CameraClearFlags { Skybox = 1, SolidColor = 2, Depth = 3, Nothing = 4 }

    public sealed class Camera : Behaviour
    {
        public static Camera main => null;
        public bool orthographic { get; set; }
        public float orthographicSize { get; set; }
        public CameraClearFlags clearFlags { get; set; }
        public Color backgroundColor { get; set; }
    }

    public sealed class AudioListener : Behaviour { }

    public sealed class AudioClip : Object
    {
        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream) => null;
        public bool SetData(float[] data, int offsetSamples) => true;
        public float length => 0;
    }

    public sealed class AudioSource : Behaviour
    {
        public bool playOnAwake { get; set; }
        public bool loop { get; set; }
        public float volume { get; set; }
        public float pitch { get; set; }
        public AudioClip clip { get; set; }
        public bool isPlaying => false;
        public void Play() { }
        public void Stop() { }
        public void PlayOneShot(AudioClip c) { }
        public void PlayOneShot(AudioClip c, float volumeScale) { }
    }

    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }

    public sealed class Canvas : Behaviour
    {
        public RenderMode renderMode { get; set; }
        public int sortingOrder { get; set; }
        public float scaleFactor { get; set; }
        public static void ForceUpdateCanvases() { }
    }

    public sealed class CanvasGroup : Behaviour
    {
        public float alpha { get; set; }
        public bool blocksRaycasts { get; set; }
        public bool interactable { get; set; }
    }

    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad }

    [AttributeUsage(AttributeTargets.Method)]
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute() { }
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { }
    }

    public static class Resources
    {
        public static T Load<T>(string path) where T : Object => default;
        public static T GetBuiltinResource<T>(string path) where T : Object => default;
    }

    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum VerticalWrapMode { Truncate, Overflow }

    public sealed class Font : Object
    {
        public static Font CreateDynamicFontFromOSFont(string[] names, int size) => null;
        public static Font CreateDynamicFontFromOSFont(string name, int size) => null;
    }

    public static class PlayerPrefs
    {
        public static string GetString(string k, string d) => d;
        public static void SetString(string k, string v) { }
        public static int GetInt(string k, int d) => d;
        public static void SetInt(string k, int v) { }
        public static void DeleteKey(string k) { }
        public static bool HasKey(string k) => false;
        public static void Save() { }
    }

    public static class Debug
    {
        public static void Log(object m) { }
        public static void LogWarning(object m) { }
        public static void LogError(object m) { }
        public static void LogException(Exception e) { }
    }

    public enum KeyCode { Escape = 27, Space = 32 }

    public static class Input { public static bool GetKeyDown(KeyCode k) => false; }

    public static class RectTransformUtility
    {
        public static Vector2 WorldToScreenPoint(Camera cam, Vector3 worldPoint) => default;
        public static bool ScreenPointToLocalPointInRectangle(RectTransform rect, Vector2 screenPoint, Camera cam, out Vector2 localPoint) { localPoint = default; return true; }
    }

    // ---- textures & sprites (used by the procedural painters)
    public enum TextureFormat { RGBA32 }
    public enum TextureWrapMode { Clamp, Repeat }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum SpriteMeshType { FullRect, Tight }

    public class Texture : Object
    {
        public int width => 0;
        public int height => 0;
        public TextureWrapMode wrapMode { get; set; }
        public FilterMode filterMode { get; set; }
    }

    public sealed class Texture2D : Texture
    {
        public Texture2D(int w, int h, TextureFormat f, bool mip) { }
        public void SetPixels(Color[] px) { }
        public Color[] GetPixels() => null;
        public void Apply(bool mips, bool noLongerReadable) { }
        public void Apply() { }
    }

    public sealed class Sprite : Object
    {
        public Texture2D texture => null;
        public Vector4 border => default;
        public Rect rect => default;
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu, uint extrude, SpriteMeshType m, Vector4 border) => null;
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu) => null;
    }
}

namespace UnityEngine.Events
{
    public delegate void UnityAction();
    public delegate void UnityAction<T0>(T0 a);

    public class UnityEvent
    {
        public void AddListener(UnityAction a) { }
        public void RemoveAllListeners() { }
        public void Invoke() { }
    }

    public class UnityEvent<T0>
    {
        public void AddListener(UnityAction<T0> a) { }
    }
}

namespace UnityEngine.EventSystems
{
    public class UIBehaviour : MonoBehaviour
    {
        public virtual bool IsActive() => true;
        protected virtual void OnEnable() { }
        protected virtual void OnDisable() { }
    }

    public class BaseEventData { }

    public class PointerEventData : BaseEventData
    {
        public enum InputButton { Left, Right, Middle }
        public PointerEventData(EventSystem es) { }
        public InputButton button { get; set; }
        public Vector2 position { get; set; }
        public Vector2 delta { get; set; }
        public Camera pressEventCamera => null;
        public Camera enterEventCamera => null;
    }

    public interface IEventSystemHandler { }
    public interface IPointerDownHandler : IEventSystemHandler { void OnPointerDown(PointerEventData e); }
    public interface IPointerUpHandler : IEventSystemHandler { void OnPointerUp(PointerEventData e); }
    public interface IPointerEnterHandler : IEventSystemHandler { void OnPointerEnter(PointerEventData e); }
    public interface IPointerExitHandler : IEventSystemHandler { void OnPointerExit(PointerEventData e); }
    public interface IPointerClickHandler : IEventSystemHandler { void OnPointerClick(PointerEventData e); }
    public interface IDragHandler : IEventSystemHandler { void OnDrag(PointerEventData e); }
    public interface IBeginDragHandler : IEventSystemHandler { void OnBeginDrag(PointerEventData e); }
    public interface IEndDragHandler : IEventSystemHandler { void OnEndDrag(PointerEventData e); }

    public class EventSystem : UIBehaviour
    {
        public static EventSystem current { get; set; }
        public void RaycastAll(PointerEventData e, List<RaycastResult> results) { }
    }

    public struct RaycastResult { public GameObject gameObject; }

    public static class ExecuteEvents
    {
        public delegate void EventFunction<T1>(T1 handler, BaseEventData eventData);
        public static EventFunction<IPointerDownHandler> pointerDownHandler => null;
        public static EventFunction<IPointerUpHandler> pointerUpHandler => null;
        public static EventFunction<IPointerClickHandler> pointerClickHandler => null;
        public static EventFunction<IDragHandler> dragHandler => null;
        public static bool Execute<T>(GameObject target, BaseEventData e, EventFunction<T> f) where T : IEventSystemHandler => true;
        public static GameObject ExecuteHierarchy<T>(GameObject root, BaseEventData e, EventFunction<T> f) where T : IEventSystemHandler => null;
        public static GameObject GetEventHandler<T>(GameObject root) where T : IEventSystemHandler => null;
    }
    public abstract class BaseInputModule : UIBehaviour { }
    public class StandaloneInputModule : BaseInputModule { }
    public abstract class BaseRaycaster : UIBehaviour { }
}

namespace UnityEngine.UI
{
    using UnityEngine.EventSystems;
    using UnityEngine.Events;

    public abstract class Graphic : UIBehaviour
    {
        public virtual Color color { get; set; }
        public virtual bool raycastTarget { get; set; }
        public RectTransform rectTransform => null;
        public Canvas canvas => null;
        public void SetVerticesDirty() { }
    }

    public abstract class MaskableGraphic : Graphic { }

    public class Image : MaskableGraphic
    {
        public enum Type { Simple, Sliced, Tiled, Filled }
        public enum FillMethod { Horizontal, Vertical, Radial90, Radial180, Radial360 }
        public Sprite sprite { get; set; }
        public Type type { get; set; }
        public bool fillCenter { get; set; }
        public bool preserveAspect { get; set; }
        public float fillAmount { get; set; }
        public FillMethod fillMethod { get; set; }
        public void SetNativeSize() { }
    }

    public class Text : MaskableGraphic
    {
        public Font font { get; set; }
        public virtual string text { get; set; }
        public int fontSize { get; set; }
        public FontStyle fontStyle { get; set; }
        public TextAnchor alignment { get; set; }
        public HorizontalWrapMode horizontalOverflow { get; set; }
        public VerticalWrapMode verticalOverflow { get; set; }
        public bool supportRichText { get; set; }
        public bool resizeTextForBestFit { get; set; }
        public float lineSpacing { get; set; }
    }

    public struct Navigation
    {
        public enum Mode { None = 0, Horizontal = 1, Vertical = 2, Automatic = 3, Explicit = 4 }
        public Mode mode { get; set; }
    }

    public class Selectable : UIBehaviour
    {
        public enum Transition { None, ColorTint, SpriteSwap, Animation }
        public bool interactable { get; set; }
        public Graphic targetGraphic { get; set; }
        public Transition transition { get; set; }
        public Navigation navigation { get; set; }
    }

    public class Button : Selectable
    {
        public class ButtonClickedEvent : UnityEvent { }
        public ButtonClickedEvent onClick { get; set; }
    }

    public class Slider : Selectable
    {
        public enum Direction { LeftToRight, RightToLeft, BottomToTop, TopToBottom }
        public class SliderEvent : UnityEvent<float> { }
        public RectTransform fillRect { get; set; }
        public RectTransform handleRect { get; set; }
        public Direction direction { get; set; }
        public float minValue { get; set; }
        public float maxValue { get; set; }
        public bool wholeNumbers { get; set; }
        public float value { get; set; }
        public SliderEvent onValueChanged { get; set; }
        public void SetValueWithoutNotify(float input) { }
    }

    public struct UIVertex
    {
        public Vector3 position;
        public Color32 color;
        public Vector4 uv0;
    }

    public class VertexHelper
    {
        public int currentVertCount => 0;
        public void GetUIVertexStream(List<UIVertex> stream) { }
        public void AddUIVertexTriangleStream(List<UIVertex> verts) { }
        public void Clear() { }
    }

    public interface IMeshModifier { void ModifyMesh(VertexHelper vh); }

    public abstract class BaseMeshEffect : UIBehaviour, IMeshModifier
    {
        public abstract void ModifyMesh(VertexHelper vh);
        protected Graphic graphic => null;
    }

    public class Shadow : BaseMeshEffect
    {
        public Color effectColor { get; set; }
        public Vector2 effectDistance { get; set; }
        public bool useGraphicAlpha { get; set; }
        public override void ModifyMesh(VertexHelper vh) { }
    }

    public class Outline : Shadow { public override void ModifyMesh(VertexHelper vh) { } }

    public class CanvasScaler : UIBehaviour
    {
        public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize, ConstantPhysicalSize }
        public enum ScreenMatchMode { MatchWidthOrHeight, Expand, Shrink }
        public ScaleMode uiScaleMode { get; set; }
        public Vector2 referenceResolution { get; set; }
        public ScreenMatchMode screenMatchMode { get; set; }
        public float matchWidthOrHeight { get; set; }
        public float referencePixelsPerUnit { get; set; }
    }

    public class GraphicRaycaster : BaseRaycaster { }
    public class RectMask2D : UIBehaviour { }

    public class ScrollRect : UIBehaviour, IDragHandler, IBeginDragHandler, IEndDragHandler
    {
        public enum MovementType { Unrestricted, Elastic, Clamped }
        public RectTransform viewport { get; set; }
        public RectTransform content { get; set; }
        public bool horizontal { get; set; }
        public bool vertical { get; set; }
        public MovementType movementType { get; set; }
        public float elasticity { get; set; }
        public bool inertia { get; set; }
        public float decelerationRate { get; set; }
        public float scrollSensitivity { get; set; }
        public float verticalNormalizedPosition { get; set; }
        public void OnDrag(PointerEventData e) { }
        public void OnBeginDrag(PointerEventData e) { }
        public void OnEndDrag(PointerEventData e) { }
    }
}
