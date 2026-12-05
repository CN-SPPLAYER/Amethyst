using System;
using HarmonyLib;
using UnityEngine;

namespace Amethyst.Patches;

[HarmonyPatch]
internal static class AmethystLoginBoard
{
    internal const float BoardZ = 590f;
    private const float LiftSeconds = 2.6f;
    private const float OnlineDelay = 0.1f;

    internal static bool Covering => _board != null && !_done;

    private static GameObject _board;
    private static SpriteRenderer _boardRenderer;
    private static float _startY;
    private static float _travel;
    private static bool _lifting;
    private static bool _done;
    private static bool _played;
    private static float _onlineAt;
    private static SignInStatusComponent _status;

    [HarmonyPatch(typeof(SignInStatusComponent), "SetOnline")]
    [HarmonyPostfix]
    private static void SetOnline_Postfix()
    {
        _onlineAt = Time.unscaledTime + OnlineDelay;
    }

    [HarmonyPatch(typeof(MainMenuManager), "Start")]
    [HarmonyPostfix]
    private static void Start_Postfix()
    {
        _lifting = false;

        if (_done || _played)
        {
            _done = true;
            HideVanillaCover();
            Despawn();
            return;
        }

        EnsureBoard();
        _played = _board != null;
    }

    [HarmonyPatch(typeof(MainMenuManager), "LateUpdate")]
    [HarmonyPostfix]
    private static void LateUpdate_Postfix()
    {
        if (_done) return;

        if (_board == null && !_lifting) EnsureBoard();

        if (!_lifting)
        {
            if (!SignedIn()) return;
            _lifting = true;
        }

        Lift();
    }

    private static bool SignedIn()
    {
        bool eosReady = false;
        try
        {
            EOSManager eos = EOSManager.Instance;
            eosReady = eos != null && eos.HasFinishedLoginFlow();
        }
        catch (Exception)
        {
            eosReady = false;
        }

        if (eosReady) return true;
        if (_onlineAt > 0f && Time.unscaledTime >= _onlineAt) return true;

        try
        {
            if (_status == null) _status = UnityEngine.Object.FindObjectOfType<SignInStatusComponent>();
            if (_status == null) return false;

            SpriteRenderer sprite = _status.statusSprite;
            return sprite != null && sprite.sprite != null
                   && _status.onlineSprite != null && sprite.sprite == _status.onlineSprite;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static void EnsureBoard()
    {
        if (_board != null) return;

        try
        {
            Camera cam = ResolveCamera();
            if (cam == null) return;

            _board = new GameObject("AmethystLoginBoard");
            _boardRenderer = _board.AddComponent<SpriteRenderer>();
            _boardRenderer.sprite = CoverSprite(out Color tint);
            _boardRenderer.color = tint;

            Vector3 center = new Vector3(cam.transform.position.x, cam.transform.position.y, BoardZ);
            _board.transform.position = center;

            float height = ViewHeight(cam);
            float width = height * cam.aspect;
            Vector2 size = _boardRenderer.sprite != null ? _boardRenderer.sprite.bounds.size : Vector2.one;
            if (size.x > 0f && size.y > 0f)
            {
                float k = Mathf.Max(width / size.x, height / size.y);
                _board.transform.localScale = new Vector3(k, k, 1f);
            }

            _startY = center.y;
            _travel = height * 1.3f;
            _played = true;
                    }
        catch (Exception)
        {
            _board = null;
            _boardRenderer = null;
        }
    }

    private static Camera ResolveCamera()
    {
        Camera cam = Camera.main;
        if (cam != null) return cam;

        Camera[] all = Camera.allCameras;
        if (all != null)
        {
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null) return all[i];
        }

        return UnityEngine.Object.FindObjectOfType<Camera>();
    }

    private static Sprite CoverSprite(out Color tint)
    {
        tint = Color.white;

        try
        {
            GameObject source = GameObject.Find("BackgroundTexture");
            if (source != null)
            {
                SpriteRenderer renderer = source.GetComponent<SpriteRenderer>()
                                         ?? source.GetComponentInChildren<SpriteRenderer>(true);
                if (renderer != null)
                {
                    renderer.enabled = false;
                    if (renderer.sprite != null)
                    {
                        Color color = renderer.color;
                        tint = new Color(color.r, color.g, color.b, 1f);
                        return renderer.sprite;
                    }
                }
            }
        }
        catch (Exception)
        {
            tint = Color.white;
        }

        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixel(0, 0, new Color32(18, 20, 27, 255));
        texture.Apply();

        tint = Color.white;
        return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
    }

    private static float ViewHeight(Camera cam)
    {
        if (cam.orthographic) return cam.orthographicSize * 2f;

        float dist = Mathf.Abs(BoardZ - cam.transform.position.z);
        return 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
    }

    private static void Lift()
    {
        if (_board == null) { _done = true; return; }

        float speed = _travel / LiftSeconds;
        Vector3 position = _board.transform.position;
        position.y += speed * Time.deltaTime;
        _board.transform.position = position;

        if (position.y - _startY >= _travel)
        {
            _done = true;
            Despawn();
                    }
    }

    private static void HideVanillaCover()
    {
        try
        {
            GameObject source = GameObject.Find("BackgroundTexture");
            if (source == null) return;
            if (source.activeSelf) source.SetActive(false);
        }
        catch (Exception)
        {
            return;
        }
    }

    private static void Despawn()
    {
        try
        {
            if (_board != null) UnityEngine.Object.Destroy(_board);
        }
        catch (Exception)
        {
            _board = null;
        }

        _board = null;
        _boardRenderer = null;
    }
}
