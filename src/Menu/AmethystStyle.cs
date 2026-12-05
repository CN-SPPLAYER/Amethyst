using System.Collections.Generic;
using Il2CppInterop.Runtime.Attributes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace Amethyst;

internal static class AmethystStyle
{
	private static readonly AmethystPalette Forced;

	private static Texture2D _white;

	private static GUIStyle _fill;

	private static GUIStyle _texStyle;

	private static readonly Dictionary<int, Texture2D> RoundedTex;

	private static readonly Dictionary<int, GUIStyle> RoundedStyles;

	private static readonly Dictionary<int, GUIStyle> StrokeStyles;

	private static readonly Dictionary<int, GUIStyle> HaloStyles;

	[HideFromIl2Cpp]
	internal static AmethystPalette Current => Forced;

	internal static Color Accent => Current.Accent;

	internal static Color AccentOn => Mix(Current.Accent, new Color(0f, 0f, 0f, 1f), 0.14f);

	internal static Color AccentHover => Mix(Current.Accent, new Color(1f, 1f, 1f, 1f), 0.22f);

	internal static Color AccentFill => Mix(Current.Accent, new Color(0f, 0f, 0f, 1f), 0.06f);

	internal static Color ToggleOff => new Color(74f / 255f, 67f / 255f, 86f / 255f, 1f);

	private static Color Mix(Color a, Color b, float t)
	{
		t = Mathf.Clamp01(t);
		return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
	}

	internal static Texture2D White
	{
		get
		{
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			if ((Object)(object)_white == (Object)null)
			{
				_white = Solid(Color.white);
			}
			return _white;
		}
	}

	private static Color Soft(Color a)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		return new Color(a.r * 0.34f, a.g * 0.34f, a.b * 0.34f, 1f);
	}

	private static AmethystPalette Theme(string name, Color accent)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		return new AmethystPalette(name.ToLowerInvariant(), name, Rgb(18, 21, 27), Rgb(26, 30, 38), accent, Soft(accent), Rgb(38, 43, 53), Rgb(52, 58, 71), Rgb(228, 231, 237), Rgb(150, 157, 172));
	}

	internal static Texture2D Solid(Color c)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Expected O, but got Unknown
		Texture2D val = new Texture2D(1, 1, (TextureFormat)4, false)
		{
			hideFlags = (HideFlags)61,
			wrapMode = (TextureWrapMode)1
		};
		val.SetPixel(0, 0, c);
		val.Apply();
		return val;
	}

	internal static void ClampWindow(ref Rect win, float sw, float sh, float minW, float minH)
	{
		win.width = Mathf.Clamp(win.width, minW, sw);
		win.height = Mathf.Clamp(win.height, minH, sh);
		win.x = Mathf.Clamp(win.x, 0f, sw - win.width);
		win.y = Mathf.Clamp(win.y, 0f, sh - win.height);
	}

	internal static void Fill(Rect r, Color c)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		if (_fill == null)
		{
			_fill = new GUIStyle();
			_fill.normal.background = White;
		}
		Color color = GUI.color;
		GUI.color = new Color(c.r, c.g, c.b, c.a * color.a);
		GUI.Box(r, GUIContent.none, _fill);
		GUI.color = color;
	}

	internal static void FillRaw(Rect r)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		if (_fill == null)
		{
			_fill = new GUIStyle();
			_fill.normal.background = White;
		}
		GUI.Box(r, GUIContent.none, _fill);
	}

	internal static void FillRounded(Rect r, Color c, int radius)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		GUIStyle val = RoundedStyle(radius);
		Color color = GUI.color;
		GUI.color = new Color(c.r, c.g, c.b, c.a * color.a);
		GUI.Box(r, GUIContent.none, val);
		GUI.color = color;
	}

	internal static GUIStyle RoundedStyle(int radius)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Expected O, but got Unknown
		radius = Mathf.Clamp(radius, 2, 40);
		if (RoundedStyles.TryGetValue(radius, out var value) && value != null)
		{
			return value;
		}
		value = new GUIStyle();
		value.normal.background = RoundedTexture(radius);
		value.border = Offset(radius, radius, radius, radius);
		RoundedStyles[radius] = value;
		return value;
	}

	private static Texture2D RoundedTexture(int radius)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Expected O, but got Unknown
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		if (RoundedTex.TryGetValue(radius, out var value) && (Object)(object)value != (Object)null)
		{
			return value;
		}
		int num = radius * 2 + 2;
		value = new Texture2D(num, num, (TextureFormat)4, false)
		{
			hideFlags = (HideFlags)61,
			wrapMode = (TextureWrapMode)1,
			filterMode = (FilterMode)1
		};
		Color32[] array = (Color32[])(object)new Color32[num * num];
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				float num2 = (float)j + 0.5f;
				float num3 = (float)i + 0.5f;
				float num4 = ((num2 < (float)radius) ? ((float)radius - num2) : ((num2 > (float)(num - radius)) ? (num2 - (float)(num - radius)) : 0f));
				float num5 = ((num3 < (float)radius) ? ((float)radius - num3) : ((num3 > (float)(num - radius)) ? (num3 - (float)(num - radius)) : 0f));
				float num6 = Mathf.Sqrt(num4 * num4 + num5 * num5);
				float num7 = Mathf.Clamp01((float)radius - num6 + 0.5f);
				array[i * num + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)Mathf.RoundToInt(num7 * 255f));
			}
		}
		value.SetPixels32(array);
		value.Apply();
		RoundedTex[radius] = value;
		return value;
	}

	internal static void StrokeRounded(Rect r, Color c, int radius, int thickness)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Expected O, but got Unknown
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		radius = Mathf.Clamp(radius, 3, 40);
		thickness = Mathf.Clamp(thickness, 1, 6);
		int key = radius * 16 + thickness;
		if (!StrokeStyles.TryGetValue(key, out var value) || value == null)
		{
			value = new GUIStyle();
			value.normal.background = BuildStroke(radius, thickness);
			value.border = Offset(radius, radius, radius, radius);
			StrokeStyles[key] = value;
		}
		Color color = GUI.color;
		GUI.color = new Color(c.r, c.g, c.b, c.a * color.a);
		GUI.Box(r, GUIContent.none, value);
		GUI.color = color;
	}

	private static Texture2D BuildStroke(int radius, int thickness)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Expected O, but got Unknown
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		int num = radius * 2 + 2;
		Texture2D val = new Texture2D(num, num, (TextureFormat)4, false)
		{
			hideFlags = (HideFlags)61,
			wrapMode = (TextureWrapMode)1,
			filterMode = (FilterMode)1
		};
		float num2 = (float)num / 2f;
		float num3 = (float)num / 2f - (float)radius;
		float num4 = (float)thickness * 0.5f;
		Color32[] array = (Color32[])(object)new Color32[num * num];
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				float num5 = Mathf.Abs((float)j + 0.5f - num2) - num3;
				float num6 = Mathf.Abs((float)i + 0.5f - num2) - num3;
				float num7 = Mathf.Sqrt(Mathf.Max(num5, 0f) * Mathf.Max(num5, 0f) + Mathf.Max(num6, 0f) * Mathf.Max(num6, 0f));
				float num8 = Mathf.Min(Mathf.Max(num5, num6), 0f);
				float num9 = num7 + num8 - (float)radius;
				float num10 = Mathf.Clamp01(num4 - Mathf.Abs(num9) + 0.5f);
				array[i * num + j] = (Color32)(new Color(1f, 1f, 1f, num10));
			}
		}
		val.SetPixels32(array);
		val.Apply();
		return val;
	}

	internal static void Halo(Rect r, Color c, int radius, int reach)
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		radius = Mathf.Clamp(radius, 4, 40);
		reach = Mathf.Clamp(reach, 8, 80);
		int key = radius * 128 + reach;
		if (!HaloStyles.TryGetValue(key, out var value) || value == null)
		{
			value = BuildHalo(radius, reach);
			HaloStyles[key] = value;
		}
		Color color = GUI.color;
		GUI.color = new Color(c.r, c.g, c.b, c.a * color.a);
		GUI.Box(r, GUIContent.none, value);
		GUI.color = color;
	}

	private static GUIStyle BuildHalo(int radius, int reach)
	{
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Expected O, but got Unknown
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Expected O, but got Unknown
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		int num = (reach + radius) * 2 + 2;
		int num2 = num - reach * 2;
		Color32[] array = (Color32[])(object)new Color32[num * num];
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				float num3 = RoundRectSd((float)j + 0.5f - (float)reach, (float)i + 0.5f - (float)reach, num2, num2, radius);
				float num4 = Mathf.Clamp01(1f - num3 / (float)reach);
				num4 = num4 * num4 * (3f - 2f * num4);
				float num5 = num4 * Mathf.Sqrt(num4);
				array[i * num + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)Mathf.RoundToInt(Mathf.Clamp01(num5) * 255f));
			}
		}
		Texture2D val = new Texture2D(num, num, (TextureFormat)4, false)
		{
			hideFlags = (HideFlags)61,
			wrapMode = (TextureWrapMode)1,
			filterMode = (FilterMode)1
		};
		val.SetPixels32(array);
		val.Apply();
		GUIStyle val2 = new GUIStyle();
		val2.normal.background = val;
		val2.border = Offset(reach + radius, reach + radius, reach + radius, reach + radius);
		return val2;
	}

	private static float RoundRectSd(float x, float y, float w, float h, float rad)
	{
		float num = Mathf.Abs(x - w * 0.5f) - (w * 0.5f - rad);
		float num2 = Mathf.Abs(y - h * 0.5f) - (h * 0.5f - rad);
		float num3 = Mathf.Max(num, 0f);
		float num4 = Mathf.Max(num2, 0f);
		return Mathf.Sqrt(num3 * num3 + num4 * num4) + Mathf.Min(Mathf.Max(num, num2), 0f) - rad;
	}

	internal static void DrawTex(Rect r, Texture2D tex)
	{
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Expected O, but got Unknown
		if (!((Object)(object)tex == (Object)null))
		{
			if (_texStyle == null)
			{
				_texStyle = new GUIStyle();
			}
			_texStyle.normal.background = tex;
			Color color = GUI.color;
			GUI.color = new Color(1f, 1f, 1f, color.a);
			GUI.Box(r, GUIContent.none, _texStyle);
			GUI.color = color;
		}
	}

	internal static Texture2D BuildGradient(int w, int h, Color top, Color bottom, int radius)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Expected O, but got Unknown
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = new Texture2D(w, h, (TextureFormat)4, false)
		{
			hideFlags = (HideFlags)61,
			wrapMode = (TextureWrapMode)1,
			filterMode = (FilterMode)1
		};
		Color32[] array = (Color32[])(object)new Color32[w * h];
		for (int i = 0; i < h; i++)
		{
			Color val2 = Color.Lerp(top, bottom, (float)i / (float)Mathf.Max(1, h - 1));
			for (int j = 0; j < w; j++)
			{
				float num = ((j < radius) ? ((float)(radius - j)) : ((j > w - radius) ? ((float)(j - (w - radius))) : 0f));
				float num2 = ((i < radius) ? ((float)(radius - i)) : ((i > h - radius) ? ((float)(i - (h - radius))) : 0f));
				float num3 = Mathf.Sqrt(num * num + num2 * num2);
				float num4 = Mathf.Clamp01((float)radius - num3 + 0.5f);
				array[i * w + j] = (Color32)(new Color(val2.r, val2.g, val2.b, num4));
			}
		}
		val.SetPixels32(array);
		val.Apply();
		return val;
	}

	internal static Texture2D BuildVFade(int h, Color color, float topAlpha, float bottomAlpha)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Expected O, but got Unknown
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = new Texture2D(1, h, (TextureFormat)4, false)
		{
			hideFlags = (HideFlags)61,
			wrapMode = (TextureWrapMode)1,
			filterMode = (FilterMode)1
		};
		Color32[] array = (Color32[])(object)new Color32[h];
		for (int i = 0; i < h; i++)
		{
			float num = Mathf.Lerp(topAlpha, bottomAlpha, (float)i / (float)Mathf.Max(1, h - 1));
			array[i] = (Color32)(new Color(color.r, color.g, color.b, num));
		}
		val.SetPixels32(array);
		val.Apply();
		return val;
	}

	internal static Texture2D BuildDisc(int size)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Expected O, but got Unknown
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = new Texture2D(size, size, (TextureFormat)4, false)
		{
			hideFlags = (HideFlags)61,
			wrapMode = (TextureWrapMode)1,
			filterMode = (FilterMode)1
		};
		Color32[] array = (Color32[])(object)new Color32[size * size];
		float num = (float)(size - 1) * 0.5f;
		float num2 = num - 0.5f;
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				float num3 = (float)j - num;
				float num4 = (float)i - num;
				float num5 = Mathf.Clamp01(num2 - Mathf.Sqrt(num3 * num3 + num4 * num4) + 0.75f);
				array[i * size + j] = (Color32)(new Color(1f, 1f, 1f, num5));
			}
		}
		val.SetPixels32(array);
		val.Apply();
		return val;
	}

	internal static Texture2D BuildGlow(int size)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Expected O, but got Unknown
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = new Texture2D(size, size, (TextureFormat)4, false)
		{
			hideFlags = (HideFlags)61,
			wrapMode = (TextureWrapMode)1,
			filterMode = (FilterMode)1
		};
		Color32[] array = (Color32[])(object)new Color32[size * size];
		float num = (float)(size - 1) * 0.5f;
		float num2 = num;
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				float num3 = (float)j - num;
				float num4 = (float)i - num;
				float num5 = Mathf.Clamp01(1f - Mathf.Sqrt(num3 * num3 + num4 * num4) / num2);
				num5 = num5 * num5 * num5;
				array[i * size + j] = (Color32)(new Color(1f, 1f, 1f, num5));
			}
		}
		val.SetPixels32(array);
		val.Apply();
		return val;
	}

	internal static void PrewarmTextures()
	{
		try
		{
			int[] array = new int[8] { 2, 7, 8, 11, 12, 14, 16, 22 };
			for (int i = 0; i < array.Length; i++)
			{
				RoundedStyle(array[i]);
			}
			array = new int[4] { 8, 11, 12, 16 };
			foreach (int num in array)
			{
				int key = num * 16 + 1;
				if (!StrokeStyles.TryGetValue(key, out var value) || value == null)
				{
					StrokeStyles[key] = BuildStrokeStyle(num, 1);
				}
			}
			if (!HaloStyles.TryGetValue(2344, out var value2) || value2 == null)
			{
				HaloStyles[2344] = BuildHalo(18, 40);
			}
		}
		catch
		{
		}
	}

	private static GUIStyle BuildStrokeStyle(int radius, int thickness)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Expected O, but got Unknown
		GUIStyle val = new GUIStyle();
		val.normal.background = BuildStroke(radius, thickness);
		val.border = Offset(radius, radius, radius, radius);
		return val;
	}

	internal static RectOffset Offset(int l, int r, int t, int b)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Expected O, but got Unknown
		return new RectOffset
		{
			left = l,
			right = r,
			top = t,
			bottom = b
		};
	}

	private static Color Rgb(byte r, byte g, byte b)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		return new Color((float)(int)r / 255f, (float)(int)g / 255f, (float)(int)b / 255f, 1f);
	}

	static AmethystStyle()
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		Forced = Theme("Amethyst", Rgb(160, 110, byte.MaxValue));
		RoundedTex = new Dictionary<int, Texture2D>();
		RoundedStyles = new Dictionary<int, GUIStyle>();
		StrokeStyles = new Dictionary<int, GUIStyle>();
		HaloStyles = new Dictionary<int, GUIStyle>();
	}
}
