using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Amethyst.Api;

public static class AmethystFormat
{
    public const string HashSalt = "amethyst";

    public static string Tag(string text, Color color)
        => string.IsNullOrEmpty(text) ? text : "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + text + "</color>";

    public static string Tag(string text, string hex)
        => string.IsNullOrEmpty(text) || string.IsNullOrEmpty(hex) ? text : "<color=" + NormalizeHex(hex) + ">" + text + "</color>";

    public static string Size(string text, float percent)
        => string.IsNullOrEmpty(text) ? text : "<size=" + percent.ToString("0.##") + "%>" + text + "</size>";

    public static string NormalizeHex(string hex)
    {
        if (string.IsNullOrEmpty(hex)) return string.Empty;
        return hex[0] == '#' ? hex : "#" + hex;
    }

    public static Color ToColor(string hex)
    {
        if (string.IsNullOrEmpty(hex)) return Color.white;

        string v = NormalizeHex(hex).TrimStart('#');
        if (v.Length != 6 && v.Length != 8) return Color.white;

        try
        {
            byte r = Convert.ToByte(v.Substring(0, 2), 16);
            byte g = Convert.ToByte(v.Substring(2, 2), 16);
            byte b = Convert.ToByte(v.Substring(4, 2), 16);
            byte a = v.Length == 8 ? Convert.ToByte(v.Substring(6, 2), 16) : (byte)255;

            return new Color(r / 255f, g / 255f, b / 255f, a / 255f);
        }
        catch (Exception)
        {
            return Color.white;
        }
    }

    public static string ToHex(Color color, bool alpha = false)
        => alpha ? "#" + ColorUtility.ToHtmlStringRGBA(color) : "#" + ColorUtility.ToHtmlStringRGB(color);

    public static string Hash(string value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        string hex = Convert.ToHexString(bytes).ToLowerInvariant();

        return hex.Substring(0, 5) + hex.Substring(hex.Length - 4, 4);
    }

    public static string HashPuid(string puid) => string.IsNullOrEmpty(puid) ? string.Empty : Hash(puid);

    public static string HashFriendCode(string code) => string.IsNullOrEmpty(code) ? string.Empty : Hash(code);
}
