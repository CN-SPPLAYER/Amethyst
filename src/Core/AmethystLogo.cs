using System;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Amethyst;

internal static class AmethystLogo
{
	private static Texture2D _texture;

	private static GUIStyle _style;

	private static bool _attempted;

	internal static Texture2D Texture
	{
		get
		{
			//IL_008a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0091: Expected O, but got Unknown
			//IL_0035: Unknown result type (might be due to invalid IL or missing references)
			//IL_003b: Expected O, but got Unknown
			//IL_0056: Unknown result type (might be due to invalid IL or missing references)
			//IL_005d: Unknown result type (might be due to invalid IL or missing references)
			if (_attempted)
			{
				return _texture;
			}
			_attempted = true;
			try
			{
				byte[] array = AmethystExternalResources.LoadBytes("AmethystLogo.png", "Amethyst.Resources.AmethystLogo.png");
				if (array == null || array.Length == 0)
				{
					return null;
				}
				Texture2D val = new Texture2D(2, 2, (TextureFormat)5, false);
				if (!ImageConversion.LoadImage(val, array, true))
				{
					Object.Destroy((Object)(object)val);
					return null;
				}
				((Object)val).hideFlags = (((Object)val).hideFlags | (HideFlags)0x3D);
				((Texture)val).filterMode = (FilterMode)1;
				((Texture)val).wrapMode = (TextureWrapMode)1;
				_texture = val;
			}
			catch (Exception ex)
			{
				ManualLogSource logger = AmethystPlugin.Logger;
				if (logger != null)
				{
					bool flag = default(bool);
					BepInExWarningLogInterpolatedStringHandler val2 = new BepInExWarningLogInterpolatedStringHandler(13, 1, out flag);
					if (flag)
					{
						((BepInExLogInterpolatedStringHandler)val2).AppendLiteral("[Logo] ����ʧ��: ");
						((BepInExLogInterpolatedStringHandler)val2).AppendFormatted<string>(ex.Message);
					}
					logger.LogWarning(val2);
				}
			}
			return _texture;
		}
	}

	internal static void Draw(Rect rect)
	{
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Expected O, but got Unknown
		Texture2D texture = Texture;
		if (!((Object)(object)texture == (Object)null))
		{
			if (_style == null)
			{
				_style = new GUIStyle();
			}
			_style.normal.background = texture;
			Color color = GUI.color;
			GUI.color = new Color(1f, 1f, 1f, color.a);
			GUI.Box(rect, GUIContent.none, _style);
			GUI.color = color;
		}
	}
}
