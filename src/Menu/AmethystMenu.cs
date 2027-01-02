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
	private const float ToggleRowHeight = 32f;
	private const float SliderRowHeight = 48f;
	private const float CardHeaderHeight = 38f;
	private const float RailW = 176f;
	private const float ContentX = 190f;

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

	private float _anim;

	private int _animFrame;

	private bool _prewarmed;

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

	private bool AnimSettled => _closeAt < 0f && _anim >= 0.97f;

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
		float overlayScale = _drawScale <= 0f ? 1f : _drawScale;
		AmethystLiquidGlass.Sync(_open && AnimSettled && _fade >= 0.97f && !_dragging && _resize == 0,
			new Rect(_window.x * overlayScale, _window.y * overlayScale, _window.width * overlayScale, _window.height * overlayScale));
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
		float baseScale = (Mobile ? Mathf.Clamp((float)Screen.height / 850f, 0.8f, 2.4f) : Mathf.Clamp((float)Screen.height / 1080f, 0.72f, 2.1f));
		float scale = Mathf.Clamp(baseScale * AmethystConfig.MenuScale.Value, 0.5f, 3.2f);
		Matrix4x4 matrix = GUI.matrix;
		GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
		_drawScale = scale;
		float viewW = (float)Screen.width / scale;
		float viewH = (float)Screen.height / scale;
		bool closing = _closeAt >= 0f;
		if (_animFrame != Time.frameCount)
		{
			_animFrame = Time.frameCount;
			float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
			float target = (closing ? 0f : 1f);
			_anim += (target - _anim) * (1f - Mathf.Exp(-18f * dt));
		}
		if (closing && (_anim <= 0.02f || Time.unscaledTime - _closeAt > 0.4f))
		{
			_open = false;
			_closeAt = -1f;
			_collapsed = false;
			_anim = 0f;
			GUI.matrix = matrix;
			return;
		}
		float fade = Mathf.Clamp01(_anim);
		float shiftY = Mathf.Round((1f - fade) * 10f);
		_fade = fade;
		AmethystStyle.Fill(new Rect(0f, 0f, viewW, viewH), new Color(0.02f, 0.02f, 0.022f, 0.34f * fade));
		if (Mobile)
		{
			CenterWindow(viewW, viewH);
		}
		else
		{
			ClampWindow(viewW, viewH);
			if (AnimSettled)
			{
				HandleResize(viewW, viewH);
			}
		}
		HandleDrag(viewW, viewH);
		if (Mathf.Abs(shiftY) >= 1f)
		{
			GUI.matrix *= Matrix4x4.Translate(new Vector3(0f, shiftY, 0f));
		}
		Color color = GUI.color;
		GUI.color = new Color(1f, 1f, 1f, fade);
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
		bool glass = AmethystGlassStyle.Enabled;
		int frameRadius = glass ? 20 : 12;
		Rect windowRect = new Rect(0f, 0f, width, height);
		if (glass)
		{
			AmethystGlassStyle.Window(windowRect, frameRadius, AmethystLiquidGlass.Active);
		}
		else
		{
			AmethystStyle.FillRounded(windowRect, new Color(current.Window.r, current.Window.g, current.Window.b, 0.96f), frameRadius);
			AmethystStyle.StrokeRounded(new Rect(0.5f, 0.5f, width - 1f, height - 1f), A(Color.white, 0.08f), frameRadius, 1);
		}
		DrawHeader(width, current);
		if (_collapsed)
		{
			AmethystPanelWinter.Draw(windowRect, frameRadius);
			AmethystPanelWinter.Rim(windowRect, frameRadius);
			return;
		}
		float railTop = 68f;
		Rect railRect = new Rect(8f, railTop, RailW, height - railTop - 42f);
		if (glass) AmethystGlassStyle.Inset(railRect, 12);
		else AmethystStyle.FillRounded(railRect, A(current.Panel, 0.55f), 10);
		Rect railArea = new Rect(0f, 64f, ContentX, height - 64f - 40f);
		if (Event.current != null && (int)Event.current.type == 6 && railArea.Contains(Event.current.mousePosition))
		{
			SetTab(Mathf.Clamp(_tab + ((Event.current.delta.y > 0f) ? 1 : (-1)), 0, Tabs.Length));
			Event.current.Use();
		}
		float tabTop = 92f;
		float tabSpace = height - 42f - tabTop - 6f;
		float tabStep = Mathf.Min(32f, tabSpace / (float)(Tabs.Length + 1));
		float tabH = 30f;
		float settingsY = Mathf.Max(tabTop + (float)Tabs.Length * tabStep, height - 40f - tabH - 8f);
		Rect settingsRect = new Rect(14f, settingsY, RailW - 12f, tabH);
		Rect tabRect = ((_tab >= Tabs.Length) ? settingsRect : new Rect(14f, tabTop + (float)_tab * tabStep, RailW - 12f, tabH));
		if (!_tabHiInit)
		{
			_tabHi = tabRect;
			_tabHiInit = true;
		}
		if (Event.current != null && (int)Event.current.type == 7)
		{
			_tabHi = LerpRect(_tabHi, tabRect, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
		}
		DrawTabHighlight(_tabHi);
		_railGroup.normal.textColor = A(current.Muted, 0.85f);
		DrawText(new Rect(18f, 72f, RailW - 12f, 16f), AmethystText.T("RailPages"), _railGroup);
		float tabY = tabTop;
		for (int i = 0; i < Tabs.Length; i++)
		{
			Rect r = new Rect(14f, tabY, RailW - 12f, tabH);
			float act = Mathf.Clamp01(1f - Mathf.Abs(r.y - _tabHi.y) / Mathf.Max(1f, tabStep));
			DrawTab(r, i, Tabs[i].Icon, Tabs[i].Name, act);
			tabY += tabStep;
		}
		if (settingsRect.y - 20f > tabY)
		{
			_railGroup.normal.textColor = A(current.Muted, 0.85f);
			DrawText(new Rect(18f, settingsRect.y - 22f, RailW - 12f, 16f), AmethystText.T("RailMod"), _railGroup);
		}
		float settingsAct = Mathf.Clamp01(1f - Mathf.Abs(settingsRect.y - _tabHi.y) / Mathf.Max(1f, tabStep));
		DrawTab(settingsRect, Tabs.Length, AmethystIcon.Gear, AmethystText.T("ModSettings"), settingsAct);
		string title = ((_tab >= 0 && _tab < Tabs.Length) ? Tabs[_tab].Name : AmethystText.T("ModSettings"));
		_sectionTitle.normal.textColor = current.Text;
		DrawText(new Rect(ContentX + 4f, 68f, width - ContentX - 24f, 30f), title, _sectionTitle);
		float scrollPad = AmethystLayoutMetrics.LineHeight(_footer);
		if (scrollPad <= 0f) scrollPad = AmethystLayoutMetrics.LineHeight(_rowLabel);
		float scrollTop = Mathf.Ceil(scrollPad * 0.4f);
		Rect scrollArea = new Rect(ContentX, 100f, width - ContentX - 14f, height - 64f - 36f - 40f);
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
		if (Event.current != null && (int)Event.current.type == 6 && InContent(scrollArea, Event.current.mousePosition))
		{
			_scrollPending += Event.current.delta.y * 20f;
			Event.current.Use();
		}
		Event currentEvent = Event.current;
		if (currentEvent != null)
		{
			if ((int)currentEvent.type == 0)
			{
				_scrollGrab = InContent(scrollArea, currentEvent.mousePosition);
				_scrollLastY = currentEvent.mousePosition.y;
				_scrollMoved = false;
			}
			else if ((int)currentEvent.type == 3 && _scrollGrab && _slider == 0)
			{
				float deltaY = currentEvent.mousePosition.y - _scrollLastY;
				_scrollLastY = currentEvent.mousePosition.y;
				if (!_scrollMoved && Mathf.Abs(deltaY) > 6f)
				{
					_scrollMoved = true;
				}
				if (_scrollMoved)
				{
					_scrollPending -= deltaY;
					currentEvent.Use();
				}
			}
			else if ((int)currentEvent.type == 1)
			{
				if (_scrollGrab && _scrollMoved)
				{
					currentEvent.Use();
				}
				_scrollGrab = false;
				_scrollMoved = false;
			}
		}
		float pad = 4f;
		float contentW = scrollArea.width - 20f;
		Color colorKeep = GUI.color;
		GUI.BeginGroup(scrollArea);
		float scrollOffset = _drawScale > 0f ? Mathf.Round(_scroll * _drawScale) / _drawScale : _scroll;
		float contentTop = scrollTop - scrollOffset;
		float y = contentTop;
		float x = pad;
		Rect area = new Rect(0f, 0f, scrollArea.width, scrollArea.height);
		try
		{
			_inScroll = true;
			_viewH = scrollArea.height;
			BeginCardGrid(pad, contentTop, contentW);
			switch (_tab)
			{
			case 0:
				DrawHome(x, ref y, contentW);
				break;
			case 1:
				DrawLobby(x, ref y, contentW);
				break;
			case 2:
				DrawHost(x, ref y, contentW);
				break;
			case 3:
				DrawLocal(x, ref y, contentW);
				break;
			case 4:
				DrawGuard(x, ref y, contentW);
				break;
			case 5:
				DrawModSettings(x, ref y, contentW);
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
			EndCardGrid(ref y);
			GUI.EndGroup();
			GUI.color = colorKeep;
		}
		float contentHeight = y - contentTop;
		_maxScroll = Mathf.Max(0f, contentHeight - (scrollArea.height - scrollPad));
		if (_maxScroll > 1f)
		{
			float trackH = scrollArea.height - 8f;
			float thumbH = Mathf.Max(28f, trackH * (scrollArea.height / Mathf.Max(contentHeight, 1f)));
			float thumbY = scrollArea.y + 4f + (trackH - thumbH) * (_scroll / _maxScroll);
			AmethystStyle.FillRounded(new Rect(scrollArea.xMax - 5f, scrollArea.y + 4f, 3f, trackH), A(Color.white, 0.05f), 1);
			AmethystStyle.FillRounded(new Rect(scrollArea.xMax - 5f, thumbY, 3f, thumbH), A(current.Accent, 0.55f), 1);
		}
		float footerY = height - 40f + 4f;
		AmethystStyle.Fill(new Rect(ContentX, height - 40f, width - ContentX - 14f, 1f), A(Color.white, 0.06f));
		string footerText = $"{AmethystText.T("Menu")} <color=#{Hex(current.Accent)}><b>{KeyName(AmethystConfig.MenuKey)}</b></color>     {AmethystText.T("LobbyCode")} <color=#{Hex(current.Accent)}><b>{KeyName(AmethystConfig.CopyCodeKey)}</b></color>     {AmethystText.T("Close")} <color=#{Hex(current.Accent)}><b>Esc</b></color>";
		LabelFade(new Rect(ContentX + 4f, footerY, width - ContentX - 24f, 32f), footerText, _footer);
		AmethystPanelWinter.Draw(windowRect, frameRadius);
		AmethystPanelWinter.Rim(windowRect, frameRadius);
	}

	[HideFromIl2Cpp]
	private void DrawHeader(float w, AmethystPalette p)
	{
		_brand.wordWrap = false;
		const float logoSize = 24f;
		bool hasLogo = AmethystLogo.Texture != null;
		if (hasLogo)
		{
			AmethystLogo.Draw(new Rect(14f, 18f, logoSize, logoSize));
		}
		float titleX = hasLogo ? 14f + logoSize + 10f : 14f;
		DrawText(new Rect(titleX, 14f, Mathf.Max(120f, w - titleX - 200f), 34f), BrandText(p, GUI.color.a), _brand);
		if (AmethystVersionChecker.UpdateAvailable)
		{
			Color textColor = _verPill.normal.textColor;
			_verPill.normal.textColor = new Color(1f, 0.45f, 0.45f);
			DrawText(new Rect(w - 262f, 20f, 160f, 20f), AmethystText.T("NewVersionAvailable"), _verPill);
			_verPill.normal.textColor = textColor;
		}
		float titleW = 0f;
		try
		{
			titleW = _brand.CalcSize(new GUIContent(AmethystText.T("PanelTitle"))).x;
		}
		catch
		{
			titleW = 0f;
		}
		Rect pill = new Rect(Mathf.Round(titleX + titleW + 10f), 20f, 62f, 22f);
		if (AmethystGlassStyle.Enabled) AmethystGlassStyle.Control(pill, 7, p.Accent, 0.12f, false);
		else AmethystStyle.FillRounded(pill, A(p.Accent, 0.14f), 6);
		DrawText(pill, "v" + AmethystPlugin.PluginVersion, _verPill);
		Rect minimize = new Rect(w - 92f, 18f, 26f, 24f);
		Rect close = new Rect(w - 58f, 18f, 26f, 24f);
		if (WindowButton(minimize, AmethystIcon.Minimize, p))
		{
			_collapsed = !_collapsed;
		}
		if (WindowButton(close, AmethystIcon.Close, p))
		{
			RequestClose();
		}
		AmethystStyle.Fill(new Rect(0f, 63f, w, 1f), A(Color.white, 0.06f));
	}

	[HideFromIl2Cpp]
	private bool WindowButton(Rect r, AmethystIcon icon, AmethystPalette p)
	{
		bool hover = r.Contains(M);
		if (AmethystGlassStyle.Enabled)
		{
			if (hover) AmethystGlassStyle.Control(r, 8, p.Accent, 0.16f, true);
		}
		else if (hover)
		{
			AmethystStyle.FillRounded(r, A(Color.white, 0.07f), 7);
		}
		AmethystIcons.Draw(icon, new Rect(r.x + r.width / 2f - 7f, r.y + r.height / 2f - 7f, 14f, 14f), hover ? p.Text : p.Muted);
		return GUI.Button(r, GUIContent.none, _invisible);
	}

	private void DrawTabHighlight(Rect r)
	{
		AmethystPalette current = AmethystStyle.Current;
		if (AmethystGlassStyle.Enabled) AmethystGlassStyle.Highlight(r, 10, current.Accent);
		else
		{
			AmethystStyle.FillRounded(r, A(current.Accent, 0.16f), 10);
			AmethystStyle.FillRounded(new Rect(r.x + 3f, r.y + 7f, 3f, r.height - 14f), current.Accent, 2);
		}
	}

	private void DrawTab(Rect r, int index, AmethystIcon icon, string label, float act)
	{
		AmethystPalette current = AmethystStyle.Current;
		bool hover = r.Contains(M);
		bool selected = act > 0.5f;
		if (hover && act < 0.999f)
		{
			if (AmethystGlassStyle.Enabled) AmethystGlassStyle.Control(r, 10, current.Accent, 0.05f * (1f - act), true);
			else AmethystStyle.FillRounded(r, A(Color.white, 0.05f * (1f - act)), 10);
		}
		Color color = Color.Lerp(hover ? A(current.Text, 0.95f) : A(current.Text, 0.62f), current.Accent, act);
		AmethystIcons.Draw(icon, new Rect(r.x + 10f, r.y + r.height / 2f - 9f, 18f, 18f), color);
		_tabStyle.normal.textColor = (selected ? current.Text : (hover ? A(current.Text, 0.92f) : A(current.Text, 0.66f)));
		DrawText(new Rect(r.x + 36f, r.y, r.width - 44f, r.height), label, _tabStyle);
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
		_cardCols = ((!(w >= 1080f)) ? ((!(w >= 620f)) ? 1 : 2) : 3);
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
		if (!_knownCards.Contains(title))
		{
			_knownCards.Add(title);
		}
		_cardCollapsed.TryGetValue(title, out var collapsed);
		float body = (collapsed ? 0f : bodyH + AmethystLayoutMetrics.ExtraLineHeight(_rowLabel));
		bool grid = _cardCols > 1;
		if (grid && !_cardGridInit)
		{
			_cardGridInit = true;
			for (int i = 0; i < _cardCols; i++) _cardColY[i] = y;
		}
		bool fullWidth = grid && body >= 560f;
		int col = 0;
		float cardX = x;
		float cardW = w;
		float cardY;
		if (!grid || fullWidth)
		{
			if (!grid)
			{
				cardY = y;
			}
			else
			{
				cardY = _cardColY[0];
				for (int i = 1; i < _cardCols; i++)
				{
					if (_cardColY[i] > cardY) cardY = _cardColY[i];
				}
			}
		}
		else
		{
			for (int i = 1; i < _cardCols; i++)
			{
				if (_cardColY[i] < _cardColY[col]) col = i;
			}
			cardX = _cardColX[col];
			cardW = _cardColW;
			cardY = _cardColY[col];
		}
		Rect r = new Rect(cardX, cardY, cardW, CardHeaderHeight + body + 12f);
		Rect header = new Rect(r.x, r.y, r.width, CardHeaderHeight);
		Event currentEvent = Event.current;
		if (currentEvent != null && (int)currentEvent.type == 0 && currentEvent.button == 0 && header.Contains(currentEvent.mousePosition))
		{
			collapsed = !collapsed;
			_cardCollapsed[title] = collapsed;
			currentEvent.Use();
		}
		if (!Cull(r.y, r.height))
		{
			if (AmethystGlassStyle.Enabled)
			{
				AmethystGlassStyle.Card(r, currentEvent != null && header.Contains(currentEvent.mousePosition));
			}
			else
			{
				AmethystStyle.FillRounded(r, new Color(current.Panel.r, current.Panel.g, current.Panel.b, 0.93f), 10);
				AmethystStyle.StrokeRounded(r, A(Color.white, 0.07f), 10, 1);
			}
			DrawText(new Rect(r.x + 14f, r.y, r.width - 50f, CardHeaderHeight), title, _cardTitle);
			DrawText(new Rect(r.xMax - 30f, r.y, 20f, CardHeaderHeight), collapsed ? "▸" : "▾", _chevron);
		}
		float nextY = cardY + r.height;
		float stepY = nextY + 12f;
		if (grid & fullWidth)
		{
			for (int i = 0; i < _cardCols; i++) _cardColY[i] = stepY;
		}
		else if (grid)
		{
			_cardColY[col] = stepY;
		}
		y = nextY + 12f;
		if (!collapsed)
		{
			return new Rect(r.x + 14f, r.y + CardHeaderHeight + 8f, r.width - 28f, body);
		}
		return new Rect(-20000f, -20000f, r.width - 28f, body);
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
		float rowH = ToggleRowHeight;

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

		val = Card(x, ref y, w, AmethystText.T("FindGame"), Rows(3));
		y2 = val.y;
		Toggle(val.x, ref y2, val.width, AmethystText.T("RoomInfoDisplay"), AmethystConfig.RoomInfoDisplay);
		Toggle(val.x, ref y2, val.width, AmethystText.T("RoomSortByPlayerCount"), AmethystConfig.RoomSortByPlayerCount);
		Toggle(val.x, ref y2, val.width, AmethystText.T("ExpandLobbySearch"), AmethystConfig.ExpandLobbySearch);

		val = Card(x, ref y, w, AmethystText.T("ColorSnipe"), Rows(2));
		y2 = val.y;
		Toggle(val.x, ref y2, val.width, AmethystText.T("ColorSnipe"), AmethystConfig.ColorSnipe);
		ColorCycle(val.x, ref y2, val.width, AmethystText.T("ColorSnipeId"), AmethystConfig.ColorSnipeId);

		val = Card(x, ref y, w, AmethystText.T("OtherLobbyMusic"), Rows(2));
		y2 = val.y;
		Toggle(val.x, ref y2, val.width, AmethystText.T("MuteLobbyMusic"), AmethystConfig.MuteLobbyMusic);
		Toggle(val.x, ref y2, val.width, AmethystText.T("FixLobbyMusic"), AmethystConfig.FixLobbyMusic);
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

		float bodyH = Rows(2) + (AmethystConfig.MinLevelEnabled.Value ? SliderRowHeight + ToggleRowHeight : 0f) + (AmethystConfig.MaxLevelEnabled.Value ? SliderRowHeight + ToggleRowHeight : 0f);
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
		bool hover = r.Contains(M);
		if (AmethystGlassStyle.Enabled) AmethystGlassStyle.Control(r, 7, col, hover ? 0.36f : 0.12f, hover);
		else AmethystStyle.FillRounded(r, hover ? A(col, 0.34f) : A(col, 0.18f), 6);
		_smallBtn.normal.textColor = Color.Lerp(col, Color.white, 0.55f);
		DrawText(r, label, _smallBtn);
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
			_homeAboutH = AmethystLayoutMetrics.TextHeight(_rowLabel, about, num);
			_homeImpH = AmethystLayoutMetrics.TextHeight(_rowLabel, text, num);
			if (Mathf.Max(_homeAboutH, _homeImpH) >= 560f)
			{
				float num2 = w - 36f;
				_homeAboutH = AmethystLayoutMetrics.TextHeight(_rowLabel, about, num2);
				_homeImpH = AmethystLayoutMetrics.TextHeight(_rowLabel, text, num2);
			}
		}
	}

	private void LinkRow(float x, ref float y, float w, string label, string url, Action action = null)
	{
		AmethystPalette current = AmethystStyle.Current;
		Rect val = default(Rect);
		val = new Rect(x, y, w, 30f);
		bool flag = val.Contains(M);
		if (AmethystGlassStyle.Enabled) AmethystGlassStyle.Control(val, 9, current.Accent, flag ? 0.24f : 0.03f, flag);
		else
		{
			AmethystStyle.FillRounded(val, flag ? A(current.Accent, 0.18f) : A(Color.white, 0.04f), 8);
			AmethystStyle.StrokeRounded(val, flag ? A(current.Accent, 0.5f) : A(Color.white, 0.08f), 8, 1);
		}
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
		Rect val = Card(x, ref y, w, AmethystText.T("OtherAppearance"), Rows(10));
		float y2 = val.y;
		CycleRow(val.x, ref y2, val.width, AmethystText.T("BodyShape"), BodyShapeName(AmethystConfig.BodyShape != null ? AmethystConfig.BodyShape.Value : 0), delegate
		{
			if (AmethystConfig.BodyShape == null) return;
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
		Toggle(val.x, ref y2, val.width, AmethystText.T("AllowActivatingCompletedCosmicubes"), AmethystConfig.AllowActivatingCompletedCosmicubes);
		CycleRow(val.x, ref y2, val.width, AmethystText.T("MeetingSound"), Amethyst.Patches.AmethystMeetingSoundCatalog.Name(AmethystConfig.MeetingSound != null ? AmethystConfig.MeetingSound.Value : 0), delegate
		{
			if (AmethystConfig.MeetingSound == null) return;
			AmethystConfig.MeetingSound.Value = (Mathf.Clamp(AmethystConfig.MeetingSound.Value, 0, Amethyst.Patches.AmethystMeetingSoundCatalog.Max) + 1) % (Amethyst.Patches.AmethystMeetingSoundCatalog.Max + 1);
			Amethyst.Patches.AmethystMeetingSound.Refresh();
		});
		Toggle(val.x, ref y2, val.width, AmethystText.T("OutfitSaver"), AmethystConfig.OutfitSaver);
		Toggle(val.x, ref y2, val.width, AmethystText.T("SnowEffect"), AmethystConfig.SnowEffect);
		Toggle(val.x, ref y2, val.width, AmethystText.T("MainMenuOptimize"), AmethystConfig.MainMenuOptimize);
		Toggle(val.x, ref y2, val.width, AmethystText.T("MainMenuArt"), AmethystConfig.MainMenuArt);
		Toggle(val.x, ref y2, val.width, AmethystText.T("MainMenuStyle"), AmethystConfig.MainMenuStyle);

		bool mapOn = AmethystConfig.MiniMap != null && AmethystConfig.MiniMap.Value;
		bool pingOn = AmethystConfig.BetterPingDisplay != null && AmethystConfig.BetterPingDisplay.Value;
		val = Card(x, ref y, w, AmethystText.T("OtherHud"), Rows(9) + SliderRowHeight + (mapOn ? SliderRowHeight : 0f) + (pingOn ? Rows(4) : 0f));
		y2 = val.y;
		Slider(val.x, ref y2, val.width, AmethystText.T("AbilityUiScale"), AmethystConfig.AbilityUiScale, 0.1f, 1.5f, "0.00", 0.01f);
		Toggle(val.x, ref y2, val.width, AmethystText.T("ShowKeyGuide"), AmethystConfig.ShowKeyGuide);
		Toggle(val.x, ref y2, val.width, AmethystText.T("SkipKillAnimation"), AmethystConfig.SkipKillAnimation);
		Toggle(val.x, ref y2, val.width, AmethystText.T("MiniMap"), AmethystConfig.MiniMap);
		if (mapOn)
		{
			Slider(val.x, ref y2, val.width, AmethystText.T("MiniMapScale"), AmethystConfig.MiniMapScale, 0.5f, 1.5f, "0.00", 0.05f);
		}
		Toggle(val.x, ref y2, val.width, AmethystText.T("TopRightButtonGroup"), AmethystConfig.TopRightButtonGroup);
		Toggle(val.x, ref y2, val.width, AmethystText.T("MeetingTaskPanel"), AmethystConfig.MeetingTaskPanel);
		Toggle(val.x, ref y2, val.width, AmethystText.T("BetterPingDisplay"), AmethystConfig.BetterPingDisplay);
		if (pingOn)
		{
			Toggle(val.x, ref y2, val.width, AmethystText.T("PingShowLatency"), AmethystConfig.PingShowLatency);
			Toggle(val.x, ref y2, val.width, AmethystText.T("PingShowFps"), AmethystConfig.PingShowFps);
			Toggle(val.x, ref y2, val.width, AmethystText.T("PingShowServer"), AmethystConfig.PingShowServer);
			Toggle(val.x, ref y2, val.width, AmethystText.T("PingShowHost"), AmethystConfig.PingShowHost);
		}
		Toggle(val.x, ref y2, val.width, AmethystText.T("BetterCooldownDisplay"), AmethystConfig.BetterCooldownDisplay);
		Toggle(val.x, ref y2, val.width, AmethystText.T("CooldownDecimals"), AmethystConfig.CooldownDecimals);
		Toggle(val.x, ref y2, val.width, AmethystText.T("SabotageCooldownDisplay"), AmethystConfig.SabotageCooldownDisplay);

		bool bubbleOn = AmethystConfig.BubbleAnim != null && AmethystConfig.BubbleAnim.Value;
		val = Card(x, ref y, w, AmethystText.T("OtherChat"), Rows(5) + SliderRowHeight + (bubbleOn ? SliderRowHeight + Rows(2) : 0f));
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
		Toggle(val.x, ref y2, val.width, AmethystText.T("BubbleAnim"), AmethystConfig.BubbleAnim);
		if (bubbleOn)
		{
			Slider(val.x, ref y2, val.width, AmethystText.T("BubbleAnimSpeed"), AmethystConfig.BubbleAnimSpeed, 0.5f, 2f, "0.0", 0.1f);
			Toggle(val.x, ref y2, val.width, AmethystText.T("BubbleCascade"), AmethystConfig.BubbleCascade);
			Toggle(val.x, ref y2, val.width, AmethystText.T("BubbleReflow"), AmethystConfig.BubbleReflow);
		}

		val = Card(x, ref y, w, AmethystText.T("InfoDisplay"), Rows(16));
		y2 = val.y;
		Toggle(val.x, ref y2, val.width, AmethystText.T("NameColors"), AmethystConfig.NameColors);
		Toggle(val.x, ref y2, val.width, AmethystText.T("RoleColors"), AmethystConfig.RoleColors);
		Toggle(val.x, ref y2, val.width, AmethystText.T("MapRoleColor"), AmethystConfig.MapRoleColor);
		Toggle(val.x, ref y2, val.width, AmethystText.T("ColorBlindText"), AmethystConfig.ColorBlindText);
		Toggle(val.x, ref y2, val.width, AmethystText.T("ShowSelfRole"), AmethystConfig.ShowSelfRole);
		Toggle(val.x, ref y2, val.width, AmethystText.T("ShowImpostorTeammateRole"), AmethystConfig.ShowImpostorTeammateRole);
		Toggle(val.x, ref y2, val.width, AmethystText.T("ShowRolesWhenDead"), AmethystConfig.ShowRolesWhenDead);
		Toggle(val.x, ref y2, val.width, AmethystText.T("RolePanel"), AmethystConfig.RolePanel);
		Toggle(val.x, ref y2, val.width, AmethystText.T("ShowMeetingHost"), AmethystConfig.ShowMeetingHost);
		Toggle(val.x, ref y2, val.width, AmethystText.T("ShowLeftPlayers"), AmethystConfig.ShowLeftPlayers);
		Toggle(val.x, ref y2, val.width, AmethystText.T("MeetingRelayout"), AmethystConfig.MeetingRelayout);
		Toggle(val.x, ref y2, val.width, AmethystText.T("WinnerRoleReveal"), AmethystConfig.WinnerRoleReveal);
		Toggle(val.x, ref y2, val.width, AmethystText.T("LobbyPlayerInfo"), AmethystConfig.LobbyPlayerInfo);
		Toggle(val.x, ref y2, val.width, AmethystText.T("ModClientDetection"), AmethystConfig.ModClientDetection);
		Toggle(val.x, ref y2, val.width, AmethystText.T("RoleTag"), AmethystConfig.RoleTag);
		Toggle(val.x, ref y2, val.width, AmethystText.T("RecapInfo"), AmethystConfig.RecapInfo);

		val = Card(x, ref y, w, AmethystText.T("AccountUnlock"), Rows(2));
		y2 = val.y;
		Toggle(val.x, ref y2, val.width, AmethystText.T("UnlockFreeChat"), AmethystConfig.UnlockFreeChat);
		Toggle(val.x, ref y2, val.width, AmethystText.T("ForceAdult"), AmethystConfig.ForceAdult);

		val = Card(x, ref y, w, AmethystText.T("PerfSection"), Rows(3) + SliderRowHeight);
		y2 = val.y;
		SliderInt(val.x, ref y2, val.width, AmethystText.T("FpsLimit"), AmethystConfig.FpsLimit, 60, 240);
		Toggle(val.x, ref y2, val.width, AmethystText.T("PerfProbe"), AmethystConfig.PerfProbe);
		Toggle(val.x, ref y2, val.width, AmethystText.T("PerfLowLoad"), AmethystConfig.PerfLowLoad);
		Toggle(val.x, ref y2, val.width, AmethystText.T("PerfHideConsole"), AmethystConfig.PerfHideConsole);

		val = Card(x, ref y, w, AmethystText.T("SoulVision"), Rows(3));
		y2 = val.y;
		Toggle(val.x, ref y2, val.width, AmethystText.T("LiveVoteReveal"), AmethystConfig.LiveVoteReveal);
		Toggle(val.x, ref y2, val.width, AmethystText.T("ShowVotedForWhom"), AmethystConfig.ShowVotedForWhom);
		Toggle(val.x, ref y2, val.width, AmethystText.T("DeadZoom"), AmethystConfig.DeadZoom);
	}

	private void DrawModSettings(float x, ref float y, float w)
	{
		Rect val = Card(x, ref y, w, AmethystText.T("Interface"), Rows(5) + SliderRowHeight);
		float y2 = val.y;
		CycleRow(val.x, ref y2, val.width, AmethystText.T("Language"), AmethystText.LangName, delegate
		{
			AmethystText.Toggle();
		});
		Slider(val.x, ref y2, val.width, AmethystText.T("MenuScale"), AmethystConfig.MenuScale, 0.7f, 1.8f, "0.00", 0.01f);
		Toggle(val.x, ref y2, val.width, AmethystText.T("OnScreenMenuButton"), AmethystConfig.MenuButton);
		Toggle(val.x, ref y2, val.width, AmethystText.T("Toasts"), AmethystConfig.Toasts);
		Toggle(val.x, ref y2, val.width, AmethystText.T("LiquidGlassUi"), AmethystConfig.LiquidGlassUi);
		Toggle(val.x, ref y2, val.width, AmethystText.T("PanelWinterEffect"), AmethystConfig.PanelWinterEffect);

		val = Card(x, ref y, w, AmethystText.T("Privacy"), Rows(1));
		y2 = val.y;
		Toggle(val.x, ref y2, val.width, AmethystText.T("BlockTelemetry"), AmethystConfig.BlockTelemetry);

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
		return ((_cardCols > 1) ? _cardColW : w) - 28f;
	}

	private static float WrapHeight(GUIStyle style, string text, float width)
	{
		if (style == null || string.IsNullOrEmpty(text))
		{
			return 0f;
		}
		float num = Mathf.Max(1f, width);
		float num2 = AmethystLayoutMetrics.TextHeight(style, "Ag", num);
		return Mathf.Min(AmethystLayoutMetrics.TextHeight(style, text, num), num2 * 4f);
	}

	[HideFromIl2Cpp]
	private void Toggle(float x, ref float y, float w, string label, ConfigEntry<bool> entry)
	{
		if (entry == null)
		{
			y += ToggleRowHeight;
			return;
		}
		if (Cull(y, ToggleRowHeight))
		{
			y += ToggleRowHeight;
			return;
		}
		Rect val = default(Rect);
		val = new Rect(x, y, w, 28f);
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
		DrawPill(new Rect(val.xMax - 46f, val.y + (val.height - 22f) / 2f, 42f, 22f), flag || entry.Value, entry, flag);
		y += ToggleRowHeight;
	}

	[HideFromIl2Cpp]
	private void Slider(float x, ref float y, float w, string label, ConfigEntry<float> entry, float min, float max, string fmt, float step = 0f)
	{
		if (entry == null)
		{
			y += SliderRowHeight;
			return;
		}
		if (Cull(y, SliderRowHeight))
		{
			y += SliderRowHeight;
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
		y += 24f;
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
		if (AmethystGlassStyle.Enabled) AmethystGlassStyle.Control(r, 7, p.Accent, flag ? 0.26f : 0.05f, flag);
		else
		{
			AmethystStyle.FillRounded(r, flag ? p.ButtonHover : p.Button, 6);
			AmethystStyle.StrokeRounded(r, A(Color.white, flag ? 0.1f : 0.06f), 6, 1);
		}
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
		if (AmethystGlassStyle.Enabled)
		{
			AmethystStyle.FillRounded(track, new Color(0.018f, 0.04f, 0.071f, 0.82f), 4);
			AmethystStyle.StrokeRounded(track, new Color(0.84f, 0.95f, 1f, 0.22f), 4, 1);
			float fillWidth = Mathf.Max(6f, track.width * t);
			Rect fill = new Rect(track.x, track.y, fillWidth, track.height);
			AmethystStyle.FillRounded(fill, new Color(current.Accent.r, current.Accent.g, current.Accent.b, 0.88f), 4);
			AmethystStyle.Fill(new Rect(fill.x + 3f, fill.y + 1f, Mathf.Max(0f, fill.width - 6f), 1f), new Color(0.94f, 0.98f, 1f, 0.48f));
			float num2 = track.y + track.height / 2f;
			AmethystStyle.FillRounded(new Rect(num - 9f, num2 - 8f, 18f, 17f), A(Color.black, 0.28f), 9);
			AmethystStyle.FillRounded(new Rect(num - 8f, num2 - 8f, 16f, 16f), new Color(0.90f, 0.97f, 1f, 0.97f), 8);
			AmethystStyle.StrokeRounded(new Rect(num - 8f, num2 - 8f, 16f, 16f), new Color(0.85f, 0.95f, 1f, 0.62f), 8, 1);
		}
		else
		{
			AmethystStyle.FillRounded(track, current.Button, 4);
			AmethystStyle.FillRounded(new Rect(track.x, track.y, Mathf.Max(6f, track.width * t), track.height), current.Accent, 4);
			float num2 = track.y + track.height / 2f;
			AmethystStyle.FillRounded(new Rect(num - 8f, num2 - 7f, 16f, 16f), A(Color.black, 0.28f), 8);
			AmethystStyle.FillRounded(new Rect(num - 7f, num2 - 8f, 14f, 14f), Color.white, 7);
		}
	}

	[HideFromIl2Cpp]
	private void SliderInt(float x, ref float y, float w, string label, ConfigEntry<int> entry, int min, int max)
	{
		if (entry == null)
		{
			y += SliderRowHeight;
			return;
		}
		_ = AmethystStyle.Current;
		DrawText(new Rect(x + 10f, y, w - 62f, 22f), label, _rowLabelLine);
		DrawText(new Rect(x + w - 58f, y, 54f, 22f), entry.Value.ToString(), _value);
		y += 24f;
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
		if (Cull(y, ToggleRowHeight))
		{
			y += ToggleRowHeight;
			return;
		}
		Rect val = default(Rect);
		val = new Rect(x, y, w, 28f);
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
		y += ToggleRowHeight;
	}

	[HideFromIl2Cpp]
	private void KeyRow(float x, ref float y, float w, string label, ConfigEntry<KeyCode> entry)
	{
		if (entry == null)
		{
			y += ToggleRowHeight;
			return;
		}
		if (Cull(y, ToggleRowHeight))
		{
			y += ToggleRowHeight;
			return;
		}
		AmethystPalette current = AmethystStyle.Current;
		Rect r = default(Rect);
		r = new Rect(x, y, w, 28f);
		HoverFill(r);
		DrawText(new Rect(r.x + 12f, r.y, r.width * 0.5f, r.height), label, _rowLabelLine);
		bool flag = _rebinding && _rebindTarget == entry;
		bool flag2 = entry == AmethystConfig.MenuKey;
		float num = (flag ? 132f : 96f);
		Rect val = default(Rect);
		val = new Rect(r.xMax - num - 4f, r.y + (r.height - 24f) / 2f, num, 24f);
		if (AmethystGlassStyle.Enabled) AmethystGlassStyle.Control(val, 8, current.Accent, flag ? 0.55f : 0.08f, flag);
		else
		{
			AmethystStyle.FillRounded(val, flag ? A(current.Accent, 0.85f) : A(Color.white, 0.06f), 7);
			AmethystStyle.StrokeRounded(val, flag ? A(current.Accent, 0.9f) : A(Color.white, 0.1f), 7, 1);
		}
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
		y += ToggleRowHeight;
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
			if (AmethystGlassStyle.Enabled)
			{
				AmethystStyle.FillRounded(track, new Color(AmethystGlassStyle.Ink.r, AmethystGlassStyle.Ink.g, AmethystGlassStyle.Ink.b, 0.62f), radius);
				AmethystStyle.StrokeRounded(track, new Color(0.84f, 0.94f, 1f, 0.18f), radius, 1);
			}
			else
			{
				AmethystStyle.FillRounded(track, A(current.Button, 0.4f), radius);
				AmethystStyle.StrokeRounded(track, A(Color.white, 0.03f), radius, 1);
			}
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
		if (AmethystGlassStyle.Enabled)
		{
			Color trackColor = Color.Lerp(new Color(AmethystGlassStyle.Ink.r, AmethystGlassStyle.Ink.g, AmethystGlassStyle.Ink.b, 0.62f), new Color(current.Accent.r, current.Accent.g, current.Accent.b, 0.90f), num4);
			AmethystStyle.FillRounded(track, trackColor, radius);
			AmethystStyle.Fill(new Rect(track.x + radius, track.y + 1.5f, Mathf.Max(0f, track.width - radius * 2f), 1f), new Color(0.90f, 0.97f, 1f, 0.26f + 0.16f * num4));
			AmethystStyle.StrokeRounded(track, new Color(current.Accent.r, current.Accent.g, current.Accent.b, 0.24f + 0.46f * num4), radius, 1);
		}
		else
		{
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
		}
		float num6 = track.height - 6f;
		float num7 = Mathf.Lerp(track.x + 3f, track.xMax - num6 - 3f, num5);
		int radius3 = Mathf.RoundToInt(num6 / 2f);
		AmethystStyle.FillRounded(new Rect(num7, track.y + 4f, num6, num6), A(Color.black, 0.22f), radius3);
		if (AmethystGlassStyle.Enabled)
		{
			AmethystStyle.FillRounded(new Rect(num7, track.y + 3f, num6, num6), Color.Lerp(new Color(0.70f, 0.83f, 0.95f, 1f), Color.white, num4), radius3);
			AmethystStyle.StrokeRounded(new Rect(num7, track.y + 3f, num6, num6), new Color(current.Accent.r, current.Accent.g, current.Accent.b, 0.42f), radius3, 1);
		}
		else
		{
			AmethystStyle.FillRounded(new Rect(num7, track.y + 3f, num6, num6), Color.Lerp(current.Muted, Color.white, num4), radius3);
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
			if (AmethystGlassStyle.Enabled) AmethystGlassStyle.Control(r, 8, AmethystStyle.Current.Accent, 0.07f, true);
			else AmethystStyle.FillRounded(r, A(AmethystStyle.Current.Accent, 0.06f), 6);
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
			_invisible = new GUIStyle();
			_brand = Label(current.Text, 22, (FontStyle)1, (TextAnchor)3);
			_verPill = Label(current.Accent, 12, (FontStyle)0, (TextAnchor)4);
			_cardTitle = Label(current.Text, 15, (FontStyle)1, (TextAnchor)3);
			_rowLabel = Label(current.Text, 15, (FontStyle)1, (TextAnchor)3);
			_rowLabel.wordWrap = true;
			_rowLabelLine = Label(current.Text, 15, (FontStyle)1, (TextAnchor)3);
			_rowLabelLine.wordWrap = false;
			_rowLabelLine.clipping = (TextClipping)1;
			_value = Label(current.Accent, 14, (FontStyle)1, (TextAnchor)5);
			_valueC = Label(current.Accent, 14, (FontStyle)1, (TextAnchor)4);
			_muted = Label(current.Muted, 13, (FontStyle)0, (TextAnchor)3);
			_mutedWrap = Label(current.Muted, 13, (FontStyle)0, (TextAnchor)3);
			_mutedWrap.wordWrap = true;
			_valueWrap = Label(current.Accent, 15, (FontStyle)0, (TextAnchor)5);
			_valueWrap.wordWrap = true;
			_footer = Label(current.Muted, 12, (FontStyle)0, (TextAnchor)3);
			_btnLabel = Label(current.Accent, 14, (FontStyle)1, (TextAnchor)4);
			_centerMuted = Label(A(current.Muted, 0.8f), 14, (FontStyle)0, (TextAnchor)4);
			_chevron = Label(A(current.Muted, 0.8f), 14, (FontStyle)0, (TextAnchor)4, customFont: false);
			_arrow = Label(current.Accent, 16, (FontStyle)0, (TextAnchor)4, customFont: false);
			_smallBtn = Label(Color.white, 13, (FontStyle)0, (TextAnchor)4);
			_rowName = Label(current.Text, 14, (FontStyle)1, (TextAnchor)3);
			_rowName.wordWrap = false;
			_rowName.clipping = (TextClipping)1;
			_rowInfo = Label(current.Muted, 14, (FontStyle)0, (TextAnchor)3);
			_rowSub = Label(A(current.Muted, 0.9f), 13, (FontStyle)0, (TextAnchor)5);
			_rowSubDot = Label(A(current.Muted, 0.9f), 12, (FontStyle)0, (TextAnchor)3);
			_rowSubDot.clipping = (TextClipping)1;
			_rowInfo.wordWrap = false;
			_rowInfo.clipping = (TextClipping)1;
			_tabStyle = Label(current.Muted, 15, (FontStyle)1, (TextAnchor)3);
			_railGroup = Label(A(current.Muted, 0.85f), 12, (FontStyle)1, (TextAnchor)3);
			_railGroup.clipping = (TextClipping)1;
			_sectionTitle = Label(current.Text, 18, (FontStyle)1, (TextAnchor)3);
			_keyBadge = Label(current.Text, 13, (FontStyle)0, (TextAnchor)4);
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
		if (!_open)
		{
			_anim = 0f;
			_animFrame = -1;
		}
		_open = true;
		_closeAt = -1f;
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
		_animFrame = -1;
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
