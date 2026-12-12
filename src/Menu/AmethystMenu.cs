using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Text;
using Amethyst.Patches;
using BepInEx.Configuration;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Attributes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Amethyst;

public sealed class AmethystMenu : MonoBehaviour
{
	private struct TabDef(AmethystIcon icon, string key)
	{
		public AmethystIcon Icon = icon;

		public string Key = key;

		public string Name => AmethystText.T(Key);
	}
	private const float ToggleRowHeight = 34f;
	private const float SliderRowHeight = 50f;

	private static float Rows(int toggles, int sliders = 0)
		=> toggles * ToggleRowHeight + sliders * SliderRowHeight;

	private static readonly TabDef[] Tabs = new TabDef[5]
	{
		new TabDef(AmethystIcon.Home, "TabHome"),
		new TabDef(AmethystIcon.Door, "TabLobby"),
		new TabDef(AmethystIcon.Star, "TabHost"),
		new TabDef(AmethystIcon.Tune, "TabLocal"),
		new TabDef(AmethystIcon.Shield, "TabGuard")
	};

	internal static bool Opened;

	internal static bool ToggleRequest;

	private bool _open;

	private bool _collapsed;

	private int _tab;

	private int _slider;

	private float _menuScaleDraft;

	private bool _menuScaleDraftActive;

	private float _scroll;

	private float _drawScale = 1f;

	private float _scrollPending;

	private float _scrollGoal;

	private int _scrollFrame;

	private float _maxScroll;

	private float _viewH;

	private bool _scrollGrab;

	private float _scrollLastY;

	private bool _scrollMoved;

	private float _h;

	private int _resize;

	private Rect _window;

	private bool _mobileCentered;

	private bool _dragging;

	private Vector2 _dragGrab;

	private bool _built;

	private GUIStyle _windowBg;

	
	private GUIStyle _brand;

	private static readonly StringBuilder _brandBuilder = new StringBuilder(512);

	private GUIStyle _verPill;

	private GUIStyle _tabStyle;

	private GUIStyle _railGroup;

	private GUIStyle _sectionTitle;

	private GUIStyle _cardTitle;

	private GUIStyle _rowLabel;

	private GUIStyle _rowLabelLine;

	private GUIStyle _value;

	private GUIStyle _valueC;

	private GUIStyle _muted;

	private GUIStyle _mutedWrap;

	private GUIStyle _valueWrap;

	private GUIStyle _footer;

	private GUIStyle _btnLabel;

	private GUIStyle _centerMuted;

	private GUIStyle _chevron;

	private GUIStyle _arrow;

	private GUIStyle _smallBtn;

	private GUIStyle _rowName;

	private GUIStyle _rowInfo;

	private GUIStyle _rowSub;

	private GUIStyle _rowSubDot;

	private GUIStyle _invisible;

	private GUIStyle _keyBadge;

	private GUIStyle _star;

	private bool _rebinding;

	private ConfigEntry<KeyCode> _rebindTarget;

	internal static bool Rebinding;

	private bool _menuScaleDragging;

	private float _closeAt;

	private float _fade;

	private float _ax;

	private float _av;

	private int _axFrame;

	private int _press;

	private float _pressAt;

	private float _openAt;

	private float _enterAge;

	private int _openDraws;

	private float _enterClock;

	private float _tabClock;

	private float _titleClock;

	private int _clockFrame;

	private bool _prewarmed;

	private string _titleNow;

	private string _titleOld;

	private float _titleAt;

	private float _tabAnimAt;

	private float _tabLag;

	private float _cascade;

	private int _cardIdx;

	private Color _cardOuter;

	private bool _cardTintOn;

	private Rect _tabHi;

	private bool _tabHiInit;

	private readonly Dictionary<object, float> _pillAnim;

	private readonly Dictionary<object, float> _pillVel;

	private Font _lastBuiltFont;

	private static int _mobile = -1;

	private const int RzL = 1;

	private const int RzR = 2;

	private const int RzT = 4;

	private const int RzB = 8;

	private bool _inScroll;

	private readonly Dictionary<string, bool> _cardCollapsed;

	private readonly HashSet<string> _knownCards;

	private int _cardCols;

	private readonly float[] _cardColY;

	private readonly float[] _cardColX;

	private float _cardColW;

	private bool _cardGridInit;

	private static readonly string[] KickBanVals = new string[2] { "Kick", "Ban" };
	private static readonly string[] AntiCheatVals = new string[4] { "Null", "Kick", "ErrorKick", "Ban" };

	private static string[] _kickBanDisp;
	private static string[] _antiCheatDisp;

	private static string _dispLang;

	private string _homeAbout;

	private string _homeImp;

	private float _homeAboutH;

	private float _homeImpH;

	private float _homeTextW;

	private static readonly Regex ColorTagRx = new Regex("<color=#([0-9A-Fa-f]{6})>", RegexOptions.Compiled);

	private static Vector2 M
	{
		get
		{
			if (Event.current == null)
			{
				return new Vector2(-1f, -1f);
			}
			return Event.current.mousePosition;
		}
	}

	private static bool Mobile
	{
		get
		{
			if (_mobile < 0)
			{
				try
				{
					_mobile = (Application.isMobilePlatform ? 1 : 0);
				}
				catch
				{
					_mobile = 0;
				}
			}
			return _mobile == 1;
		}
	}

	private bool AnimSettled
	{
		get
		{
			if (_closeAt < 0f)
			{
				return _ax >= 0.97f;
			}
			return false;
		}
	}

	private static string[] KickBanDisp
	{
		get
		{
			EnsureDisp();
			return _kickBanDisp;
		}
	}

	private static string[] AntiCheatDisp
	{
		get
		{
			EnsureDisp();
			return _antiCheatDisp;
		}
	}

	public void Update()
	{
		int token = AmethystPerfProbe.Begin(7);
		try
		{
			UpdateInner();
		}
		finally
		{
			AmethystPerfProbe.End(token, 7);
		}
	}

	public void UpdateInner()
	{
		bool flag = (int)AmethystConfig.MenuKey.Value != 0 && Input.GetKeyDown(AmethystConfig.MenuKey.Value) && !AmethystInputGuard.TextInputActive();
		if (!_rebinding & flag)
		{
			if (_open && _closeAt < 0f)
			{
				RequestClose();
			}
			else
			{
				Open();
			}
		}
		if (ToggleRequest)
		{
			ToggleRequest = false;
			if (!_rebinding)
			{
				if (_open && _closeAt < 0f)
				{
					RequestClose();
				}
				else
				{
					Open();
				}
			}
		}
		if (!_rebinding && _open && _closeAt < 0f && Input.GetKeyDown((KeyCode)27))
		{
			RequestClose();
		}
		Opened = _open;
	}

	private static float SmoothSat(float t)
	{
		t = Mathf.Clamp01(t);
		return t * t * (3f - 2f * t);
	}

	private float Ent(float delay, float len)
	{
		if (_enterAge > 50f)
		{
			return 1f;
		}
		float num = 1f - Mathf.Clamp01((_enterAge - delay) / len);
		return 1f - num * num * num;
	}

	private static int RectId(Rect r)
	{
		return (Mathf.RoundToInt(r.x) * 73856093) ^ (Mathf.RoundToInt(r.y) * 19349663) ^ (Mathf.RoundToInt(r.width) * 83492791);
	}

	private float PressK(int id)
	{
		if (_press != id)
		{
			return 1f;
		}
		float num = (Time.unscaledTime - _pressAt) / 0.13f;
		if (num >= 1f)
		{
			_press = 0;
			return 1f;
		}
		return Mathf.Lerp(0.97f, 1f, SmoothSat(num));
	}

	private void Pressed(Rect r, int id)
	{
		Event current = Event.current;
		if (current != null && (int)current.type == 0 && r.Contains(current.mousePosition))
		{
			_press = id;
			_pressAt = Time.unscaledTime;
		}
	}

	[HideFromIl2Cpp]
	internal void DrawGui()
	{
		int token = AmethystPerfProbe.Begin(7);
		try
		{
			DrawGuiInner();
		}
		finally
		{
			AmethystPerfProbe.End(token, 7);
		}
	}

	private void DrawGuiInner()
	{
		if (!_open)
		{
			PrewarmIfNeeded();
			return;
		}
		Build();
		HandleRebindCapture();
		float num = (Mobile ? Mathf.Clamp((float)Screen.height / 850f, 0.8f, 2.4f) : Mathf.Clamp((float)Screen.height / 1080f, 0.72f, 2.1f));
		float value = AmethystConfig.MenuScale.Value;
		float num2 = Mathf.Clamp(num * value, 0.5f, 3.2f);
		Matrix4x4 matrix = GUI.matrix;
		GUI.matrix = Matrix4x4.Scale(new Vector3(num2, num2, 1f));
		_drawScale = num2;
		float num3 = (float)Screen.width / num2;
		float num4 = (float)Screen.height / num2;
		float unscaledTime = Time.unscaledTime;
		if (_openAt >= 0f && _openDraws == 0)
		{
			_openAt = unscaledTime;
			_titleAt = unscaledTime;
			_tabAnimAt = unscaledTime;
		}
		_openDraws++;
		if (_clockFrame != Time.frameCount)
		{
			_clockFrame = Time.frameCount;
			float num5 = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
			if (_openAt >= 0f)
			{
				_enterClock += num5;
			}
			if (_tabAnimAt >= 0f)
			{
				_tabClock += num5;
			}
			_titleClock += num5;
		}
		_enterAge = ((_openAt >= 0f) ? _enterClock : 99f);
		if (_openAt >= 0f && _enterAge >= 1f)
		{
			_openAt = -1f;
		}
		bool flag = _closeAt >= 0f;
		if (_axFrame != Time.frameCount)
		{
			_axFrame = Time.frameCount;
			float num6 = (flag ? 620f : 260f);
			float num7 = (flag ? 52.3f : 17.5f);
			float num8 = (flag ? 0f : 1f);
			float num9 = Time.unscaledDeltaTime;
			if (num9 > 0.05f)
			{
				num9 = 0.05f;
			}
			int num10 = ((!(num9 > 0.02f)) ? 1 : 3);
			float num11 = num9 / (float)num10;
			for (int i = 0; i < num10; i++)
			{
				_av += (num6 * (num8 - _ax) - num7 * _av) * num11;
				_ax += _av * num11;
			}
			if (_ax < 0f)
			{
				_ax = 0f;
			}
		}
		if (flag && (_ax <= 0.02f || unscaledTime - _closeAt > 0.7f))
		{
			_open = false;
			_closeAt = -1f;
			_collapsed = false;
			_ax = 0f;
			_av = 0f;
			GUI.matrix = matrix;
			return;
		}
		float num12 = SmoothSat(Mathf.Clamp01(_ax * 1.35f));
		float num13 = Mathf.Min(_ax, 1.12f);
		float num14 = Mathf.Clamp01(_ax);
		float num15 = (1f - num13) * 26f;
		if (flag)
		{
			num15 = (1f - num13) * 12f;
		}
		float num16 = Mathf.Round(num15);
		float num17 = Mathf.Clamp01(1f - _ax);
		float num18 = (flag ? 0f : (num12 * num17 * num17));
		_fade = num12;
		AmethystStyle.Fill(new Rect(0f, 0f, num3, num4), new Color(0.02f, 0.02f, 0.022f, 0.34f * num14));
		if (Mobile)
		{
			CenterWindow(num3, num4);
		}
		else
		{
			ClampWindow(num3, num4);
			if (num12 >= 1f && AnimSettled)
			{
				HandleResize(num3, num4);
			}
		}
		HandleDrag(num3, num4);
		if (num18 > 0.02f || num12 > 0.02f)
		{
			float num19 = 58f;
			float num20 = (flag ? 1f : (0.935f + 0.065f * num13));
			float num21 = _window.width * num20;
			float num22 = _window.height * num20;
			float num23 = _window.center.x - num21 * 0.5f;
			float num24 = _window.center.y - num22 * 0.5f;
			Rect r = default(Rect);
			r = new Rect(num23 - num19, num24 - num19, num21 + num19 * 2f, num22 + num19 * 2f);
			if (num12 > 0.02f)
			{
				float num25 = _window.center.y + num16 - num22 * 0.5f;
				AmethystStyle.Halo(new Rect(num23 - 40f, num25 - 40f + 12f, num21 + 80f, num22 + 80f), new Color(0f, 0f, 0f, 0.6f * num12), 18, 40);
			}
			if (num18 > 0.02f)
			{
				AmethystStyle.Halo(r, A(AmethystStyle.Current.Accent, 0.36f * num18), 18, 40);
			}
		}
		if (Mathf.Abs(num16) >= 1f)
		{
			GUI.matrix *= Matrix4x4.Translate(new Vector3(0f, num16, 0f));
		}
		Color color = GUI.color;
		GUI.color = new Color(1f, 1f, 1f, num12);
			GUI.BeginGroup(_window);
			DrawWindow(770731);
			GUI.EndGroup();
		GUI.color = color;
		GUI.matrix = matrix;
	}

	private bool InContent(Rect area, Vector2 mouse)
	{
		if (area.Contains(mouse)) return true;
		float k = _drawScale <= 0f ? 1f : _drawScale;
		var r = new Rect((area.x + _window.x) * k, (area.y + _window.y) * k, area.width * k, area.height * k);
		return r.Contains(mouse);
	}

	private void HandleResize(float vw, float vh)
	{
		Event current = Event.current;
		if (_collapsed || current == null)
		{
			return;
		}
		if ((int)current.type == 0 && current.button == 0)
		{
			Vector2 mousePosition = current.mousePosition;
			bool num = mousePosition.x >= _window.x - 8f && mousePosition.x <= _window.xMax + 8f;
			bool num2 = mousePosition.y >= _window.y - 8f && mousePosition.y <= _window.yMax + 8f;
			int num3 = 0;
			if (num2 && Mathf.Abs(mousePosition.x - _window.x) <= 8f)
			{
				num3 |= 1;
			}
			if (num2 && Mathf.Abs(mousePosition.x - _window.xMax) <= 8f)
			{
				num3 |= 2;
			}
			if (num && Mathf.Abs(mousePosition.y - _window.y) <= 8f)
			{
				num3 |= 4;
			}
			if (num && Mathf.Abs(mousePosition.y - _window.yMax) <= 8f)
			{
				num3 |= 8;
			}
			if (num3 != 0)
			{
				_resize = num3;
				current.Use();
			}
		}
		else if (_resize != 0 && (int)current.type == 3)
		{
			Vector2 mousePosition2 = current.mousePosition;
			if ((_resize & 2) != 0)
			{
				_window.width = Mathf.Clamp(mousePosition2.x - _window.x, 620f, Mathf.Max(620f, vw - _window.x));
			}
			if ((_resize & 8) != 0)
			{
				_h = Mathf.Clamp(mousePosition2.y - _window.y, 610f, Mathf.Max(610f, vh - _window.y));
			}
			if ((_resize & 1) != 0)
			{
				float num4 = _window.x + _window.width;
				float num5 = Mathf.Clamp(mousePosition2.x, 0f, num4 - 620f);
				_window.x = num5;
				_window.width = num4 - num5;
			}
			if ((_resize & 4) != 0)
			{
				float num6 = _window.y + _h;
				float num7 = Mathf.Clamp(mousePosition2.y, 0f, num6 - 610f);
				_window.y = num7;
				_h = num6 - num7;
			}
			current.Use();
		}
		else if (_resize != 0 && (int)current.type == 1)
		{
			_resize = 0;
			current.Use();
		}
	}

	private void CenterWindow(float vw, float vh)
	{
		float num = Mathf.Clamp(720f, 620f, vw);
		float num2 = Mathf.Clamp(vh * 0.9f, Mathf.Min(320f, vh), 610f);
		_window.width = num;
		_h = num2;
		_window.height = (_collapsed ? 64f : num2);
		if (!_mobileCentered)
		{
			_mobileCentered = true;
			_window.x = Mathf.Max(0f, (vw - num) * 0.5f);
			_window.y = Mathf.Max(0f, (vh - _window.height) * 0.5f);
		}
		_window.x = Mathf.Clamp(_window.x, 0f, Mathf.Max(0f, vw - _window.width));
		_window.y = Mathf.Clamp(_window.y, 0f, Mathf.Max(0f, vh - _window.height));
	}

	private void ClampWindow(float vw, float vh)
	{
		_window.width = Mathf.Clamp(_window.width, 620f, Mathf.Max(620f, vw));
		_h = Mathf.Clamp(_h, 610f, Mathf.Max(610f, vh));
		_window.height = (_collapsed ? 64f : _h);
		_window.x = Mathf.Clamp(_window.x, 0f, Mathf.Max(0f, vw - _window.width));
		_window.y = Mathf.Clamp(_window.y, 0f, Mathf.Max(0f, vh - _window.height));
	}

	private void HandleDrag(float vw, float vh)
	{
		Event current = Event.current;
		if (current == null)
		{
			return;
		}
		if (_dragging && (int)current.type != 1 && !Input.GetMouseButton(0))
		{
			_dragging = false;
		}
		else if (!_dragging)
		{
			if ((int)current.type == 0 && current.button == 0 && AnimSettled)
			{
				Vector2 mousePosition = current.mousePosition;
				float num = mousePosition.x - _window.x;
				float num2 = mousePosition.y - _window.y;
				if (!(num < 0f) && !(num >= _window.width - 110f) && !(num2 < 0f) && !(num2 >= 64f))
				{
					_dragging = true;
					_dragGrab = new Vector2(num, num2);
					current.Use();
				}
			}
		}
		else if ((int)current.type == 3)
		{
			Vector2 mousePosition2 = current.mousePosition;
			float num3 = Mathf.Max(0f, vw - _window.width);
			float num4 = Mathf.Max(0f, vh - _window.height);
			_window.x = Mathf.Clamp(mousePosition2.x - _dragGrab.x, 0f, num3);
			_window.y = Mathf.Clamp(mousePosition2.y - _dragGrab.y, 0f, num4);
			current.Use();
		}
		else if ((int)current.type == 1)
		{
			_dragging = false;
			current.Use();
		}
	}

	private void DrawWindow(int id)
	{
		AmethystPalette current = AmethystStyle.Current;
		float width = _window.width;
		float height = _window.height;
		GUI.color = new Color(1f, 1f, 1f, _fade);
		AmethystStyle.FillRounded(new Rect(0f, 0f, width, height), A(Color.white, 0.07f), 14);
		AmethystStyle.FillRounded(new Rect(1f, 1f, width - 2f, height - 2f), new Color(current.Window.r, current.Window.g, current.Window.b, 0.9f), 13);
		AmethystStyle.Fill(new Rect(14f, 1f, width - 28f, 1f), A(Color.white, 0.05f));
		DrawHeader(width, current);
		if (_collapsed)
		{
			return;
		}
		float num = 72f;
		float num2 = height - 40f - 2f;
		AmethystStyle.FillRounded(new Rect(8f, num, 186f, num2 - num), A(current.Panel, 0.55f), 10);
		AmethystStyle.Fill(new Rect(10f, num + 1f, 182f, 1f), A(Color.white, 0.04f));
		AmethystStyle.Fill(new Rect(198f, 76f, 1f, height - 64f - 40f - 24f), A(Color.white, 0.06f));
		Rect val = default(Rect);
		val = new Rect(0f, 64f, 200f, height - 64f - 40f);
		if (Event.current != null && (int)Event.current.type == 6 && val.Contains(Event.current.mousePosition))
		{
			SetTab(Mathf.Clamp(_tab + ((Event.current.delta.y > 0f) ? 1 : (-1)), 0, Tabs.Length));
			Event.current.Use();
		}
		float num3 = 96f;
		float num4 = height - 40f - 2f - num3 - 6f;
		float num5 = Mathf.Min(33f, num4 / (float)(Tabs.Length + 1));
		float num6 = 31f;
		float num7 = Mathf.Max(num3 + (float)Tabs.Length * num5, height - 40f - num6 - 8f);
		Rect val2 = new Rect(14f, num7, 174f, num6);
		Rect val3 = ((_tab >= Tabs.Length) ? val2 : new Rect(14f, num3 + (float)_tab * num5, 174f, num6));
		if (!_tabHiInit)
		{
			_tabHi = val3;
			_tabHiInit = true;
		}
		if (Event.current != null && (int)Event.current.type == 7)
		{
			_tabHi = LerpRect(_tabHi, val3, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
		}
		Color color = GUI.color;
		GUI.color = new Color(color.r, color.g, color.b, color.a * Ent(0.22f, 0.3f));
		DrawTabHighlight(_tabHi);
		GUI.color = color;
		float capIn = Ent(0.06f, 0.28f);
		Color capKeep = GUI.color;
		GUI.color = new Color(capKeep.r, capKeep.g, capKeep.b, capKeep.a * capIn);
		_railGroup.normal.textColor = A(current.Muted, 0.85f);
		DrawText(new Rect(Mathf.Round(14f + 10f - 10f * (1f - capIn)), 74f, 174f, 16f), AmethystText.T("RailPages"), _railGroup);
		GUI.color = capKeep;
		float num8 = num3;
		Rect r = default(Rect);
		for (int i = 0; i < Tabs.Length; i++)
		{
			r = new Rect(14f, num8, 174f, num6);
			float num9 = Ent(0.1f + (float)i * 0.026f, 0.28f);
			float act = Mathf.Clamp01(1f - Mathf.Abs(r.y - _tabHi.y) / Mathf.Max(1f, num5));
			Color color2 = GUI.color;
			GUI.color = new Color(color2.r, color2.g, color2.b, color2.a * num9);
			DrawTab(r, Mathf.Round(-14f * (1f - num9)), i, Tabs[i].Icon, Tabs[i].Name, act);
			GUI.color = color2;
			num8 += num5;
		}
		float gearCapIn = Ent(0.18f, 0.28f);
		Color gearCapKeep = GUI.color;
		GUI.color = new Color(gearCapKeep.r, gearCapKeep.g, gearCapKeep.b, gearCapKeep.a * gearCapIn);
		_railGroup.normal.textColor = A(current.Muted, 0.85f);
		DrawText(new Rect(Mathf.Round(14f + 10f - 10f * (1f - gearCapIn)), val2.y - 20f, 174f, 16f), AmethystText.T("RailMod"), _railGroup);
		GUI.color = gearCapKeep;
		float num10 = Ent(0.1f + (float)Tabs.Length * 0.026f, 0.28f);
		float act2 = Mathf.Clamp01(1f - Mathf.Abs(val2.y - _tabHi.y) / Mathf.Max(1f, num5));
		Color color3 = GUI.color;
		GUI.color = new Color(color3.r, color3.g, color3.b, color3.a * num10);
		DrawTab(val2, Mathf.Round(-14f * (1f - num10)), Tabs.Length, AmethystIcon.Gear, AmethystText.T("ModSettings"), act2);
		GUI.color = color3;
		float unscaledTime = Time.unscaledTime;
		string text = ((_tab >= 0 && _tab < Tabs.Length) ? Tabs[_tab].Name : AmethystText.T("ModSettings"));
		if (!string.Equals(text, _titleNow))
		{
			_titleOld = _titleNow;
			_titleNow = text;
			_titleAt = unscaledTime;
			_titleClock = 0f;
		}
		float num11 = Mathf.Clamp01(_titleClock / 0.26f);
		float num12 = 1f - num11;
		float num13 = 1f - num12 * num12 * num12;
		float num14 = Ent(0.16f, 0.32f);
		float num15 = Mathf.Round((1f - num14) * 8f);
		float num16 = 204f;
		float num17 = 68f;
		float num18 = width - 200f - 56f;
		if (num11 < 1f && !string.IsNullOrEmpty(_titleOld))
		{
			Color color4 = GUI.color;
			GUI.color = new Color(color4.r, color4.g, color4.b, color4.a * (1f - num13) * num14);
			_sectionTitle.normal.textColor = current.Muted;
			DrawText(new Rect(num16, num17 - Mathf.Round(7f * num13) + num15, num18, 30f), _titleOld, _sectionTitle);
			GUI.color = color4;
		}
		Color color5 = GUI.color;
		GUI.color = new Color(color5.r, color5.g, color5.b, color5.a * num13 * num14);
		_sectionTitle.normal.textColor = current.Text;
		DrawText(new Rect(num16, num17 + Mathf.Round(7f * (1f - num13)) + num15, num18, 30f), _titleNow, _sectionTitle);
		GUI.color = color5;
		float scrollPad = AmethystLayoutMetrics.LineHeight(_footer);
		if (scrollPad <= 0f) scrollPad = AmethystLayoutMetrics.LineHeight(_rowLabel);
		float scrollTop = Mathf.Ceil(scrollPad * 0.4f);
		Rect val4 = default(Rect);
		val4 = new Rect(200f, 104f, width - 200f - 16f, height - 64f - 40f - 40f);
		if (Event.current != null && (int)Event.current.type == 7 && _scrollFrame != Time.frameCount)
		{
			_scrollFrame = Time.frameCount;
			_scrollGoal = Mathf.Clamp(_scrollGoal + _scrollPending, 0f, _maxScroll);
			_scrollPending = 0f;
			if (Mathf.Abs(_scroll - _scrollGoal) > 0.01f)
			{
				_scroll = Mathf.Lerp(_scroll, _scrollGoal, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
			}
			else
			{
				_scroll = _scrollGoal;
			}
		}
		if (Event.current != null && (int)Event.current.type == 6 && InContent(val4, Event.current.mousePosition))
		{
			_scrollPending += Event.current.delta.y * 20f;
			Event.current.Use();
		}
		Event current2 = Event.current;
		if (current2 != null)
		{
			if ((int)current2.type == 0)
			{
				_scrollGrab = InContent(val4, current2.mousePosition);
				_scrollLastY = current2.mousePosition.y;
				_scrollMoved = false;
			}
			else if ((int)current2.type == 3 && _scrollGrab && _slider == 0)
			{
				float num19 = current2.mousePosition.y - _scrollLastY;
				_scrollLastY = current2.mousePosition.y;
				if (!_scrollMoved && Mathf.Abs(num19) > 6f)
				{
					_scrollMoved = true;
				}
				if (_scrollMoved)
				{
					_scrollPending -= num19;
					current2.Use();
				}
			}
			else if ((int)current2.type == 1)
			{
				if (_scrollGrab && _scrollMoved)
				{
					current2.Use();
				}
				_scrollGrab = false;
				_scrollMoved = false;
			}
		}
		_cascade = -100f;
		if (_tabAnimAt >= 0f)
		{
			float num20 = _tabClock - _tabLag;
			if (num20 >= 0.5f)
			{
				_tabAnimAt = -1f;
			}
			else
			{
				_cascade = num20;
			}
		}
		_cardIdx = 0;
		float num21 = 1f;
		Color color6 = GUI.color;
		GUI.color = new Color(color6.r, color6.g, color6.b, color6.a * num21);
		GUI.BeginGroup(val4);
		float num22 = 4f;
		float x = num22;
		float num23 = val4.width - 20f;
		float scrollOffset = _drawScale > 0f ? Mathf.Round(_scroll * _drawScale) / _drawScale : _scroll;
		float num24 = scrollTop - scrollOffset;
		float y = num24;
		try
		{
			_inScroll = true;
			DrawStars(val4.width, val4.height);
			_viewH = val4.height;
			Rect area = default(Rect);
			area = new Rect(0f, 0f, val4.width, val4.height);
				BeginCardGrid(num22, num24, num23);
			switch (_tab)
			{
			case 0:
				DrawHome(x, ref y, num23);
				break;
			case 1:
				DrawLobby(x, ref y, num23);
				break;
			case 2:
				DrawHost(x, ref y, num23);
				break;
			case 3:
				DrawLocal(x, ref y, num23);
				break;
			case 4:
				DrawGuard(x, ref y, num23);
				break;
			case 5:
				DrawModSettings(x, ref y, num23);
				break;
			default:
				DrawEmpty(area, AmethystIcon.Star, AmethystText.T("SectionInProgress"));
				break;
			}
			}
		catch (Exception ex)
		{
			try
			{
				ManualLogSource logger = AmethystPlugin.Logger;
				if (logger != null)
				{
					bool flag = default(bool);
					BepInExWarningLogInterpolatedStringHandler val5 = new BepInExWarningLogInterpolatedStringHandler(23, 2, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val5).AppendLiteral("menu tab ");
						((BepInExLogInterpolatedStringHandler)val5).AppendFormatted<int>(_tab);
						((BepInExLogInterpolatedStringHandler)val5).AppendLiteral(" draw failed: ");
						((BepInExLogInterpolatedStringHandler)val5).AppendFormatted<Exception>(ex);
					}
					logger.LogWarning(val5);
				}
			}
			catch
			{
			}
		}
		finally
		{
			_inScroll = false;
			if (_cardTintOn)
			{
				GUI.color = _cardOuter;
				_cardTintOn = false;
			}
			EndCardGrid(ref y);
			GUI.EndGroup();
			GUI.color = color6;
		}
		float num25 = y - num24;
		float num26 = (_maxScroll = Mathf.Max(0f, num25 - (val4.height - scrollPad)));
		if (num26 > 1f)
		{
			float num27 = val4.height - 8f;
			float num28 = Mathf.Max(28f, num27 * (val4.height / Mathf.Max(num25, 1f)));
			float num29 = val4.y + 4f + (num27 - num28) * (_scroll / num26);
			AmethystStyle.FillRounded(new Rect(val4.xMax - 5f, val4.y + 4f, 3f, num27), A(Color.white, 0.05f), 1);
			AmethystStyle.FillRounded(new Rect(val4.xMax - 5f, num29, 3f, num28), A(current.Accent, 0.55f), 1);
		}
		float num30 = height - 40f + 4f;
		AmethystStyle.Fill(new Rect(200f, height - 40f, width - 200f - 16f, 1f), A(Color.white, 0.06f));
		string value = Hex(current.Accent);
		string text2 = $"{AmethystText.T("Menu")} <color=#{value}><b>{KeyName(AmethystConfig.MenuKey)}</b></color>     {AmethystText.T("LobbyCode")} <color=#{value}><b>{KeyName(AmethystConfig.CopyCodeKey)}</b></color>     {AmethystText.T("Close")} <color=#{value}><b>Esc</b></color>";
		LabelFade(new Rect(num22, num30, num23, 32f), text2, _footer);
		Color c = A(current.Muted, 0.5f);
		for (int j = 0; j < 3; j++)
		{
			for (int k = 0; k <= j; k++)
			{
				AmethystStyle.Fill(new Rect(width - 8f - (float)k * 4f, height - 8f - (float)j * 4f, 2f, 2f), c);
			}
		}
	}

	[HideFromIl2Cpp]
	private void DrawHeader(float w, AmethystPalette p)
	{
		float num = Ent(0.04f, 0.3f);
		_brand.wordWrap = false;
		Color color = GUI.color;
		GUI.color = new Color(color.r, color.g, color.b, color.a * num);
		float num2 = Mathf.Round(14f - 8f * (1f - num));
		const float logoSize = 26f;
		const float titleGap = 10f;
		bool hasLogo = AmethystLogo.Texture != null;
		if (hasLogo)
		{
			AmethystLogo.Draw(new Rect(num2, 18f, logoSize, logoSize));
		}
		float titleX = hasLogo ? num2 + logoSize + titleGap : num2;
		float titleFade = GUI.color.a;
		DrawText(new Rect(titleX, 15f, Mathf.Max(120f, w - titleX - 200f), 34f), BrandText(p, titleFade), _brand);
		if (AmethystVersionChecker.UpdateAvailable)
		{
			Color textColor = _verPill.normal.textColor;
			_verPill.normal.textColor = new Color(1f, 0.45f, 0.45f);
			DrawText(new Rect(w - 262f, 22f, 160f, 20f), AmethystText.T("NewVersionAvailable"), _verPill);
			_verPill.normal.textColor = textColor;
		}
		float num3 = Ent(0.1f, 0.3f);
		float titleW = 0f;
		try
		{
			GUIContent measure = new GUIContent(AmethystText.T("PanelTitle"));
			titleW = _brand.CalcSize(measure).x;
		}
		catch { titleW = 0f; }
		float pillX = Mathf.Round(titleX + titleW + 12f);
		Rect val = new Rect(pillX, 20f + Mathf.Round(-6f * (1f - num3)), 62f, 24f);
		GUI.color = new Color(color.r, color.g, color.b, color.a * num3);
		AmethystStyle.FillRounded(val, A(p.Accent, 0.14f), 8);
		DrawText(val, GradientText("v" + AmethystPlugin.PluginVersion, p, GUI.color.a), _verPill);
		GUI.color = color;
		Rect r = default(Rect);
		r = new Rect(w - 96f, 20f, 26f, 24f);
		Rect r2 = default(Rect);
		r2 = new Rect(w - 62f, 20f, 26f, 24f);
		GUI.color = new Color(color.r, color.g, color.b, color.a * Ent(0.16f, 0.3f));
		if (WindowButton(r, AmethystIcon.Minimize, p))
		{
			_collapsed = !_collapsed;
		}
		if (WindowButton(r2, AmethystIcon.Close, p))
		{
			RequestClose();
		}
		GUI.color = color;
		AmethystStyle.Fill(new Rect(0f, 63f, w, 1f), A(p.Accent, 0.3f));
	}

	[HideFromIl2Cpp]
	private bool WindowButton(Rect r, AmethystIcon icon, AmethystPalette p)
	{
		bool flag = r.Contains(M);
		int id = RectId(r);
		Pressed(r, id);
		float num = PressK(id);
		Matrix4x4 matrix = GUI.matrix;
		if (num < 1f)
		{
			GUIUtility.ScaleAroundPivot(new Vector2(num, num), r.center);
		}
		if (flag)
		{
			AmethystStyle.FillRounded(r, A(Color.white, 0.07f), 7);
		}
		AmethystIcons.Draw(icon, new Rect(r.x + r.width / 2f - 7f, r.y + r.height / 2f - 7f, 14f, 14f), flag ? p.Text : p.Muted);
		GUI.matrix = matrix;
		return GUI.Button(r, GUIContent.none, _invisible);
	}

	private void DrawTabHighlight(Rect r)
	{
		AmethystPalette current = AmethystStyle.Current;
		AmethystStyle.FillRounded(r, A(current.Accent, 0.18f), 15);
		AmethystStyle.StrokeRounded(r, A(current.Accent, 0.38f), 15, 1);
		AmethystStyle.Fill(new Rect(r.x + 12f, r.y + 1f, r.width - 24f, 1f), A(Color.white, 0.08f));
		AmethystStyle.FillRounded(new Rect(r.x + 3f, r.y + 8f, 3f, r.height - 16f), current.Accent, 2);
	}

	private void DrawTab(Rect r, float slide, int index, AmethystIcon icon, string label, float act)
	{
		AmethystPalette current = AmethystStyle.Current;
		bool flag = r.Contains(M);
		bool flag2 = act > 0.5f;
		Rect r2 = default(Rect);
		r2 = new Rect(Mathf.Round(r.x + slide), r.y, r.width, r.height);
		if (flag && act < 0.999f)
		{
			AmethystStyle.FillRounded(r2, A(Color.white, 0.05f * (1f - act)), 15);
			AmethystStyle.StrokeRounded(r2, A(Color.white, 0.06f * (1f - act)), 15, 1);
		}
		Color color = Color.Lerp(flag ? A(current.Text, 0.95f) : A(current.Text, 0.62f), current.Accent, act);
		AmethystIcons.Draw(icon, new Rect(r2.x + 10f, r2.y + r2.height / 2f - 9f, 18f, 18f), color);
		_tabStyle.normal.textColor = (flag2 ? current.Text : (flag ? A(current.Text, 0.92f) : A(current.Text, 0.66f)));
		DrawText(new Rect(r2.x + 36f, r2.y, r2.width - 44f, r2.height), label, _tabStyle);
		if (GUI.Button(r, GUIContent.none, _invisible))
		{
			SetTab(index);
		}
	}

	private bool Cull(float y, float h)
	{
		if (_inScroll)
		{
			if (!(y + h < -4f))
			{
				return y > _viewH + 4f;
			}
			return true;
		}
		return false;
	}

	private void BeginCardGrid(float x, float startY, float w)
	{
		_cardCols = ((!(w >= 1080f)) ? ((!(w >= 760f)) ? 1 : 2) : 3);
		float gap = 12f;
		_cardColW = (w - gap * ((float)_cardCols - 1f)) / (float)_cardCols;
		for (int i = 0; i < _cardCols; i++)
		{
			_cardColX[i] = x + (float)i * (_cardColW + gap);
			_cardColY[i] = startY;
		}
		_cardGridInit = false;
	}

	private void EndCardGrid(ref float y)
	{
		if (_cardCols > 1)
		{
			float num = _cardColY[0];
			for (int i = 1; i < _cardCols; i++)
			{
				if (_cardColY[i] > num) num = _cardColY[i];
			}
			if (num > y)
			{
				y = num;
			}
		}
	}

	private Rect Card(float x, ref float y, float w, string title, float bodyH)
	{
		AmethystPalette current = AmethystStyle.Current;
		if (_cardTintOn)
		{
			GUI.color = _cardOuter;
			_cardTintOn = false;
		}
		if (!_knownCards.Contains(title))
		{
			_knownCards.Add(title);
		}
		_cardCollapsed.TryGetValue(title, out var value);
		float num = (value ? 0f : bodyH + AmethystLayoutMetrics.ExtraLineHeight(_rowLabel));
		bool flag = _cardCols > 1;
		if (flag && !_cardGridInit)
		{
			_cardGridInit = true;
			for (int i = 0; i < _cardCols; i++) _cardColY[i] = y;
		}
		bool flag2 = flag && num >= 560f;
		int num2 = 0;
		float num3 = x;
		float num4 = w;
		float num5;
		if (!flag || flag2)
		{
			if (!flag)
			{
				num5 = y;
			}
			else
			{
				num5 = _cardColY[0];
				for (int i = 1; i < _cardCols; i++)
				{
					if (_cardColY[i] > num5) num5 = _cardColY[i];
				}
			}
		}
		else
		{
			num2 = 0;
			for (int i = 1; i < _cardCols; i++)
			{
				if (_cardColY[i] < _cardColY[num2]) num2 = i;
			}
			num3 = _cardColX[num2];
			num4 = _cardColW;
			num5 = _cardColY[num2];
		}
		float num6 = 0f;
		if (_cascade > -100f)
		{
			float num7 = SmoothSat((_cascade - (float)Mathf.Min(_cardIdx, 6) * 0.035f) / 0.24f);
			num6 = Mathf.Round((1f - num7) * 12f);
			_cardOuter = GUI.color;
			GUI.color = new Color(_cardOuter.r, _cardOuter.g, _cardOuter.b, _cardOuter.a * num7);
			_cardTintOn = true;
			_cardIdx++;
		}
		Rect r = default(Rect);
		r = new Rect(num3, num5 + num6, num4, 44f + num + 14f);
		Event current2 = Event.current;
		Rect val = default(Rect);
		val = new Rect(r.x, r.y, r.width, 44f);
		if (current2 != null && (int)current2.type == 0 && current2.button == 0 && val.Contains(current2.mousePosition))
		{
			value = !value;
			_cardCollapsed[title] = value;
			current2.Use();
		}
		if (!Cull(r.y, r.height))
		{
			bool flag3 = r.Contains(M);
			AmethystStyle.FillRounded(r, new Color(current.Panel.r, current.Panel.g, current.Panel.b, 0.93f), 10);
			if (flag3)
			{
				AmethystStyle.FillRounded(r, A(Color.white, 0.03f), 10);
			}
			AmethystStyle.StrokeRounded(r, flag3 ? A(current.Accent, 0.45f) : A(Color.white, 0.07f), 10, 1);
			AmethystStyle.Fill(new Rect(r.x + 12f, r.y + 1f, r.width - 24f, 1f), A(Color.white, 0.05f));
			AmethystStyle.FillRounded(new Rect(r.x + 18f, r.y + 22f - 6f, 2f, 12f), current.Accent, 1);
			DrawText(new Rect(r.x + 30f, r.y, r.width - 68f, 44f), title, _cardTitle);
			DrawText(new Rect(r.xMax - 34f, r.y, 22f, 44f), value ? "▾" : "▸", _chevron);
			if (!value)
			{
				AmethystStyle.Fill(new Rect(r.x + 18f, r.y + 44f - 1f, r.width - 36f, 1f), A(Color.white, 0.05f));
			}
		}
		float num8 = num5 + r.height;
		float num9 = num8 + (flag ? 12f : 14f);
		if (flag & flag2)
		{
			for (int i = 0; i < _cardCols; i++) _cardColY[i] = num9;
		}
		else if (flag)
		{
			_cardColY[num2] = num9;
		}
		y = num8 + 14f;
		if (!value)
		{
			return new Rect(r.x + 18f, r.y + 44f + 8f, r.width - 36f, num);
		}
		return new Rect(-20000f, -20000f, r.width - 36f, num);
	}

	private static void EnsureDisp()
	{
		string text = (AmethystText.IsRussian ? "ru" : (AmethystText.IsChinese ? "zh" : "en"));
		if (_kickBanDisp == null || !(text == _dispLang))
		{
			_dispLang = text;
			_kickBanDisp = new string[2]
			{
				AmethystText.T("Kick"),
				AmethystText.T("Ban")
			};
			_antiCheatDisp = new string[4]
			{
				AmethystText.T("Null"),
				AmethystText.T("Kick"),
				AmethystText.T("ErrorKick"),
				AmethystText.T("Ban")
			};
		}
	}

	[HideFromIl2Cpp]
	private void DrawAccessLists(float x, ref float y, float w)
	{
		float pad = 10f;
		float btnH = 24f;
		float rowH = 34f;

		Rect val = Card(x, ref y, w, AmethystText.T("AccessLists"), Rows(5) + 4f);
		float y2 = val.y;
		float innerX = val.x + pad;
		float innerW = val.width - pad * 2f;

		Toggle(val.x, ref y2, val.width, AmethystText.T("BanListKickOnJoin"), AmethystConfig.AccessBanEnabled);

		DrawText(new Rect(innerX, y2, innerW - 90f, btnH), $"{AmethystText.T("Ban_2")} {AmethystAccess.BanCount}", _rowLabelLine);
		if (SmallButton(new Rect(val.xMax - 88f, y2, 82f, btnH), AmethystText.T("CLRBAN"), new Color(0.9f, 0.36f, 0.36f)))
			AmethystAccess.ClearBans();
		y2 += rowH;

		if (SmallButton(new Rect(innerX, y2, 112f, btnH), AmethystText.T("ImportTXT"), AmethystStyle.Current.Accent))
			AmethystAccess.ImportTxt();
		DrawText(new Rect(innerX + 122f, y2, innerW - 122f, btnH), Fit("Amethyst/BanList.txt", _rowSubDot, innerW - 122f), _rowSubDot);
		y2 += rowH;

		Toggle(val.x, ref y2, val.width, AmethystText.T("CloudBanEnabled"), AmethystConfig.CloudBanEnabled);

		string fetchLabel = AmethystAccess.IsFetchingCloudBans ? "..." : AmethystText.T("GetCloudBanList");
		if (SmallButton(new Rect(innerX, y2, 132f, btnH), fetchLabel, AmethystStyle.Current.Accent))
			AmethystAccess.FetchCloudBans((MonoBehaviour)(object)this);
		DrawText(new Rect(innerX + 142f, y2, innerW - 142f, btnH), $"{AmethystText.T("CloudBanList")} {AmethystAccess.CloudBanCount}", _rowSubDot);
		y2 += rowH;

		ListCard(x, ref y, w, AmethystText.T("BanList"), AmethystAccess.BanEntries, AmethystAccess.RemoveBan);
		ListCard(x, ref y, w, AmethystText.T("CloudBanList"), AmethystAccess.CloudBanEntries, AmethystAccess.RemoveCloudBan);
	}

	private void DrawLobby(float x, ref float y, float w)
	{
		Rect val = Card(x, ref y, w, AmethystText.T("LobbyExtra"), Rows(3));
		float y2 = val.y;
		Toggle(val.x, ref y2, val.width, AmethystText.T("AutoReturnToLobby"), AmethystConfig.AutoReturnLobby);
		Toggle(val.x, ref y2, val.width, AmethystText.T("AutoRejoinLobby"), AmethystConfig.AutoRejoinLobby);
		Toggle(val.x, ref y2, val.width, AmethystText.T("LobbyZoom"), AmethystConfig.LobbyZoom);

		val = Card(x, ref y, w, AmethystText.T("ColorSnipe"), Rows(2));
		y2 = val.y;
		Toggle(val.x, ref y2, val.width, AmethystText.T("ColorSnipe"), AmethystConfig.ColorSnipe);
		ColorCycle(val.x, ref y2, val.width, AmethystText.T("ColorSnipeId"), AmethystConfig.ColorSnipeId);

		val = Card(x, ref y, w, AmethystText.T("OtherLobbyMusic"), Rows(1));
		y2 = val.y;
		Toggle(val.x, ref y2, val.width, AmethystText.T("MuteLobbyMusic"), AmethystConfig.MuteLobbyMusic);
	}

	private void DrawHost(float x, ref float y, float w)
	{
		Rect dev = Card(x, ref y, w, AmethystText.T("HostExtra"), Rows(2));
		float devY = dev.y;
		Toggle(dev.x, ref devY, dev.width, AmethystText.T("NoWinConditions"), AmethystConfig.NoWinConditions);
		if (AmethystConfig.RoleAlgorithm != null)
		{
			int cur = Mathf.Clamp(AmethystConfig.RoleAlgorithm.Value, 0, 1);
			CycleRow(dev.x, ref devY, dev.width, AmethystText.T("RoleAlgorithm"), RoleAlgorithmName(cur), delegate
			{
				AmethystConfig.RoleAlgorithm.Value = (cur + 1) % 2;
			});
		}

		Rect mod = Card(x, ref y, w, AmethystText.T("Moderation"), Rows(2) + (AmethystConfig.KickSlowJoiners.Value ? SliderRowHeight : 0f));
		float modY = mod.y;
		Toggle(mod.x, ref modY, mod.width, AmethystText.T("KickBanInMatchHost"), AmethystConfig.UnlockMatchKickBan);
		Toggle(mod.x, ref modY, mod.width, AmethystText.T("KickSlowJoiners"), AmethystConfig.KickSlowJoiners);
		if (AmethystConfig.KickSlowJoiners.Value)
		{
			Slider(mod.x, ref modY, mod.width, AmethystText.T("SlowJoinSeconds"), AmethystConfig.SlowJoinSeconds, 1f, 30f, "0.0", 0.5f);
		}

		float bodyH = Rows(2) + (AmethystConfig.MinLevelEnabled.Value ? 84f : 0f) + (AmethystConfig.MaxLevelEnabled.Value ? 84f : 0f);
		Rect lvl = Card(x, ref y, w, AmethystText.T("Level"), bodyH);
		float lvlY = lvl.y;
		Toggle(lvl.x, ref lvlY, lvl.width, AmethystText.T("ReactToLowLevel"), AmethystConfig.MinLevelEnabled);
		if (AmethystConfig.MinLevelEnabled.Value)
		{
			SliderInt(lvl.x, ref lvlY, lvl.width, AmethystText.T("MinLevel"), AmethystConfig.MinLevel, 1, 500);
			ActionCycle(lvl.x, ref lvlY, lvl.width, AmethystText.T("Action"), AmethystConfig.MinLevelAction, KickBanVals, KickBanDisp);
		}
		Toggle(lvl.x, ref lvlY, lvl.width, AmethystText.T("ReactToHighLevel"), AmethystConfig.MaxLevelEnabled);
		if (AmethystConfig.MaxLevelEnabled.Value)
		{
			SliderInt(lvl.x, ref lvlY, lvl.width, AmethystText.T("MaxLevel"), AmethystConfig.MaxLevel, 1, 999);
			ActionCycle(lvl.x, ref lvlY, lvl.width, AmethystText.T("Action"), AmethystConfig.MaxLevelAction, KickBanVals, KickBanDisp);
		}

		DrawAccessLists(x, ref y, w);
		RecentCard(x, ref y, w);
	}

	private static string RoleAlgorithmName(int mode)
	{
		return mode == 1 ? AmethystText.T("RoleAlgoShuffle") : AmethystText.T("RoleAlgoDefault");
	}

	private static string BodyShapeName(int shape)
	{
		return shape switch
		{
			1 => AmethystText.T("BodyClassic"),
			2 => AmethystText.T("BodyHorse"),
			3 => AmethystText.T("BodyLong"),
			_ => AmethystText.T("BodyNormal"),
		};
	}

	private static string FestiveDecorName(int decor)
	{
		return decor switch
		{
			1 => AmethystText.T("FestiveDecorHalloween"),
			2 => AmethystText.T("FestiveDecorAnniversary"),
			_ => AmethystText.T("FestiveDecorVanilla"),
		};
	}

	private void RecentCard(float x, ref float y, float w)
	{
		IReadOnlyList<RecentEntry> entries = AmethystRecent.Entries;
		float rowH = 40f;
		float bodyH = 34f + ((entries.Count > 0) ? ((float)entries.Count * rowH) : 26f);
		Rect val = Card(x, ref y, w, $"{AmethystText.T("WhoLeft")} ({entries.Count})", bodyH);
		float top = val.y;
		if (SmallButton(new Rect(val.x + val.width - 96f, top, 92f, 24f), AmethystText.T("CLEAR"), new Color(0.9f, 0.36f, 0.36f)))
		{
			AmethystRecent.Clear();
		}
		top += 32f;
		if (entries.Count == 0)
		{
			DrawText(new Rect(val.x + 10f, top, val.width - 20f, 24f), AmethystText.T("Empty"), _muted);
			return;
		}

		float btnW = 58f;
		Rect row = default(Rect);
		for (int i = 0; i < entries.Count; i++)
		{
			RecentEntry entry = entries[i];
			row = new Rect(val.x + 2f, top, val.width - 4f, rowH);
			HoverFill(row);

			float textW = row.width - 24f - btnW;
			DrawText(new Rect(row.x + 8f, row.y + 2f, textW, 20f), Fit(entry.Title, _rowName, textW), _rowName);
			DrawText(new Rect(row.x + 8f, row.y + 20f, textW, 18f), Fit(entry.Info, _rowSub, textW), _rowSub);

			if (SmallButton(new Rect(row.xMax - btnW - 6f, row.y + 8f, btnW, 24f), AmethystText.T("Ban"), new Color(0.9f, 0.4f, 0.4f)))
			{
				AmethystAccess.AddBan(entry.Name, entry.Fc, entry.Puid);
			}

			if (i < entries.Count - 1)
				AmethystStyle.Fill(new Rect(row.x + 8f, row.yMax - 1f, row.width - 16f, 1f), A(Color.white, 0.05f));

			top += rowH;
		}
	}

	[HideFromIl2Cpp]
	private void DrawCredits(float x, ref float y, float w)
	{
		string text = AmethystText.T("CreditsThanks");
		float num = Mathf.Max(24f, WrapHeight(_mutedWrap, text, CardBodyWidth(w) - 4f));
		Rect val = Card(x, ref y, w, AmethystText.T("Credits"), Mathf.Max(56f, num + 8f));
		DrawText(new Rect(val.x + 2f, val.y, val.width - 4f, num), text, _mutedWrap);
		Rect r = default(Rect);
		for (int i = 0; i < AmethystCredits.Groups.Length; i++)
		{
			CreditGroup creditGroup = AmethystCredits.Groups[i];
			if (creditGroup == null || creditGroup.Members == null || creditGroup.Members.Length == 0)
			{
				continue;
			}
			Rect val2 = Card(x, ref y, w, AmethystText.T(creditGroup.TitleKey), (float)creditGroup.Members.Length * 30f + 4f);
			float num2 = val2.y;
			for (int j = 0; j < creditGroup.Members.Length; j++)
			{
				string text2 = creditGroup.Members[j];
				if (!string.IsNullOrEmpty(text2))
				{
					r = new Rect(val2.x, num2, val2.width, 28f);
					HoverFill(r);
					AmethystStyle.FillRounded(new Rect(r.x + 6f, r.y + 8f, 3f, 12f), AmethystStyle.Current.Accent, 1);
					DrawText(new Rect(r.x + 18f, r.y, r.width - 24f, r.height), text2, _rowName);
					num2 += 30f;
				}
			}
		}
	}

	[HideFromIl2Cpp]
	private void ListCard(float x, ref float y, float w, string title, IReadOnlyList<AccessEntry> entries, Action<string> onRemove)
	{
		float rowH = 28f;
		float bodyH = ((entries.Count > 0) ? ((float)entries.Count * rowH) : 26f);
		Rect val = Card(x, ref y, w, $"{title} ({entries.Count})", bodyH);
		float top = val.y;
		if (entries.Count == 0)
		{
			DrawText(new Rect(val.x + 10f, top, val.width - 20f, 24f), AmethystText.T("Empty"), _muted);
			return;
		}

		float btnW = onRemove != null ? 22f : 0f;
		float subW = 132f;
		float nameW = val.width - 20f - subW - btnW - 10f;
		Rect row = default(Rect);
		for (int i = 0; i < entries.Count; i++)
		{
			AccessEntry entry = entries[i];
			row = new Rect(val.x + 2f, top, val.width - 4f, rowH);
			HoverFill(row);

			string name = !string.IsNullOrEmpty(entry.Name)
				? entry.Name
				: (string.IsNullOrEmpty(entry.Code) ? AmethystText.T("Guest") : entry.Code);
			string sub = EntrySub(entry);

			DrawText(new Rect(row.x + 8f, row.y, nameW, rowH), Fit(name, _rowName, nameW), _rowName);
			if (!string.IsNullOrEmpty(sub))
				DrawText(new Rect(row.xMax - btnW - subW - 4f, row.y, subW, rowH), Fit(sub, _rowSub, subW), _rowSub);

			if (onRemove != null && SmallButton(new Rect(row.xMax - btnW - 4f, row.y + 3f, btnW, 22f), "X", new Color(0.9f, 0.4f, 0.4f)))
			{
				onRemove(string.IsNullOrEmpty(entry.Code) ? entry.Puid : entry.Code);
				break;
			}

			if (i < entries.Count - 1)
				AmethystStyle.Fill(new Rect(row.x + 8f, row.yMax - 1f, row.width - 16f, 1f), A(Color.white, 0.05f));

			top += rowH;
		}
	}

	private static string Fit(string text, GUIStyle style, float width)
	{
		if (string.IsNullOrEmpty(text) || style == null || width <= 4f) return text;
		try
		{
			if (style.CalcSize(new GUIContent(text)).x <= width) return text;
			for (int n = text.Length - 1; n > 0; n--)
			{
				string cut = text.Substring(0, n) + "\u2026";
				if (style.CalcSize(new GUIContent(cut)).x <= width) return cut;
			}
		}
		catch { }
		return text;
	}

	private static string EntrySub(AccessEntry e)
	{
		string text = string.Empty;
		if (!string.IsNullOrEmpty(e.Code))
		{
			text = e.Code;
		}
		if (!string.IsNullOrEmpty(e.Puid))
		{
			string text2 = ((e.Puid.Length > 8) ? (e.Puid.Substring(0, 8) + "…") : e.Puid);
			text = ((text.Length > 0) ? (text + " · " + text2) : text2);
		}
		return text;
	}

	private bool SmallButton(Rect r, string label, Color col)
	{
		if (Cull(r.y, r.height))
		{
			return false;
		}
		bool flag = r.Contains(M);
		int id = RectId(r);
		Pressed(r, id);
		float num = PressK(id);
		Matrix4x4 matrix = GUI.matrix;
		if (num < 1f)
		{
			GUIUtility.ScaleAroundPivot(new Vector2(num, num), r.center);
		}
		AmethystStyle.FillRounded(r, flag ? A(col, 0.4f) : A(col, 0.2f), 7);
		AmethystStyle.Fill(new Rect(r.x + 4f, r.y + 2f, r.width - 8f, 1f), A(Color.white, 0.14f));
		_smallBtn.normal.textColor = Color.Lerp(col, Color.white, 0.55f);
		DrawText(r, label, _smallBtn);
		GUI.matrix = matrix;
		return GUI.Button(r, GUIContent.none, _invisible);
	}

	[HideFromIl2Cpp]
	private void ActionCycle(float x, ref float y, float w, string label, ConfigEntry<string> entry, string[] vals, string[] disp)
	{
		int i = Mathf.Max(0, Array.IndexOf(vals, entry.Value));
		CycleRow(x, ref y, w, label, disp[i], delegate
		{
			entry.Value = vals[(i + 1) % vals.Length];
		});
	}

	[HideFromIl2Cpp]
	private void ColorCycle(float x, ref float y, float w, string label, ConfigEntry<int> entry)
	{
		int max = 17;
		try
		{
			if (Palette.PlayerColors != null)
			{
				max = ((Il2CppArrayBase<Color32>)(object)Palette.PlayerColors).Length - 1;
			}
		}
		catch
		{
		}
		int cur = Mathf.Clamp(entry.Value, 0, Mathf.Max(0, max));
		CycleRow(x, ref y, w, label, ColorName(cur), delegate
		{
			entry.Value = (cur + 1) % (max + 1);
		}, delegate
		{
			entry.Value = (cur - 1 + max + 1) % (max + 1);
		});
	}

	private static string ColorName(int id)
	{
		try
		{
			string colorName = Palette.GetColorName(id);
			if (!string.IsNullOrEmpty(colorName))
			{
				return char.ToUpperInvariant(colorName[0]) + ((colorName.Length > 1) ? colorName.Substring(1) : string.Empty);
			}
		}
		catch
		{
		}
		return "#" + id;
	}

	private void DrawHome(float x, ref float y, float w)
	{
		HomeAbout(x, ref y, w);
		HomeMoreInfo(x, ref y, w);
		HomeNotices(x, ref y, w);
		DrawCredits(x, ref y, w);
	}

	private void HomeAbout(float x, ref float y, float w)
	{
		string text = AmethystText.T("AboutBody");
		MeasureHome(text, w);
		string value = "v" + AmethystPlugin.PluginVersion;
		string value2 = "一只屑小紫";
		string label = AmethystText.T("Version");
		string label2 = AmethystText.T("Author");
		float w2 = CardBodyWidth(w);
		float bodyH = _homeAboutH + 8f + InfoRowHeight(w2, label, value) + InfoRowHeight(w2, label2, value2);
		Rect val = Card(x, ref y, w, AmethystText.T("About"), bodyH);
		DrawText(new Rect(val.x, val.y, val.width, _homeAboutH), text, _rowLabel);
		float y2 = val.y + _homeAboutH + 8f;
		InfoRow(val.x, ref y2, val.width, label, value);
		InfoRow(val.x, ref y2, val.width, label2, value2);
	}

	private void HomeMoreInfo(float x, ref float y, float w)
	{
		string label = AmethystText.T("System");
		string label2 = AmethystText.T("GameVersion");
		string label3 = AmethystText.T("ModCount");
		string value = AmethystSysInfo.Os();
		string value2 = AmethystSysInfo.Game();
		string value3 = AmethystSysInfo.BepInExVersion();
		string value4 = AmethystSysInfo.ModCount();
		float w2 = CardBodyWidth(w);
		float bodyH = Mathf.Max(128f, InfoRowHeight(w2, label, value) + InfoRowHeight(w2, label2, value2) + InfoRowHeight(w2, "BepInEx", value3) + InfoRowHeight(w2, label3, value4));
		Rect val = Card(x, ref y, w, AmethystText.T("MoreInfo"), bodyH);
		float y2 = val.y;
		InfoRow(val.x, ref y2, val.width, label, value);
		InfoRow(val.x, ref y2, val.width, label2, value2);
		InfoRow(val.x, ref y2, val.width, "BepInEx", value3);
		InfoRow(val.x, ref y2, val.width, label3, value4);
	}

	private void HomeNotices(float x, ref float y, float w)
	{
		string text = AmethystText.T("ConflictWarning");
		Rect r = Card(x, ref y, w, AmethystText.T("Important"), _homeImpH);
		LabelFade(r, text, _rowLabel);
		string text2 = (((int)AmethystConfig.MenuKey.Value == 0) ? "—" : ((object)AmethystConfig.MenuKey.Value).ToString());
		string text3 = AmethystText.T("MenuOpenMenuKeyIsInSettingsKeys", text2);
		float num = Mathf.Max(22f, WrapHeight(_mutedWrap, text3, CardBodyWidth(w) - 2f));
		bool num2 = !AmethystPlatform.IsAndroid;
		float num3 = (num2 ? 3f : 2f);
		r = Card(bodyH: Mathf.Max((num3 + 1f) * 34f, num3 * 34f + num + 6f), x: x, y: ref y, w: w, title: AmethystText.T("Links"));
		float y2 = r.y;
		LinkRow(r.x, ref y2, r.width, AmethystText.T("QQGroup"), "1031096791");
		LinkRow(r.x, ref y2, r.width, "GitHub", "https://github.com/CN-SPPLAYER/Amethyst");
		if (num2)
		{
			LinkRow(r.x, ref y2, r.width, AmethystText.T("CheckUpdate"), string.Empty, CheckForUpdates);
		}
		DrawText(new Rect(r.x + 2f, y2, r.width - 2f, num), text3, _mutedWrap);
	}

	private void MeasureHome(string about, float w)
	{
		string text = AmethystText.T("ConflictWarning");
		if (!(Mathf.Abs(w - _homeTextW) < 0.5f) || !Object.ReferenceEquals((about != null), (_homeAbout != null)) || !Object.ReferenceEquals((text != null), (_homeImp != null)))
		{
			_homeTextW = w;
			_homeAbout = about;
			_homeImp = text;
			float num = CardBodyWidth(w);
			_homeAboutH = _rowLabel.CalcHeight(new GUIContent(about), num);
			_homeImpH = _rowLabel.CalcHeight(new GUIContent(text), num);
			if (Mathf.Max(_homeAboutH, _homeImpH) >= 560f)
			{
				float num2 = w - 36f;
				_homeAboutH = _rowLabel.CalcHeight(new GUIContent(about), num2);
				_homeImpH = _rowLabel.CalcHeight(new GUIContent(text), num2);
			}
		}
	}

	private void LinkRow(float x, ref float y, float w, string label, string url, Action action = null)
	{
		AmethystPalette current = AmethystStyle.Current;
		Rect val = default(Rect);
		val = new Rect(x, y, w, 30f);
		bool flag = val.Contains(M);
		AmethystStyle.FillRounded(val, flag ? A(current.Accent, 0.18f) : A(Color.white, 0.04f), 8);
		AmethystStyle.StrokeRounded(val, flag ? A(current.Accent, 0.5f) : A(Color.white, 0.08f), 8, 1);
		DrawText(new Rect(val.x + 12f, val.y, val.width - 48f, val.height), label, _rowLabelLine);
		DrawText(new Rect(val.x + w - 40f, val.y, 34f, val.height), (action == null) ? "↗" : string.Empty, _arrow);
		if (GUI.Button(val, GUIContent.none, _invisible))
		{
			if (action != null)
			{
				action();
			}
			else if (!string.IsNullOrEmpty(url))
			{
				OpenLink(url);
			}
		}
		y += 34f;
	}

	private static void CheckForUpdates()
	{
		if (AmethystUpdater.Busy)
		{
			AmethystToast.Push(AmethystText.T("CheckUpdate"), AmethystText.T("UpdateBusy"), 3f, AmethystNotifyKind.Info);
			return;
		}
		try
		{
			AmethystUpdaterHost.Instance?.BeginCheck();
		}
		catch
		{
		}
		AmethystToast.Push(AmethystText.T("CheckUpdate"), AmethystText.T("UpdateChecking"), 2.5f, AmethystNotifyKind.Info);
	}

	private void DrawGuard(float x, ref float y, float w)
	{
		string action = AmethystConfig.AntiCheatAction != null ? AmethystConfig.AntiCheatAction.Value : "Null";
		bool showThreshold = action == "Kick" || action == "ErrorKick" || action == "Ban";
		float body = Rows(5) + (showThreshold ? SliderRowHeight : 0f);

		Rect val = Card(x, ref y, w, AmethystText.T("AntiCheatMaster"), body);
		float y2 = val.y;
		Toggle(val.x, ref y2, val.width, AmethystText.T("AntiCheatMaster"), AmethystConfig.AntiCheat);
		ActionCycle(val.x, ref y2, val.width, AmethystText.T("ReactToCheater"), AmethystConfig.AntiCheatAction, AntiCheatVals, AntiCheatDisp);
		if (showThreshold)
		{
			SliderInt(val.x, ref y2, val.width, AmethystText.T("CheaterActionThreshold"), AmethystConfig.CheatActionThreshold, 1, 8);
		}
		Toggle(val.x, ref y2, val.width, AmethystText.T("AntiCheatNotify"), AmethystConfig.AntiCheatNotify);
		Toggle(val.x, ref y2, val.width, AmethystText.T("AntiCheatDiscard"), AmethystConfig.AntiCheatDiscard);
		Toggle(val.x, ref y2, val.width, AmethystText.T("AntiCheatPlatform"), AmethystConfig.AntiCheatPlatform);

		val = Card(x, ref y, w, AmethystText.T("AntiCheatProtections"), Rows(7));
		y2 = val.y;
		Toggle(val.x, ref y2, val.width, AmethystText.T("AntiCrash"), AmethystConfig.AntiCrashProtect);
		Toggle(val.x, ref y2, val.width, AmethystText.T("AntiKick"), AmethystConfig.AntiKickProtect);
		Toggle(val.x, ref y2, val.width, AmethystText.T("AntiOverload"), AmethystConfig.AntiOverloadProtect);
		Toggle(val.x, ref y2, val.width, AmethystText.T("BlockServerTeleports"), AmethystConfig.BlockServerTeleportsProtect);
		Toggle(val.x, ref y2, val.width, AmethystText.T("BlockUnauthorizedUpdates"), AmethystConfig.BlockUnauthorizedUpdatesProtect);
		Toggle(val.x, ref y2, val.width, AmethystText.T("BypassDisconnectPenalty"), AmethystConfig.BypassDisconnectPenaltyProtect);
		Toggle(val.x, ref y2, val.width, AmethystText.T("ForceDtls"), AmethystConfig.ForceDtlsProtect);

		Amethyst.Anticheat.AnticheatSettings.Apply();
	}

	private void DrawLocal(float x, ref float y, float w)
	{
		Rect val = Card(x, ref y, w, AmethystText.T("OtherAppearance"), Rows(4));
		float y2 = val.y;
		CycleRow(val.x, ref y2, val.width, AmethystText.T("BodyShape"), BodyShapeName(AmethystConfig.BodyShape != null ? AmethystConfig.BodyShape.Value : 0), delegate
		{
			if (AmethystConfig.BodyShape == null) return;
			Amethyst.Patches.AmethystBodyShape.CaptureAll();
			AmethystConfig.BodyShape.Value = (AmethystConfig.BodyShape.Value + 1) % 4;
			Amethyst.Patches.AmethystBodyShape.Apply();
		});
		CycleRow(val.x, ref y2, val.width, AmethystText.T("FestiveDecor"), FestiveDecorName(AmethystConfig.FestiveDecor != null ? AmethystConfig.FestiveDecor.Value : 0), delegate
		{
			if (AmethystConfig.FestiveDecor == null) return;
			AmethystConfig.FestiveDecor.Value = (AmethystConfig.FestiveDecor.Value + 1) % 3;
			Amethyst.Patches.AmethystFestiveDecor.ApplyLive();
		});
		Toggle(val.x, ref y2, val.width, AmethystText.T("UnlockAllCosmetics"), AmethystConfig.UnlockAllCosmetics);
		CycleRow(val.x, ref y2, val.width, AmethystText.T("MeetingSound"), Amethyst.Patches.AmethystMeetingSoundCatalog.Name(AmethystConfig.MeetingSound != null ? AmethystConfig.MeetingSound.Value : 0), delegate
		{
			if (AmethystConfig.MeetingSound == null) return;
			AmethystConfig.MeetingSound.Value = (Mathf.Clamp(AmethystConfig.MeetingSound.Value, 0, Amethyst.Patches.AmethystMeetingSoundCatalog.Max) + 1) % (Amethyst.Patches.AmethystMeetingSoundCatalog.Max + 1);
			Amethyst.Patches.AmethystMeetingSound.Refresh();
		});
		bool mapOn = AmethystConfig.MiniMap != null && AmethystConfig.MiniMap.Value;
		val = Card(x, ref y, w, AmethystText.T("OtherHud"), Rows(3) + SliderRowHeight + (mapOn ? SliderRowHeight : 0f));
		y2 = val.y;
		Slider(val.x, ref y2, val.width, AmethystText.T("AbilityUiScale"), AmethystConfig.AbilityUiScale, 0.1f, 1.5f, "0.00", 0.01f);
		Toggle(val.x, ref y2, val.width, AmethystText.T("ShowKeyGuide"), AmethystConfig.ShowKeyGuide);
		Toggle(val.x, ref y2, val.width, AmethystText.T("SkipKillAnimation"), AmethystConfig.SkipKillAnimation);
		Toggle(val.x, ref y2, val.width, AmethystText.T("MiniMap"), AmethystConfig.MiniMap);
		if (mapOn)
		{
			Slider(val.x, ref y2, val.width, AmethystText.T("MiniMapScale"), AmethystConfig.MiniMapScale, 0.5f, 1.5f, "0.00", 0.05f);
		}
		val = Card(x, ref y, w, AmethystText.T("OtherChat"), Rows(4) + SliderRowHeight);
		y2 = val.y;
		SliderInt(val.x, ref y2, val.width, AmethystText.T("ChatHistoryLimitLabel"), AmethystConfig.ChatHistoryLimit, 20, 120);
		CycleRow(val.x, ref y2, val.width, AmethystText.T("ChatFont"), AmethystChatFont.Title(AmethystConfig.ChatFont.Value), delegate
		{
			AmethystConfig.ChatFont.Value = AmethystChatFont.Next(AmethystConfig.ChatFont.Value);
			AmethystChatFont.RefreshAll();
		});
		Toggle(val.x, ref y2, val.width, AmethystText.T("ForceShowChatOverlay"), AmethystConfig.VisualAlwaysShowChat);
		Toggle(val.x, ref y2, val.width, AmethystText.T("BetterChatLabel"), AmethystConfig.BetterChat);
		Toggle(val.x, ref y2, val.width, AmethystText.T("DarkChatThemeLabel"), AmethystConfig.DarkChatTheme);
		val = Card(x, ref y, w, AmethystText.T("PerfSection"), Rows(1) + SliderRowHeight);
		y2 = val.y;
		SliderInt(val.x, ref y2, val.width, AmethystText.T("FpsLimit"), AmethystConfig.FpsLimit, 60, 240);
		Toggle(val.x, ref y2, val.width, AmethystText.T("PerfProbe"), AmethystConfig.PerfProbe);
		val = Card(x, ref y, w, AmethystText.T("SoulVision"), Rows(3));
		y2 = val.y;
		Toggle(val.x, ref y2, val.width, AmethystText.T("LiveVoteReveal"), AmethystConfig.LiveVoteReveal);
		Toggle(val.x, ref y2, val.width, AmethystText.T("ShowVotedForWhom"), AmethystConfig.ShowVotedForWhom);
		Toggle(val.x, ref y2, val.width, AmethystText.T("DeadZoom"), AmethystConfig.DeadZoom);
	}

	private void DrawModSettings(float x, ref float y, float w)
	{
		Rect val = Card(x, ref y, w, AmethystText.T("Interface"), Rows(2) + SliderRowHeight);
		float y2 = val.y;
		CycleRow(val.x, ref y2, val.width, AmethystText.T("Language"), AmethystText.LangName, delegate
		{
			AmethystText.Toggle();
		});
		Slider(val.x, ref y2, val.width, AmethystText.T("MenuScale"), AmethystConfig.MenuScale, 0.7f, 1.8f, "0.00", 0.01f);
		Toggle(val.x, ref y2, val.width, AmethystText.T("OnScreenMenuButton"), AmethystConfig.MenuButton);
		val = Card(x, ref y, w, AmethystText.T("Hotkeys"), Rows(3));
		y2 = val.y;
		KeyRow(val.x, ref y2, val.width, AmethystText.T("OpenMenuKey"), AmethystConfig.MenuKey);
		KeyRow(val.x, ref y2, val.width, AmethystText.T("LobbyCode"), AmethystConfig.CopyCodeKey);
		KeyRow(val.x, ref y2, val.width, AmethystText.T("RecapCopyKey"), AmethystConfig.RecapKey);
	}

	private void DrawEmpty(Rect area, AmethystIcon icon, string msg)
	{
		AmethystPalette current = AmethystStyle.Current;
		float num = 66f;
		Rect r = default(Rect);
		r = new Rect(area.center.x - num / 2f, area.y + area.height * 0.3f, num, num);
		AmethystStyle.FillRounded(new Rect(r.x - 12f, r.y - 12f, num + 24f, num + 24f), A(current.Accent, 0.06f), 22);
		AmethystIcons.Draw(icon, r, A(current.Muted, 0.55f));
		DrawText(new Rect(area.x, r.yMax + 16f, area.width, 24f), msg, _centerMuted);
	}

	private void InfoRow(float x, ref float y, float w, string label, string value)
	{
		float num = w * 0.5f;
		float num2 = w * 0.5f - 2f;
		float num3 = Mathf.Max(WrapHeight(_mutedWrap, label, num), WrapHeight(_valueWrap, value, num2));
		float num4 = Mathf.Max(28f, num3);
		DrawText(new Rect(x + 2f, y, num, num4), label, _mutedWrap);
		DrawText(new Rect(x + w * 0.5f, y, num2, num4), value, _valueWrap);
		y += Mathf.Max(30f, num3 + 2f);
	}

	private float InfoRowHeight(float w, string label, string value)
	{
		float num = Mathf.Max(WrapHeight(_mutedWrap, label, w * 0.5f), WrapHeight(_valueWrap, value, w * 0.5f - 2f));
		return Mathf.Max(30f, num + 2f);
	}

	private float CardBodyWidth(float w)
	{
		return ((_cardCols > 1) ? _cardColW : w) - 36f;
	}

	private static float WrapHeight(GUIStyle style, string text, float width)
	{
		if (style == null || string.IsNullOrEmpty(text))
		{
			return 0f;
		}
		float num = Mathf.Max(1f, width);
		float num2 = style.CalcHeight(new GUIContent("Ag"), num);
		return Mathf.Min(style.CalcHeight(new GUIContent(text), num), num2 * 4f);
	}

	[HideFromIl2Cpp]
	private void Toggle(float x, ref float y, float w, string label, ConfigEntry<bool> entry)
	{
		if (entry == null)
		{
			y += 34f;
			return;
		}
		if (Cull(y, 34f))
		{
			y += 34f;
			return;
		}
		Rect val = default(Rect);
		val = new Rect(x, y, w, 30f);
		bool flag = AmethystPlatform.IsAndroid && string.Equals(((ConfigEntryBase)entry).Definition.Key, "MenuButton", StringComparison.Ordinal);
		if (flag && !entry.Value)
		{
			entry.Value = true;
		}
		if (!flag)
		{
			HoverFill(val);
		}
		if (!flag && GUI.Button(val, GUIContent.none, _invisible))
		{
			entry.Value = !entry.Value;
			if (string.Equals(((ConfigEntryBase)entry).Definition.Key, "MuteLobbyMusic", StringComparison.Ordinal))
			{
				try
				{
					LobbyBehaviour instance = LobbyBehaviour.Instance;
					if ((Object)(object)instance != (Object)null)
					{
						if (entry.Value)
						{
							AmethystLobbyMusicFix.MuteNow(instance);
						}
						else
						{
							AmethystLobbyMusicFix.UnmuteNow(instance);
						}
					}
				}
				catch
				{
				}
			}
			if (string.Equals(((ConfigEntryBase)entry).Definition.Key, "MapRoleColor", StringComparison.Ordinal))
			{
				try
				{
					AmethystMapRoleColor.Refresh();
				}
				catch
				{
				}
			}
		}
		DrawText(new Rect(val.x + 10f, val.y, val.width - 62f, val.height), label, flag ? _muted : _rowLabelLine);
		DrawPill(new Rect(val.xMax - 50f, val.y + (val.height - 24f) / 2f, 46f, 24f), flag || entry.Value, entry, flag);
		y += 34f;
	}

	[HideFromIl2Cpp]
	private void Slider(float x, ref float y, float w, string label, ConfigEntry<float> entry, float min, float max, string fmt, float step = 0f)
	{
		if (entry == null)
		{
			y += 34f;
			return;
		}
		if (Cull(y, 50f))
		{
			y += 50f;
			return;
		}
		AmethystPalette current = AmethystStyle.Current;
		DrawText(new Rect(x + 10f, y, w - 62f, 22f), label, _rowLabelLine);
		bool flag = entry == AmethystConfig.MenuScale;
		if (flag && !_menuScaleDragging && !_menuScaleDraftActive)
		{
			_menuScaleDraft = entry.Value;
		}
		Rect val = new Rect(x + w - 58f, y, 54f, 22f);
		y += 26f;
		Rect r = default(Rect);
		Rect r2 = default(Rect);
		Rect track = default(Rect);
		if (step > 0f)
		{
			r = new Rect(x + 8f, y - 3f, 24f, 20f);
			r2 = new Rect(x + w - 24f - 8f, y - 3f, 24f, 20f);
			track = new Rect(r.xMax + 8f, y + 2f, r2.x - r.xMax - 16f, 8f);
		}
		else
		{
			track = new Rect(x + 10f, y + 2f, w - 20f, 8f);
		}
		int hashCode = label.GetHashCode();
		Event current2 = Event.current;
		Rect val2 = default(Rect);
		val2 = new Rect(track.x - 8f, track.y - 10f, track.width + 16f, 28f);
		if (current2 != null && (int)current2.type == 0 && val2.Contains(current2.mousePosition))
		{
			_slider = hashCode;
			if (flag)
			{
				_menuScaleDraft = entry.Value;
				_menuScaleDraftActive = true;
				_menuScaleDragging = true;
			}
			current2.Use();
		}
		if (_slider == hashCode && current2 != null)
		{
			if ((int)current2.type == 3 || (int)current2.type == 0)
			{
				float num = Mathf.Lerp(min, max, Mathf.Clamp01((current2.mousePosition.x - track.x) / track.width));
				if (flag)
				{
					_menuScaleDraft = num;
				}
				else
				{
					entry.Value = num;
				}
				current2.Use();
			}
			else if ((int)current2.type == 1)
			{
				if (flag && _menuScaleDraftActive)
				{
					entry.Value = Mathf.Clamp(_menuScaleDraft, min, max);
					_menuScaleDraftActive = false;
				}
				if (flag)
				{
					_menuScaleDragging = false;
				}
				_slider = 0;
				current2.Use();
			}
		}
		if (flag && _menuScaleDragging && !Input.GetMouseButton(0))
		{
			entry.Value = Mathf.Clamp(_menuScaleDraft, min, max);
			_menuScaleDraftActive = false;
			_menuScaleDragging = false;
			_slider = 0;
		}
		if (step > 0f)
		{
			float num2 = ((flag && _menuScaleDraftActive) ? _menuScaleDraft : entry.Value);
			if (StepBtn(r, "-", current))
			{
				CommitSlider(entry, flag, Mathf.Clamp(num2 - step, min, max));
			}
			if (StepBtn(r2, "+", current))
			{
				CommitSlider(entry, flag, Mathf.Clamp(num2 + step, min, max));
			}
		}
		float num3 = ((flag && _menuScaleDraftActive) ? _menuScaleDraft : entry.Value);
		DrawText(val, num3.ToString(fmt), _value);
		float t = Mathf.InverseLerp(min, max, num3);
		DrawSliderTrack(track, t);
		y += 24f;
	}

	private void CommitSlider(ConfigEntry<float> entry, bool deferred, float v)
	{
		if (deferred)
		{
			_menuScaleDraft = v;
			_menuScaleDraftActive = false;
			_menuScaleDragging = false;
			_slider = 0;
		}
		entry.Value = v;
	}

	private bool StepBtn(Rect r, string label, AmethystPalette p)
	{
		bool flag = r.Contains(M);
		AmethystStyle.FillRounded(r, flag ? p.ButtonHover : p.Button, 6);
		AmethystStyle.StrokeRounded(r, A(Color.white, flag ? 0.1f : 0.06f), 6, 1);
		Color textColor = _arrow.normal.textColor;
		_arrow.normal.textColor = (flag ? p.Text : A(p.Text, 0.72f));
		DrawText(r, label, _arrow);
		_arrow.normal.textColor = textColor;
		return GUI.Button(r, GUIContent.none, _invisible);
	}

	[HideFromIl2Cpp]
	private void DrawSliderTrack(Rect track, float t)
	{
		AmethystPalette current = AmethystStyle.Current;
		t = Mathf.Clamp01(t);
		float num = track.x + track.width * t;
		AmethystStyle.FillRounded(track, current.Button, 4);
		AmethystStyle.FillRounded(new Rect(track.x, track.y, Mathf.Max(6f, track.width * t), track.height), current.Accent, 4);
		float num2 = track.y + track.height / 2f;
		AmethystStyle.FillRounded(new Rect(num - 8f, num2 - 7f, 16f, 16f), A(Color.black, 0.28f), 8);
		AmethystStyle.FillRounded(new Rect(num - 7f, num2 - 8f, 14f, 14f), Color.white, 7);
	}

	[HideFromIl2Cpp]
	private void SliderInt(float x, ref float y, float w, string label, ConfigEntry<int> entry, int min, int max)
	{
		if (entry == null)
		{
			y += 34f;
			return;
		}
		_ = AmethystStyle.Current;
		DrawText(new Rect(x + 10f, y, w - 62f, 22f), label, _rowLabelLine);
		DrawText(new Rect(x + w - 58f, y, 54f, 22f), entry.Value.ToString(), _value);
		y += 26f;
		Rect r = default(Rect);
		r = new Rect(x + 8f, y - 3f, 24f, 20f);
		Rect r2 = default(Rect);
		r2 = new Rect(x + w - 24f - 8f, y - 3f, 24f, 20f);
		if (ArrowButton(r, "-"))
		{
			entry.Value = Mathf.Clamp(entry.Value - 1, min, max);
		}
		if (ArrowButton(r2, "+"))
		{
			entry.Value = Mathf.Clamp(entry.Value + 1, min, max);
		}
		Rect track = default(Rect);
		track = new Rect(r.xMax + 8f, y + 2f, r2.x - r.xMax - 16f, 8f);
		int hashCode = label.GetHashCode();
		Event current = Event.current;
		Rect val = default(Rect);
		val = new Rect(track.x, track.y - 10f, track.width, 28f);
		if (current != null && (int)current.type == 0 && val.Contains(current.mousePosition))
		{
			_slider = hashCode;
			current.Use();
		}
		if (_slider == hashCode && current != null)
		{
			if ((int)current.type == 3 || (int)current.type == 0)
			{
				entry.Value = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp((float)min, (float)max, Mathf.Clamp01((current.mousePosition.x - track.x) / track.width))), min, max);
				current.Use();
			}
			else if ((int)current.type == 1)
			{
				_slider = 0;
				current.Use();
			}
		}
		float t = Mathf.InverseLerp((float)min, (float)max, (float)entry.Value);
		DrawSliderTrack(track, t);
		y += 24f;
	}

	private bool ArrowButton(Rect r, string glyph)
	{
		return StepBtn(r, glyph, AmethystStyle.Current);
	}

	[HideFromIl2Cpp]
	private void CycleRow(float x, ref float y, float w, string label, string valueText, Action onClick, Action onLeft = null)
	{
		if (Cull(y, 34f))
		{
			y += 34f;
			return;
		}
		Rect val = default(Rect);
		val = new Rect(x, y, w, 30f);
		HoverFill(val);
		DrawText(new Rect(val.x + 12f, val.y, val.width * 0.45f, val.height), label, _rowLabelLine);
		if (onLeft != null)
		{
			float num = val.width * 0.45f;
			float num2 = 40f;
			try
			{
				if (_value != null)
				{
					num2 = Mathf.Clamp(_valueC.CalcSize(new GUIContent(valueText)).x + 16f, 36f, num);
				}
			}
			catch
			{
			}
			Rect r = default(Rect);
			r = new Rect(val.xMax - 22f - 4f, val.y + 2f, 22f, val.height - 4f);
			Rect r2 = default(Rect);
			r2 = new Rect(r.x - num2 - 22f, r.y, 22f, r.height);
			if (ArrowButton(r2, "◂"))
			{
				onLeft();
			}
			if (ArrowButton(r, "▸"))
			{
				onClick();
			}
			DrawText(new Rect(r2.xMax, val.y, num2, val.height), valueText, _valueC);
		}
		else
		{
			if (GUI.Button(val, GUIContent.none, _invisible))
			{
				onClick();
			}
			DrawText(new Rect(val.x + val.width - 168f, val.y, 164f, val.height), valueText + "   ▸", _value);
		}
		y += 34f;
	}

	[HideFromIl2Cpp]
	private void KeyRow(float x, ref float y, float w, string label, ConfigEntry<KeyCode> entry)
	{
		if (entry == null)
		{
			y += 34f;
			return;
		}
		if (Cull(y, 34f))
		{
			y += 34f;
			return;
		}
		AmethystPalette current = AmethystStyle.Current;
		Rect r = default(Rect);
		r = new Rect(x, y, w, 30f);
		HoverFill(r);
		DrawText(new Rect(r.x + 12f, r.y, r.width * 0.5f, r.height), label, _rowLabelLine);
		bool flag = _rebinding && _rebindTarget == entry;
		bool flag2 = entry == AmethystConfig.MenuKey;
		float num = (flag ? 132f : 96f);
		Rect val = default(Rect);
		val = new Rect(r.xMax - num - 4f, r.y + (r.height - 24f) / 2f, num, 24f);
		AmethystStyle.FillRounded(val, flag ? A(current.Accent, 0.85f) : A(Color.white, 0.06f), 7);
		AmethystStyle.StrokeRounded(val, flag ? A(current.Accent, 0.9f) : A(Color.white, 0.1f), 7, 1);
		_keyBadge.normal.textColor = (flag ? Color.white : current.Text);
		string text = (flag ? AmethystText.T("PressAKey") : (((int)entry.Value == 0) ? "—" : ((object)entry.Value).ToString()));
		DrawText(val, text, _keyBadge);
		Event current2 = Event.current;
		if (!flag && !flag2)
		{
			Rect val2 = default(Rect);
			val2 = new Rect(val.x - 26f, val.y, 22f, 24f);
			bool flag3 = current2 != null && val2.Contains(current2.mousePosition);
			AmethystStyle.FillRounded(val2, flag3 ? A(new Color(0.9f, 0.3f, 0.3f), 0.3f) : A(Color.white, 0.06f), 6);
			AmethystIcons.Draw(AmethystIcon.Trash, new Rect(val2.x + 5f, val2.y + 5f, 14f, 14f), (Color)(flag3 ? new Color(0.95f, 0.5f, 0.5f) : A(current.Muted, 0.9f)));
			if (GUI.Button(val2, GUIContent.none, _invisible))
			{
				entry.Value = (KeyCode)0;
				_rebinding = false;
				_rebindTarget = null;
				Rebinding = false;
			}
		}
		bool num2 = !flag2 && current2 != null && (int)current2.type == 0 && current2.button == 1 && val.Contains(current2.mousePosition);
		bool flag4 = GUI.Button(val, GUIContent.none, _invisible);
		if (num2)
		{
			entry.Value = (KeyCode)0;
			_rebinding = false;
			_rebindTarget = null;
			Rebinding = false;
			current2.Use();
		}
		else if (flag4)
		{
			if (flag)
			{
				_rebinding = false;
				_rebindTarget = null;
			}
			else
			{
				_rebinding = true;
				_rebindTarget = entry;
			}
			Rebinding = _rebinding;
		}
		y += 34f;
	}

	private void HandleRebindCapture()
	{
		Rebinding = _rebinding;
		if (!_rebinding || _rebindTarget == null)
		{
			return;
		}
		Event current = Event.current;
		if (current != null && (int)current.type == 4)
		{
			KeyCode keyCode = current.keyCode;
			if ((int)keyCode == 27)
			{
				_rebinding = false;
				_rebindTarget = null;
			}
			else if ((int)keyCode != 0)
			{
				_rebindTarget.Value = keyCode;
				_rebinding = false;
				_rebindTarget = null;
			}
			Rebinding = _rebinding;
			current.Use();
		}
	}

	[HideFromIl2Cpp]
	private void DrawPill(Rect track, bool on, object key, bool disabled = false)
	{
		AmethystPalette current = AmethystStyle.Current;
		int radius = Mathf.RoundToInt(track.height / 2f);
		if (disabled)
		{
			AmethystStyle.FillRounded(track, A(current.Button, 0.4f), radius);
			AmethystStyle.StrokeRounded(track, A(Color.white, 0.03f), radius, 1);
			float num = track.height - 6f;
			int radius2 = Mathf.RoundToInt(num / 2f);
			AmethystStyle.FillRounded(new Rect(track.xMax - num - 3f, track.y + 3f, num, num), A(current.Muted, 0.4f), radius2);
			return;
		}
		float num2 = (on ? 1f : 0f);
		float value = num2;
		float value2 = 0f;
		if (key != null)
		{
			if (!_pillAnim.TryGetValue(key, out value))
			{
				value = num2;
			}
			_pillVel.TryGetValue(key, out value2);
			if (Event.current != null && (int)Event.current.type == 7)
			{
				float num3 = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
				value2 += (-300f * (value - num2) - 24f * value2) * num3;
				value += value2 * num3;
				_pillAnim[key] = value;
				_pillVel[key] = value2;
			}
		}
		float num4 = Mathf.Clamp01(value);
		float num5 = Mathf.Clamp(value, -0.12f, 1.12f);
		if (num4 > 0.01f)
		{
			AmethystStyle.FillRounded(track, Color.Lerp(current.Button, current.Accent, num4), radius);
		}
		else
		{
			AmethystStyle.FillRounded(track, current.Button, radius);
		}
		if (num4 < 0.99f)
		{
			AmethystStyle.StrokeRounded(track, A(Color.white, 0.06f * (1f - num4)), radius, 1);
		}
		float num6 = track.height - 6f;
		float num7 = Mathf.Lerp(track.x + 3f, track.xMax - num6 - 3f, num5);
		int radius3 = Mathf.RoundToInt(num6 / 2f);
		AmethystStyle.FillRounded(new Rect(num7, track.y + 4f, num6, num6), A(Color.black, 0.22f), radius3);
		AmethystStyle.FillRounded(new Rect(num7, track.y + 3f, num6, num6), Color.Lerp(current.Muted, Color.white, num4), radius3);
	}

	private static float Frac(float v)
	{
		return v - Mathf.Floor(v);
	}

	private void DrawStars(float w, float h)
	{
		if (Event.current != null && (int)Event.current.type == 7)
		{
			float unscaledTime = Time.unscaledTime;
			for (int i = 0; i < 26; i++)
			{
				float num = Frac((float)i * 0.618034f + 0.11f);
				float num2 = Frac((float)i * 0.7548777f + 0.29f);
				float num3 = Frac(num2 + 0.02f * unscaledTime * (0.4f + num));
				float num4 = 1.3f + 1.7f * num2;
				float num5 = 0.5f + 0.5f * Mathf.Sin(unscaledTime * (0.7f + num) + (float)i);
				Color c = ((i % 5 == 0) ? AmethystStyle.Current.Accent : Color.white);
				AmethystStyle.FillRounded(new Rect(num * w, num3 * h, num4, num4), A(c, 0.05f + 0.06f * num5), 1);
			}
		}
	}

	private const int BrandGradSteps = 32;

	private const float BrandGradSpeed = 12f;

	private static int BrandWrap(int i) => (i % BrandGradSteps + BrandGradSteps) % BrandGradSteps;

	private static string BrandText(AmethystPalette p, float fade)
		=> GradientText(AmethystText.T("PanelTitle"), p, fade);

	private static string GradientText(string text, AmethystPalette p, float fade)
	{
		if (string.IsNullOrEmpty(text)) return text;

		Color.RGBToHSV(p.Accent, out float h, out float s, out float v);
		s = Mathf.Max(s, 0.72f);
		v = Mathf.Max(v, 0.88f);

		int phase = (int)(Time.unscaledTime * BrandGradSpeed);

		StringBuilder sb = _brandBuilder;
		sb.Length = 0;

		for (int i = 0; i < text.Length; i++)
		{
			char ch = text[i];
			if (ch == ' ')
			{
				sb.Append(' ');
				continue;
			}

			int idx = BrandWrap(phase - i);
			float t = idx / (float)BrandGradSteps;
			float w = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f);
			float spark = Mathf.Pow(w, 6f);
			float deep = Mathf.Pow(1f - w, 3f);

			float hh = Mathf.Repeat(h + Mathf.Lerp(-0.06f, 0.06f, w), 1f);
			float ss = Mathf.Clamp01(Mathf.Lerp(Mathf.Lerp(s, 1f, deep * 0.35f), s * 0.5f, spark));
			float vv = Mathf.Clamp01(Mathf.Lerp(Mathf.Lerp(v, v * 0.78f, deep), 1f, spark));

			sb.Append("<color=#");
			Color c = Color.HSVToRGB(hh, ss, vv);
			c.a = Mathf.Clamp01(fade);
			sb.Append(ColorUtility.ToHtmlStringRGBA(c));
			sb.Append('>');
			sb.Append(ch);
			sb.Append("</color>");
		}

		return sb.ToString();
	}

	private void HoverFill(Rect r)
	{
		if (Event.current != null && (int)Event.current.type == 7 && r.Contains(Event.current.mousePosition))
		{
			AmethystPalette current = AmethystStyle.Current;
			AmethystStyle.FillRounded(r, A(current.Accent, 0.06f), 8);
			AmethystStyle.FillRounded(new Rect(r.x, r.y, r.width * 0.42f, r.height), A(current.Accent, 0.05f), 8);
			AmethystStyle.FillRounded(new Rect(r.x + 1f, r.y + 4f, 3f, r.height - 8f), current.Accent, 2);
		}
	}

	private static void OpenLink(string url)
	{
		if (string.IsNullOrEmpty(url))
		{
			return;
		}
		try
		{
			GUIUtility.systemCopyBuffer = url;
		}
		catch
		{
		}
		if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
		{
			try
			{
				Application.OpenURL(url);
			}
			catch
			{
			}
		}
		AmethystToast.Push(AmethystText.T("Link"), AmethystText.T("CopiedToClipboard"), 3f, AmethystNotifyKind.Info);
	}

	private static string KeyName(ConfigEntry<KeyCode> key)
	{
		if (key == null)
		{
			return "?";
		}
		return ((object)key.Value).ToString();
	}

	private static Color A(Color c, float a)
	{
		return new Color(c.r, c.g, c.b, a);
	}

	private static Rect LerpRect(Rect a, Rect b, float t)
	{
		return new Rect(Mathf.Lerp(a.x, b.x, t), Mathf.Lerp(a.y, b.y, t), Mathf.Lerp(a.width, b.width, t), Mathf.Lerp(a.height, b.height, t));
	}

	private static string Hex(Color c)
	{
		Color32 val = c;
		return val.r.ToString("X2") + val.g.ToString("X2") + val.b.ToString("X2");
	}

	private void PrewarmIfNeeded()
	{
		if (_prewarmed || !AmethystMenuButton.AtMainMenu())
		{
			return;
		}
		_prewarmed = true;
		try
		{
			Build();
		}
		catch
		{
			_built = false;
		}
		try
		{
			PrewarmFonts();
		}
		catch
		{
		}
		try
		{
			AmethystStyle.PrewarmTextures();
		}
		catch
		{
		}
		try
		{
			ManualLogSource logger = AmethystPlugin.Logger;
			if (logger != null)
			{
				logger.LogInfo((object)"[Menu] prewarm done");
			}
		}
		catch
		{
		}
	}

	private void PrewarmFonts()
	{
		string text = AmethystText.AllTextForPrewarm();
		if (!string.IsNullOrEmpty(text))
		{
			HashSet<string> seen = new HashSet<string>();
			WarmUnique(_brand, text, seen);
			WarmUnique(_verPill, text, seen);
			WarmUnique(_cardTitle, text, seen);
			WarmUnique(_rowLabel, text, seen);
			WarmUnique(_rowLabelLine, text, seen);
			WarmUnique(_value, text, seen);
			WarmUnique(_valueC, text, seen);
			WarmUnique(_muted, text, seen);
			WarmUnique(_footer, text, seen);
			WarmUnique(_mutedWrap, text, seen);
			WarmUnique(_valueWrap, text, seen);
			WarmUnique(_btnLabel, text, seen);
			WarmUnique(_centerMuted, text, seen);
			WarmUnique(_arrow, text, seen);
			WarmUnique(_smallBtn, text, seen);
			WarmUnique(_rowName, text, seen);
			WarmUnique(_rowInfo, text, seen);
			WarmUnique(_tabStyle, text, seen);
			WarmUnique(_sectionTitle, text, seen);
			WarmUnique(_keyBadge, text, seen);
			WarmUnique(_star, text, seen);
		}
	}

	private static void WarmUnique(GUIStyle style, string text, HashSet<string> seen)
	{
		if (style == null || string.IsNullOrEmpty(text))
		{
			return;
		}
		try
		{
			Font val = (((Object)(object)style.font != (Object)null) ? style.font : GUI.skin.font);
			if (!((Object)(object)val == (Object)null))
			{
				string item = ((Object)val).GetInstanceID() + "|" + style.fontSize + "|" + (int)style.fontStyle;
				if (seen.Add(item))
				{
					val.RequestCharactersInTexture(text, style.fontSize, style.fontStyle);
				}
			}
		}
		catch
		{
		}
	}

	private void Build()
	{
		Font font = AmethystFont.GetFont();
		if (!_built || !((Object)(object)font == (Object)(object)_lastBuiltFont))
		{
			_built = true;
			_lastBuiltFont = font;
			AmethystPalette current = AmethystStyle.Current;
			_windowBg = new GUIStyle();
			_invisible = new GUIStyle();
			_brand = Label(current.Text, 24, (FontStyle)1, (TextAnchor)3);
			_verPill = Label(current.Accent, 12, (FontStyle)0, (TextAnchor)4);
			_cardTitle = Label(current.Text, 13, (FontStyle)1, (TextAnchor)3);
			_rowLabel = Label(current.Text, 18, (FontStyle)1, (TextAnchor)3);
			_rowLabel.wordWrap = true;
			_rowLabelLine = Label(current.Text, 18, (FontStyle)1, (TextAnchor)3);
			_rowLabelLine.wordWrap = false;
			_rowLabelLine.clipping = (TextClipping)1;
			_value = Label(current.Accent, 16, (FontStyle)1, (TextAnchor)5);
			_valueC = Label(current.Accent, 16, (FontStyle)1, (TextAnchor)4);
			_muted = Label(current.Muted, 16, (FontStyle)0, (TextAnchor)3);
			_mutedWrap = Label(current.Muted, 16, (FontStyle)0, (TextAnchor)3);
			_mutedWrap.wordWrap = true;
			_valueWrap = Label(current.Accent, 16, (FontStyle)0, (TextAnchor)5);
			_valueWrap.wordWrap = true;
			_footer = Label(current.Muted, 12, (FontStyle)0, (TextAnchor)3);
			_btnLabel = Label(current.Accent, 16, (FontStyle)1, (TextAnchor)4);
			_centerMuted = Label(A(current.Muted, 0.8f), 14, (FontStyle)0, (TextAnchor)4);
			_chevron = Label(A(current.Muted, 0.8f), 14, (FontStyle)0, (TextAnchor)4, customFont: false);
			_arrow = Label(current.Accent, 18, (FontStyle)0, (TextAnchor)4, customFont: false);
				_smallBtn = Label(Color.white, 13, (FontStyle)0, (TextAnchor)4);
			_rowName = Label(current.Text, 14, (FontStyle)1, (TextAnchor)3);
			_rowName.wordWrap = false;
			_rowName.clipping = (TextClipping)1;
			_rowInfo = Label(current.Muted, 16, (FontStyle)0, (TextAnchor)3);
			_rowSub = Label(A(current.Muted, 0.9f), 13, (FontStyle)0, (TextAnchor)5);
			_rowSubDot = Label(A(current.Muted, 0.9f), 12, (FontStyle)0, (TextAnchor)3);
			_rowSubDot.clipping = (TextClipping)1;
			_rowInfo.wordWrap = false;
			_rowInfo.clipping = (TextClipping)1;
			_tabStyle = Label(current.Muted, 14, (FontStyle)1, (TextAnchor)3);
			_railGroup = Label(A(current.Muted, 0.85f), 12, (FontStyle)1, (TextAnchor)3);
			_railGroup.clipping = (TextClipping)1;
			_sectionTitle = Label(current.Text, 20, (FontStyle)1, (TextAnchor)3);
			_keyBadge = Label(current.Text, 12, (FontStyle)0, (TextAnchor)4);
			_star = Label(current.Accent, 20, (FontStyle)0, (TextAnchor)4, customFont: false);
		}
	}

	private static readonly HashSet<string> _layoutWarned = new HashSet<string>();

	private static void DrawText(Rect r, string text, GUIStyle style)
	{
		if (text == null)
		{
			return;
		}
		float need = AmethystLayoutMetrics.TextHeight(style, text, r.width);
		if (need > r.height)
		{
			float delta = need - r.height;
			TextAnchor anchor = style != null ? style.alignment : TextAnchor.UpperLeft;
			int anchorIndex = (int)anchor;
			if (anchorIndex >= 6)
			{
				r.y -= delta;
			}
			else if (anchorIndex >= 3 && anchorIndex <= 5)
			{
				r.y -= delta * 0.5f;
			}
			r.height = need;
			if (AmethystConfig.PerfProbe != null && AmethystConfig.PerfProbe.Value)
			{
				string key = need.ToString("0.0") + "|" + text;
				if (_layoutWarned.Count < 32 && _layoutWarned.Add(key))
				{
					AmethystPlugin.Logger?.LogWarning("[Layout] " + delta.ToString("0.0") + "px: " + text);
				}
			}
		}
		GUI.Label(r, text, style);
	}

	private void LabelFade(Rect r, string text, GUIStyle style)
	{
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		float a = GUI.color.a;
		if (a >= 0.999f)
		{
			DrawText(r, text, style);
			return;
		}
		bool any = false;
		string text2 = ColorTagRx.Replace(text, delegate(Match m)
		{
			any = true;
			return "<color=#" + m.Groups[1].Value + AlphaHex(a) + ">";
		});
		if (!any)
		{
			DrawText(r, text, style);
		}
		else
		{
			DrawText(r, text2, style);
		}
	}

	private static string AlphaHex(float a)
	{
		return Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255).ToString("X2");
	}

	private static GUIStyle Label(Color color, int size, FontStyle style, TextAnchor anchor, bool customFont = true)
	{
		GUIStyle val = new GUIStyle(GUI.skin.label)
		{
			fontSize = size,
			fontStyle = style,
			alignment = anchor,
			richText = true
		};
		if (customFont)
		{
			AmethystFont.ApplyTo(val);
		}
		else
		{
			val.font = null;
		}
		val.normal.textColor = color;
		val.hover.textColor = color;
		val.active.textColor = color;
		val.focused.textColor = color;
		val.onNormal.textColor = color;
		val.onHover.textColor = color;
		val.onActive.textColor = color;
		val.onFocused.textColor = color;
		val.padding = AmethystStyle.Offset(0, 0, 0, 0);
		return val;
	}

	private void Open()
	{
		bool open = _open;
		if (!open)
		{
			_ax = 0f;
			_av = 0f;
			_axFrame = -1;
		}
		_open = true;
		_closeAt = -1f;
		_openAt = (open ? (-1f) : Time.unscaledTime);
		_enterAge = 0f;
		_openDraws = 0;
		_enterClock = 0f;
		_tabClock = 0f;
		_titleClock = 0f;
		_titleAt = Time.unscaledTime;
		_tabAnimAt = _openAt;
		_tabLag = 0.12f;
		_mobileCentered = false;
		try
		{
			Input.simulateMouseWithTouches = true;
		}
		catch
		{
		}
	}

	private void RequestClose()
	{
		if (_open && _closeAt < 0f)
		{
			_closeAt = Time.unscaledTime;
		}
	}

	private void SetTab(int nt)
	{
		if (nt != _tab)
		{
			_tab = nt;
			_tabAnimAt = Time.unscaledTime;
			_tabLag = 0f;
			_tabClock = 0f;
			_titleClock = 0f;
			_scroll = 0f;
			_scrollPending = 0f;
			_scrollGoal = 0f;
		}
	}

	public AmethystMenu()
	{
		_scrollFrame = -1;
		_h = 610f;
		_window = new Rect(300f, 110f, 940f, 610f);
		_closeAt = -1f;
		_fade = 1f;
		_axFrame = -1;
		_openAt = -1f;
		_enterAge = 99f;
		_clockFrame = -1;
		_titleNow = string.Empty;
		_titleAt = -10f;
		_tabAnimAt = -1f;
		_cascade = -100f;
		_cardOuter = Color.white;
		_pillAnim = new Dictionary<object, float>();
		_pillVel = new Dictionary<object, float>();
		_cardCollapsed = new Dictionary<string, bool>();
		_knownCards = new HashSet<string>();
		_cardCols = 1;
		_cardColY = new float[3];
		_cardColX = new float[3];
		_homeTextW = -1f;
	}
}
