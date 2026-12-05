using Il2CppInterop.Runtime.Attributes;
using UnityEngine;

namespace Amethyst;

public sealed class AmethystMenuButton : MonoBehaviour
{
	private const float W = 140f;

	private const float H = 44f;

	private GUIStyle _label;

	private float _pressAt = -1f;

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

	private static void EnsurePos()
	{
		if (!_loaded)
		{
			_loaded = true;
			_x = AmethystConfig.MenuButtonX.Value;
			_y = AmethystConfig.MenuButtonY.Value;
		}
	}

	private static Rect Box()
	{
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		EnsurePos();
		if (_x >= 0f && _y >= 0f)
		{
			return new Rect(_x, _y, 140f, 44f);
		}
		return new Rect(22f, ((Object)(object)DestroyableSingleton<HudManager>.Instance == (Object)null) ? 112f : 70f, 140f, 44f);
	}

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

	private static bool ReadPointer(out Vector2 gui, out bool down, out bool held, out bool up)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Invalid comparison between Unknown and I4
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Invalid comparison between Unknown and I4
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Invalid comparison between Unknown and I4
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Invalid comparison between Unknown and I4
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Invalid comparison between Unknown and I4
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

	public void UpdateInner()
	{
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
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
					_pressAt = Time.unscaledTime;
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
				_x = Mathf.Clamp(gui.x - _grab.x, 2f, (float)Screen.width - 140f - 2f);
				_y = Mathf.Clamp(gui.y - _grab.y, 2f, (float)Screen.height - 44f - 2f);
			}
		}
	}

	[HideFromIl2Cpp]
	internal void DrawGui()
	{
		int token = AmethystPerfProbe.Begin(20);
		try
		{
			DrawGuiInner();
		}
		finally
		{
			AmethystPerfProbe.End(token, 20);
		}
	}

	private void DrawGuiInner()
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Invalid comparison between Unknown and I4
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_023f: Unknown result type (might be due to invalid IL or missing references)
		//IL_026b: Unknown result type (might be due to invalid IL or missing references)
		//IL_027d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0287: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		if (!Visible() || (int)Event.current.type != 7)
		{
			return;
		}
		EnsureStyles();
		bool opened = AmethystMenu.Opened;
		Rect r = Box();
		if (AmethystMenu.Opened)
		{
			return;
		}
		bool num = _dragging || r.Contains(Event.current.mousePosition);
		bool num2 = opened || _dragging;
		float num3 = 0f;
		if (_pressAt >= 0f)
		{
			num3 = 1f - Mathf.Clamp01((Time.unscaledTime - _pressAt) / 0.16f);
			if (num3 <= 0f)
			{
				_pressAt = -1f;
			}
		}
		AmethystStyle.Halo(new Rect(r.x - 3f, r.y + 4f, r.width + 6f, r.height + 8f), A(Color.black, 0.55f), 4, 10);
		Color val = (num2 ? new Color(0.1f, 0.105f, 0.12f, 0.97f) : new Color(0.045f, 0.047f, 0.057f, 0.96f));
		if (num)
		{
			val = new Color(val.r + 0.03f,  val.g + 0.03f,  val.b + 0.035f,  0.98f);
		}
		if (num3 > 0f)
		{
			val = Color.Lerp(val, Color.black, 0.25f * num3);
		}
		AmethystStyle.FillRounded(r, val, 4);
		AmethystStyle.Fill(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, 1f), A(Color.white, 0.1f));
		AmethystStyle.Fill(new Rect(r.x + 1f, r.yMax - 2f, r.width - 2f, 1f), A(Color.black, 0.35f));
		string text = AmethystText.T("Menu");
		Rect val2 = default(Rect);
		val2 = new Rect(r.x,  r.y,  r.width,  r.height);
		GUI.color = A(Color.black, 0.55f);
		GUI.Label(new Rect(val2.x, val2.y + 1f, val2.width, val2.height), text, _label);
		GUI.color = Color.white;
		GUI.Label(val2, text, _label);
	}

	private static Color A(Color c, float a)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		return new Color(c.r, c.g, c.b, a);
	}

	private void EnsureStyles()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Expected O, but got Unknown
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		if (_label == null)
		{
			_label = new GUIStyle(GUI.skin.label)
			{
				alignment = (TextAnchor)4,
				fontStyle = (FontStyle)1,
				fontSize = 17
			};
			AmethystFont.ApplyTo(_label);
			_label.normal.textColor = Color.white;
		}
	}
}
