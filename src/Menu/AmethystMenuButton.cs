using Il2CppInterop.Runtime.Attributes;
using UnityEngine;

namespace Amethyst;

public sealed class AmethystMenuButton : MonoBehaviour
{
	private const float W = 140f;

	private const float H = 44f;

	private static float _hover;

	private static float _x = -1f;

	private static float _y = -1f;

	private static bool _loaded;

	private bool _grabbing;

	private bool _dragging;

	private Vector2 _grab;

	private Vector2 _down;

	private static float _menuAt = -99f;

	private static bool _atMenu;

	private static MainMenuManager _menuMgr;

	private static GUIStyle _label;

	[HideFromIl2Cpp]
	internal static bool AtMainMenu()
	{
		float unscaledTime = Time.unscaledTime;
		if ((Object)(object)_menuMgr != (Object)null)
		{
			try
			{
				if (((Component)_menuMgr).gameObject.activeInHierarchy)
				{
					_atMenu = true;
					return true;
				}
			}
			catch
			{
			}
			_menuMgr = null;
		}
		if (unscaledTime - _menuAt < 0.4f)
		{
			return _atMenu;
		}
		_menuAt = unscaledTime;
		try
		{
			_menuMgr = Object.FindObjectOfType<MainMenuManager>();
			_atMenu = (Object)(object)_menuMgr != (Object)null;
		}
		catch
		{
			_atMenu = false;
		}
		return _atMenu;
	}

	[HideFromIl2Cpp]
	private static void EnsurePos()
	{
		if (!_loaded)
		{
			_loaded = true;
			_x = AmethystConfig.MenuButtonX.Value;
			_y = AmethystConfig.MenuButtonY.Value;
		}
	}

	[HideFromIl2Cpp]
	private static Rect Box()
	{
		EnsurePos();
		if (_x >= 0f && _y >= 0f)
		{
			return new Rect(_x, _y, W, H);
		}
		return new Rect(22f, ((Object)(object)DestroyableSingleton<HudManager>.Instance == (Object)null) ? 112f : 70f, W, H);
	}

	[HideFromIl2Cpp]
	private static bool Visible()
	{
		if (AmethystMenu.Rebinding)
		{
			return false;
		}
		if (!AmethystPlatform.IsAndroid && !AmethystConfig.MenuButton.Value)
		{
			return false;
		}
		if (!((Object)(object)DestroyableSingleton<HudManager>.Instance != (Object)null))
		{
			return AtMainMenu();
		}
		return true;
	}

	[HideFromIl2Cpp]
	private static bool ReadPointer(out Vector2 gui, out bool down, out bool held, out bool up)
	{
		down = (held = (up = false));
		Vector2 val = Input.mousePosition;
		bool result;
		if (Input.touchCount > 0)
		{
			Touch touch = Input.GetTouch(0);
			val = touch.position;
			down = (int)touch.phase == 0;
			up = (int)touch.phase == 3 || (int)touch.phase == 4;
			held = down || (int)touch.phase == 1 || (int)touch.phase == 2;
			result = true;
		}
		else
		{
			down = Input.GetMouseButtonDown(0);
			up = Input.GetMouseButtonUp(0);
			held = Input.GetMouseButton(0);
			result = down | up | held;
		}
		gui = new Vector2(val.x, (float)Screen.height - val.y);
		return result;
	}

	public void Update()
	{
		int token = AmethystPerfProbe.Begin(8);
		try
		{
			UpdateInner();
		}
		finally
		{
			AmethystPerfProbe.End(token, 8);
		}
	}

	[HideFromIl2Cpp]
	public void UpdateInner()
	{
		if (!Visible())
		{
			_grabbing = false;
			_dragging = false;
			return;
		}
		if (AmethystMenu.Opened)
		{
			_grabbing = false;
			_dragging = false;
			return;
		}
		ReadPointer(out var gui, out var down, out var held, out var up);
		Rect val = Box();
		if (down && val.Contains(gui))
		{
			_grabbing = true;
			_dragging = false;
			_grab = gui - new Vector2(val.x, val.y);
			_down = gui;
		}
		else
		{
			if (!_grabbing)
			{
				return;
			}
			if (up)
			{
				if (!_dragging && val.Contains(gui))
				{
					AmethystMenu.ToggleRequest = true;
				}
				else if (_dragging)
				{
					AmethystConfig.MenuButtonX.Value = _x;
					AmethystConfig.MenuButtonY.Value = _y;
				}
				_grabbing = false;
				_dragging = false;
				return;
			}
			if (!held)
			{
				_grabbing = false;
				_dragging = false;
				return;
			}
			if (!_dragging)
			{
				Vector2 val2 = gui - _down;
				if (val2.sqrMagnitude > 64f)
				{
					_dragging = true;
				}
			}
			if (_dragging)
			{
				_x = Mathf.Clamp(gui.x - _grab.x, 2f, (float)Screen.width - W - 2f);
				_y = Mathf.Clamp(gui.y - _grab.y, 2f, (float)Screen.height - H - 2f);
			}
		}
	}

	[HideFromIl2Cpp]
	internal static void DrawGui()
	{
		if (!Visible() || AmethystMenu.Opened)
		{
			return;
		}
		Rect rect = Box();
		Event current = Event.current;
		bool hover = current != null && rect.Contains(current.mousePosition);
		if (current != null && (current.type == EventType.MouseDown || current.type == EventType.MouseUp || current.type == EventType.MouseDrag) && rect.Contains(current.mousePosition))
		{
			current.Use();
		}
		if (current == null || current.type != EventType.Repaint) return;
        _hover = Mathf.MoveTowards(_hover, hover ? 1f : 0f, Time.unscaledDeltaTime * 9f);
        Color accent = Color.Lerp(AmethystStyle.Accent, Color.white, .24f);
        AmethystStyle.FillRounded(new Rect(rect.x, rect.y + 3, W, H), new Color(0, 0, 0, .28f), 20);
        AmethystStyle.FillRounded(rect, Color.Lerp(new Color(.058f, .055f, .105f, .96f), accent, _hover * .19f), 20);
        AmethystStyle.StrokeRounded(rect, new Color(accent.r, accent.g, accent.b, .32f + .48f * _hover), 20, 1);
        float center = rect.y + H / 2;
        float size = 10 + 2 * _hover;
        for (int i = -10; i <= 10; i++)
        {
            float half = size * (1 - Mathf.Abs(i) / 11f);
            AmethystStyle.Fill(new Rect(rect.x + 22 - half, center + i, half, 1), Color.Lerp(Color.white, accent, (i + 10) / 20f));
            AmethystStyle.Fill(new Rect(rect.x + 22, center + i, half, 1), Color.Lerp(accent, AmethystStyle.Accent, (i + 10) / 20f));
        }
        if (_label == null)
        {
            _label = new GUIStyle { alignment = TextAnchor.MiddleLeft, fontSize = 16, fontStyle = FontStyle.Bold };
            _label.normal.textColor = Color.white;
            AmethystFont.ApplyTo(_label);
        }
        GUI.Label(new Rect(rect.x + 39, rect.y, W - 48, H), "Amethyst", _label);
    }
}
