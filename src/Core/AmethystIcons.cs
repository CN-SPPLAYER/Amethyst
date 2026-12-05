using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Amethyst;

internal static class AmethystIcons
{
	private sealed class Canvas
	{
		private readonly int _n;

		private readonly float[] _a;

		internal Canvas(int n)
		{
			_n = n;
			_a = new float[n * n];
		}

		internal void Line(float ax, float ay, float bx, float by, float th)
		{
			float num = ax * (float)_n;
			float num2 = ay * (float)_n;
			float num3 = bx * (float)_n;
			float num4 = by * (float)_n;
			float num5 = th * (float)_n * 0.5f;
			float num6 = num3 - num;
			float num7 = num4 - num2;
			float num8 = Mathf.Max(num6 * num6 + num7 * num7, 0.0001f);
			for (int i = 0; i < _n; i++)
			{
				for (int j = 0; j < _n; j++)
				{
					float num9 = (float)j + 0.5f;
					float num10 = (float)i + 0.5f;
					float num11 = Mathf.Clamp01(((num9 - num) * num6 + (num10 - num2) * num7) / num8);
					float num12 = num + num11 * num6;
					float num13 = num2 + num11 * num7;
					float num14 = Mathf.Sqrt((num9 - num12) * (num9 - num12) + (num10 - num13) * (num10 - num13));
					Put(j, i, Mathf.Clamp01(num5 - num14 + 0.5f));
				}
			}
		}

		internal void Ring(float cx, float cy, float r, float th)
		{
			float num = cx * (float)_n;
			float num2 = cy * (float)_n;
			float num3 = r * (float)_n;
			float num4 = th * (float)_n * 0.5f;
			for (int i = 0; i < _n; i++)
			{
				for (int j = 0; j < _n; j++)
				{
					float num5 = (float)j + 0.5f;
					float num6 = (float)i + 0.5f;
					float num7 = Mathf.Abs(Mathf.Sqrt((num5 - num) * (num5 - num) + (num6 - num2) * (num6 - num2)) - num3);
					Put(j, i, Mathf.Clamp01(num4 - num7 + 0.5f));
				}
			}
		}

		internal void Disc(float cx, float cy, float r)
		{
			float num = cx * (float)_n;
			float num2 = cy * (float)_n;
			float num3 = r * (float)_n;
			for (int i = 0; i < _n; i++)
			{
				for (int j = 0; j < _n; j++)
				{
					float num4 = (float)j + 0.5f;
					float num5 = (float)i + 0.5f;
					float num6 = Mathf.Sqrt((num4 - num) * (num4 - num) + (num5 - num2) * (num5 - num2)) - num3;
					Put(j, i, Mathf.Clamp01(0.5f - num6));
				}
			}
		}

		internal void Arc(float cx, float cy, float r, float th, float deg0, float deg1)
		{
			float num = cx * (float)_n;
			float num2 = cy * (float)_n;
			float num3 = r * (float)_n;
			float num4 = th * (float)_n * 0.5f;
			for (int i = 0; i < _n; i++)
			{
				for (int j = 0; j < _n; j++)
				{
					float num5 = (float)j + 0.5f;
					float num6 = (float)i + 0.5f;
					float num7 = Mathf.Atan2(num6 - num2, num5 - num) * 57.29578f;
					if (num7 < 0f)
					{
						num7 += 360f;
					}
					if (!(num7 < deg0) && !(num7 > deg1))
					{
						float num8 = Mathf.Abs(Mathf.Sqrt((num5 - num) * (num5 - num) + (num6 - num2) * (num6 - num2)) - num3);
						Put(j, i, Mathf.Clamp01(num4 - num8 + 0.5f));
					}
				}
			}
		}

		internal void Star(float cx, float cy, float rOut, float rIn, float th)
		{
			float[] array = new float[20];
			for (int i = 0; i < 10; i++)
			{
				float num = ((i % 2 == 0) ? rOut : rIn);
				float num2 = (-90f + (float)i * 36f) * ((float)Math.PI / 180f);
				array[i * 2] = cx + Mathf.Cos(num2) * num;
				array[i * 2 + 1] = cy + Mathf.Sin(num2) * num;
			}
			for (int j = 0; j < 10; j++)
			{
				int num3 = (j + 1) % 10;
				Line(array[j * 2], array[j * 2 + 1], array[num3 * 2], array[num3 * 2 + 1], th);
			}
		}

		private void Put(int x, int y, float a)
		{
			if (!(a <= 0f))
			{
				int num = y * _n + x;
				if (a > _a[num])
				{
					_a[num] = a;
				}
			}
		}

		internal Texture2D ToTexture()
		{
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_001b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0022: Unknown result type (might be due to invalid IL or missing references)
			//IL_002a: Expected O, but got Unknown
			//IL_006b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0070: Unknown result type (might be due to invalid IL or missing references)
			Texture2D val = new Texture2D(_n, _n, (TextureFormat)4, false)
			{
				hideFlags = (HideFlags)61,
				wrapMode = (TextureWrapMode)1,
				filterMode = (FilterMode)1
			};
			Color32[] array = (Color32[])(object)new Color32[_n * _n];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)Mathf.RoundToInt(Mathf.Clamp01(_a[i]) * 255f));
			}
			val.SetPixels32(array);
			val.Apply();
			return val;
		}
	}

	private const int Size = 48;

	private static readonly Dictionary<AmethystIcon, Texture2D> Cache = new Dictionary<AmethystIcon, Texture2D>();

	private static GUIStyle _style;

	internal static void Draw(AmethystIcon icon, Rect r, Color color)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		if (_style == null)
		{
			_style = new GUIStyle();
		}
		_style.normal.background = Get(icon);
		Color color2 = GUI.color;
		GUI.color = new Color(color.r, color.g, color.b, color.a * color2.a);
		GUI.Box(r, GUIContent.none, _style);
		GUI.color = color2;
	}

	private static Texture2D Get(AmethystIcon icon)
	{
		if (Cache.TryGetValue(icon, out var value) && (Object)(object)value != (Object)null)
		{
			return value;
		}
		value = Build(icon);
		Cache[icon] = value;
		return value;
	}

	private static Texture2D Build(AmethystIcon icon)
	{
		Canvas canvas = new Canvas(48);
		float num = 0.085f;
		switch (icon)
		{
		case AmethystIcon.Home:
			canvas.Line(0.5f, 0.1f, 0.13f, 0.47f, num);
			canvas.Line(0.5f, 0.1f, 0.87f, 0.47f, num);
			canvas.Line(0.21f, 0.44f, 0.21f, 0.9f, num);
			canvas.Line(0.79f, 0.44f, 0.79f, 0.9f, num);
			canvas.Line(0.21f, 0.9f, 0.79f, 0.9f, num);
			break;
		case AmethystIcon.Star:
			canvas.Star(0.5f, 0.5f, 0.44f, 0.18f, num);
			break;
		case AmethystIcon.People:
			canvas.Disc(0.34f, 0.36f, 0.13f);
			canvas.Arc(0.34f, 0.98f, 0.26f, num, 205f, 335f);
			canvas.Disc(0.66f, 0.36f, 0.13f);
			canvas.Arc(0.66f, 0.98f, 0.26f, num, 205f, 335f);
			break;
		case AmethystIcon.Eye:
			canvas.Ring(0.5f, 0.5f, 0.3f, num);
			canvas.Disc(0.5f, 0.5f, 0.11f);
			break;
		case AmethystIcon.Person:
			canvas.Disc(0.5f, 0.31f, 0.15f);
			canvas.Arc(0.5f, 1.02f, 0.33f, num, 205f, 335f);
			break;
		case AmethystIcon.Wifi:
			canvas.Disc(0.5f, 0.78f, 0.06f);
			canvas.Arc(0.5f, 0.8f, 0.22f, num, 225f, 315f);
			canvas.Arc(0.5f, 0.8f, 0.38f, num, 228f, 312f);
			canvas.Arc(0.5f, 0.8f, 0.54f, num, 231f, 309f);
			break;
		case AmethystIcon.Info:
			canvas.Ring(0.5f, 0.5f, 0.38f, num);
			canvas.Disc(0.5f, 0.3f, 0.055f);
			canvas.Line(0.5f, 0.44f, 0.5f, 0.72f, num);
			break;
		case AmethystIcon.Gear:
		{
			canvas.Ring(0.5f, 0.5f, 0.2f, num);
			for (int i = 0; i < 8; i++)
			{
				float num2 = (float)i * 45f * ((float)Math.PI / 180f);
				float num3 = Mathf.Cos(num2);
				float num4 = Mathf.Sin(num2);
				canvas.Line(0.5f + num3 * 0.22f, 0.5f + num4 * 0.22f, 0.5f + num3 * 0.36f, 0.5f + num4 * 0.36f, num * 1.1f);
			}
			break;
		}
		case AmethystIcon.Bell:
			canvas.Arc(0.5f, 0.52f, 0.26f, num, 180f, 360f);
			canvas.Line(0.24f, 0.52f, 0.24f, 0.68f, num);
			canvas.Line(0.76f, 0.52f, 0.76f, 0.68f, num);
			canvas.Line(0.18f, 0.68f, 0.82f, 0.68f, num);
			canvas.Disc(0.5f, 0.8f, 0.06f);
			break;
		case AmethystIcon.Chevron:
			canvas.Line(0.28f, 0.6f, 0.5f, 0.4f, num);
			canvas.Line(0.72f, 0.6f, 0.5f, 0.4f, num);
			break;
		case AmethystIcon.Minimize:
			canvas.Line(0.28f, 0.5f, 0.72f, 0.5f, num);
			break;
		case AmethystIcon.Close:
			canvas.Line(0.3f, 0.3f, 0.7f, 0.7f, num);
			canvas.Line(0.7f, 0.3f, 0.3f, 0.7f, num);
			break;
		case AmethystIcon.Shield:
			canvas.Line(0.24f, 0.22f, 0.76f, 0.22f, num);
			canvas.Line(0.76f, 0.22f, 0.76f, 0.52f, num);
			canvas.Line(0.76f, 0.52f, 0.5f, 0.86f, num);
			canvas.Line(0.5f, 0.86f, 0.24f, 0.52f, num);
			canvas.Line(0.24f, 0.52f, 0.24f, 0.22f, num);
			canvas.Line(0.37f, 0.47f, 0.47f, 0.58f, num);
			canvas.Line(0.47f, 0.58f, 0.64f, 0.35f, num);
			break;
		case AmethystIcon.Bolt:
			canvas.Line(0.62f, 0.12f, 0.38f, 0.52f, num);
			canvas.Line(0.38f, 0.52f, 0.56f, 0.52f, num);
			canvas.Line(0.56f, 0.52f, 0.36f, 0.9f, num);
			break;
		case AmethystIcon.Door:
			canvas.Line(0.34f, 0.14f, 0.34f, 0.88f, num);
			canvas.Line(0.66f, 0.14f, 0.66f, 0.88f, num);
			canvas.Line(0.34f, 0.14f, 0.66f, 0.14f, num);
			canvas.Line(0.28f, 0.88f, 0.72f, 0.88f, num);
			canvas.Disc(0.59f, 0.52f, 0.045f);
			break;
		case AmethystIcon.Tune:
			canvas.Line(0.16f, 0.3f, 0.84f, 0.3f, num);
			canvas.Line(0.16f, 0.5f, 0.84f, 0.5f, num);
			canvas.Line(0.16f, 0.7f, 0.84f, 0.7f, num);
			canvas.Disc(0.34f, 0.3f, 0.08f);
			canvas.Disc(0.66f, 0.5f, 0.08f);
			canvas.Disc(0.44f, 0.7f, 0.08f);
			break;
		case AmethystIcon.Crew:
			canvas.Arc(0.48f, 0.44f, 0.18f, num, 180f, 360f);
			canvas.Line(0.3f, 0.44f, 0.3f, 0.7f, num);
			canvas.Line(0.66f, 0.44f, 0.66f, 0.7f, num);
			canvas.Arc(0.48f, 0.7f, 0.18f, num, 0f, 180f);
			canvas.Disc(0.55f, 0.46f, 0.095f);
			canvas.Line(0.3f, 0.52f, 0.22f, 0.52f, num);
			canvas.Line(0.22f, 0.52f, 0.22f, 0.66f, num);
			canvas.Line(0.22f, 0.66f, 0.3f, 0.66f, num);
			break;
		case AmethystIcon.Copy:
			canvas.Line(0.24f, 0.2f, 0.6f, 0.2f, num);
			canvas.Line(0.6f, 0.2f, 0.6f, 0.56f, num);
			canvas.Line(0.6f, 0.56f, 0.24f, 0.56f, num);
			canvas.Line(0.24f, 0.56f, 0.24f, 0.2f, num);
			canvas.Line(0.4f, 0.4f, 0.8f, 0.4f, num);
			canvas.Line(0.8f, 0.4f, 0.8f, 0.8f, num);
			canvas.Line(0.8f, 0.8f, 0.4f, 0.8f, num);
			canvas.Line(0.4f, 0.8f, 0.4f, 0.4f, num);
			break;
		case AmethystIcon.Trash:
			canvas.Line(0.22f, 0.3f, 0.78f, 0.3f, num);
			canvas.Line(0.4f, 0.22f, 0.6f, 0.22f, num);
			canvas.Line(0.3f, 0.32f, 0.34f, 0.8f, num);
			canvas.Line(0.7f, 0.32f, 0.66f, 0.8f, num);
			canvas.Line(0.34f, 0.8f, 0.66f, 0.8f, num);
			canvas.Line(0.45f, 0.4f, 0.46f, 0.72f, num);
			canvas.Line(0.55f, 0.4f, 0.54f, 0.72f, num);
			break;
		}
		return canvas.ToTexture();
	}
}
