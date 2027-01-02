using System;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Amethyst;

internal static class AmethystLiquidGlass
{
    private const int SurfaceLayer = 31;
    private const string AssetName = "LiquidGlass.shader";
    private const string ResourcePrefix = "Amethyst.Resources.LiquidGlass.liquidglass-";
    private const float PanelRadius = 24f;
    private const float PanelBlur = 26f;
    private const float PanelReadability = 0.92f;
    private static AssetBundle bundle;
    private static Shader shader;
    private static Material material;
    private static Camera overlayCamera;
    private static GameObject cameraObject;
    private static GameObject surfaceObject;
    private static SpriteRenderer surface;
    private static Sprite quad;
    private static bool failed;
    private static bool active;
    private static Vector2 pointer = new(0.5f, 0.5f);
    private static Vector2 response;
    private static Vector2 velocity;
    private static float lastSyncAt = -1f;

    internal static bool Active => active;

    private static void Ensure()
    {
        if (material != null || failed) return;
        try
        {
            string resource = ResourcePrefix + (AmethystPlatform.IsAndroid ? "android" : "win") + ".bundle";
            byte[] data = AmethystExternalResources.LoadBytes(string.Empty, resource);
            if (data == null || data.Length == 0) throw new InvalidOperationException("missing glass bundle");
            bundle = AssetBundle.LoadFromMemory((Il2CppStructArray<byte>)data);
            if (bundle == null) throw new InvalidOperationException("glass bundle failed to load");
            shader = bundle.LoadAsset(AssetName, Il2CppType.Of<Shader>())?.TryCast<Shader>();
            if (shader == null) throw new InvalidOperationException("glass shader missing");
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            material.SetFloat("_ShadowPadding", 2f);
            material.SetFloat("_TintStrength", 0f);
            material.SetFloat("_BevelWidth", 14f);
            material.SetFloat("_LensDepth", 20f);
            material.SetFloat("_Dispersion", 0.020f);
            material.SetFloat("_Highlight", 1.15f);
            material.SetFloat("_Readability", PanelReadability);
            material.SetFloat("_CornerRadius", PanelRadius);
            material.SetFloat("_Blur", PanelBlur);
            material.SetColor("_SolidTint", new Color(0.022f, 0.042f, 0.075f, 1f));
            material.SetVector("_PointerUV", new Vector4(0.5f, 0.5f, 0f, 0f));
            material.SetFloat("_Interaction", 0f);
            material.SetFloat("_Press", 0f);

            Texture2D white = Texture2D.whiteTexture;
            quad = Sprite.Create(white, new Rect(0f, 0f, white.width, white.height), new Vector2(0.5f, 0.5f), white.width, 0, SpriteMeshType.FullRect);
            quad.hideFlags = HideFlags.HideAndDontSave;

            cameraObject = new GameObject("AmethystGlassCamera");
            Object.DontDestroyOnLoad(cameraObject);
            overlayCamera = cameraObject.AddComponent<Camera>();
            overlayCamera.depth = 32000f;
            overlayCamera.clearFlags = CameraClearFlags.Depth;
            overlayCamera.cullingMask = 1 << SurfaceLayer;
            overlayCamera.orthographic = true;
            overlayCamera.nearClipPlane = 0.1f;
            overlayCamera.farClipPlane = 20f;
            overlayCamera.allowHDR = false;
            overlayCamera.allowMSAA = false;
            overlayCamera.useOcclusionCulling = false;
            overlayCamera.transform.position = new Vector3(0f, 0f, -10f);

            surfaceObject = new GameObject("AmethystGlassSurface");
            surfaceObject.layer = SurfaceLayer;
            surfaceObject.transform.SetParent(cameraObject.transform, false);
            surfaceObject.transform.localPosition = new Vector3(0f, 0f, 10f);
            surface = surfaceObject.AddComponent<SpriteRenderer>();
            surface.sprite = quad;
            surface.sharedMaterial = material;
            surface.enabled = false;
            overlayCamera.enabled = false;
        }
        catch (Exception error)
        {
            failed = true;
            active = false;
            AmethystPlugin.Logger?.LogWarning("[LiquidGlass] " + error.Message);
            try { if (cameraObject != null) Object.Destroy(cameraObject); } catch { }
            cameraObject = null;
            overlayCamera = null;
            surfaceObject = null;
            surface = null;
        }
    }

    internal static void Sync(bool want, Rect screenRect)
    {
        if (!want || !AmethystGlassStyle.Enabled)
        {
            Hide();
            return;
        }

        Ensure();
        if (failed || material == null || surface == null || overlayCamera == null) return;
        if (screenRect.width < 2f || screenRect.height < 2f || Screen.width < 2 || Screen.height < 2)
        {
            Hide();
            return;
        }

        try
        {
            overlayCamera.orthographicSize = Screen.height * 0.5f;
            overlayCamera.transform.position = new Vector3(0f, 0f, -10f);
            surface.transform.localPosition = new Vector3(0f, 0f, 10f);
            surface.transform.localScale = new Vector3(screenRect.width, screenRect.height, 1f);
            surface.transform.position = new Vector3(screenRect.center.x - Screen.width * 0.5f, Screen.height * 0.5f - screenRect.center.y, 0f);
            float fade = Mathf.Clamp01(screenRect.height > 2f ? 1f : 0f);
            surface.color = new Color(1f, 1f, 1f, fade);
            if (!overlayCamera.enabled) overlayCamera.enabled = true;
            if (!surface.enabled) surface.enabled = true;
            active = true;

            Vector2 mouseGui = new(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            bool hover = screenRect.Contains(mouseGui);
            Vector2 targetPointer = pointer;
            if (hover)
            {
                targetPointer.x = Mathf.Clamp01((mouseGui.x - screenRect.x) / screenRect.width);
                targetPointer.y = Mathf.Clamp01(1f - (mouseGui.y - screenRect.y) / screenRect.height);
            }
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f || dt > 0.1f) dt = 0.016f;
            if (lastSyncAt != Time.unscaledTime)
            {
                lastSyncAt = Time.unscaledTime;
                pointer = Vector2.Lerp(pointer, targetPointer, 1f - Mathf.Exp(-26f * dt));
                Vector2 target = new(hover ? 1f : 0f, hover && Input.GetMouseButton(0) ? 1f : 0f);
                response = Vector2.SmoothDamp(response, target, ref velocity, 0.075f, Mathf.Infinity, dt);
            }
            float interact = Mathf.Clamp01(response.x);
            float press = Mathf.Clamp01(response.y);
            material.SetVector("_PointerUV", new Vector4(pointer.x, pointer.y, 0f, 0f));
            material.SetFloat("_Interaction", interact);
            material.SetFloat("_Press", press);
            material.SetVector("_Motion", new Vector4((pointer.x - 0.5f) * 0.04f * interact, (pointer.y - 0.5f) * 0.04f * interact, 0f, 0f));
            material.SetVector("_Stretch", new Vector4(0.018f * interact - 0.028f * press, 0.04f * interact - 0.085f * press, 0f, 0f));
        }
        catch (Exception error)
        {
            failed = true;
            active = false;
            AmethystPlugin.Logger?.LogWarning("[LiquidGlass] " + error.Message);
            Hide();
        }
    }

    internal static void Hide()
    {
        active = false;
        if (overlayCamera != null) overlayCamera.enabled = false;
        if (surface != null) surface.enabled = false;
        response = Vector2.zero;
        velocity = Vector2.zero;
        pointer = new Vector2(0.5f, 0.5f);
        if (material != null)
        {
            try
            {
                material.SetFloat("_Interaction", 0f);
                material.SetFloat("_Press", 0f);
                material.SetVector("_PointerUV", new Vector4(0.5f, 0.5f, 0f, 0f));
            }
            catch { }
        }
    }
}
