using System;
using System.Linq;
using HarmonyLib;
using InnerNet;
using TMPro;
using UnityEngine;

namespace Amethyst.Patches;

[HarmonyPatch]
internal static class AmethystLobbySearchPatches
{
    internal static Scroller Scroller;

    [HarmonyPatch(typeof(FindAGameManager), "Start")]
    [HarmonyPrefix]
    private static void FindAGameManager_Start_Prefix(FindAGameManager __instance)
    {
        try
        {
            if (__instance.clearFilterButton != null) __instance.clearFilterButton.gameObject.SetUIColors("Disabled");
            if (__instance.serverButton != null)
            {
                __instance.serverButton.gameObject.SetUIColors("Inactive", "Disabled", "Background");
                __instance.serverButton.activeTextColor = AmethystFindGameUiColors.Theme * 0.3f;
            }

            if (__instance.gameContainers == null) return;

            foreach (var con in __instance.gameContainers)
            {
                if (con == null) continue;
                var roll = con.GetComponent<ButtonRolloverHandler>();
                if (roll == null) continue;

                roll.OverColor = AmethystFindGameUiColors.Theme;
            }

            if (AmethystConfig.ExpandLobbySearch == null || !AmethystConfig.ExpandLobbySearch.Value) return;

            ExpandLobbyList(__instance);
        }
        catch { }
    }

    private static void ExpandLobbyList(FindAGameManager instance)
    {
        if (instance.gameContainers == null || instance.gameContainers.Length < 5) return;
        if (Scroller != null && instance.gameContainers.Length > 5) return;

        GameContainer prefab = instance.gameContainers[4];
        if (prefab == null) return;

        Transform parent = prefab.transform.parent;
        if (parent == null) return;
        if (parent.Find("GameListScroller") != null) return;

        var list = new GameObject("GameListScroller");
        list.transform.SetParent(parent);

        Scroller = list.AddComponent<Scroller>();
        Scroller.Inner = list.transform;
        Scroller.MouseMustBeOverToScroll = true;

        var box = parent.gameObject.AddComponent<BoxCollider2D>();
        box.size = new Vector2(100f, 100f);
        Scroller.ClickMask = box;
        Scroller.ScrollWheelSpeed = 0.3f;
        Scroller.SetYBoundsMin(0f);
        Scroller.SetYBoundsMax(3.5f);
        Scroller.allowY = true;

        foreach (var con in instance.gameContainers)
        {
            if (con == null) continue;
            con.transform.SetParent(list.transform);
            var oldPos = con.transform.position;
            con.transform.position = new Vector3(oldPos.x, oldPos.y, 25);
        }

        var oldGameContainers = instance.gameContainers.ToList();

        for (int i = 0; i < 5; i++)
        {
            GameContainer extra = UnityEngine.Object.Instantiate(prefab, list.transform);
            if (extra == null) continue;
            var oldPos = extra.transform.position;
            extra.transform.position = new Vector3(oldPos.x, oldPos.y - 0.75f * (i + 1), 25);
            oldGameContainers.Add(extra);
        }

        instance.gameContainers = oldGameContainers.ToArray();

        SpriteRenderer cutOffTop = CreateBlackSquareSprite();
        cutOffTop.transform.SetParent(list.transform.parent);
        cutOffTop.transform.localPosition = new Vector3(0, 3, 1);
        cutOffTop.transform.localScale = new Vector3(1500, 200, 100);
    }

    private static SpriteRenderer CreateBlackSquareSprite()
    {
        var square = new GameObject("CutOffTop");
        var renderer = square.AddComponent<SpriteRenderer>();
        Texture2D texture = new Texture2D(100, 100);
        Color[] pixels = texture.GetPixels();
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = Color.black;
        }
        texture.SetPixels(pixels);
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), Vector2.one * 0.5f);
        renderer.sprite = sprite;
        square.transform.localScale = new Vector3(100, 100, 1);
        return renderer;
    }

    [HarmonyPatch(typeof(FindAGameManager), "RefreshList")]
    [HarmonyPostfix]
    private static void FindAGameManager_RefreshList_Postfix(FindAGameManager __instance)
    {
        try { Scroller?.ScrollRelative(new Vector2(0f, -100f)); }
        catch { }
    }

    [HarmonyPatch(typeof(FindAGameManager), "Start")]
    [HarmonyPostfix]
    private static void ApplyNavigationColors(FindAGameManager __instance)
    {
        AmethystFindGameUiColors.StyleNavigationButton(__instance.refreshButton);
        if (__instance.BackButton != null)
            AmethystFindGameUiColors.StyleNavigationButton(__instance.BackButton.GetComponent<PassiveButton>());
    }

    [HarmonyPatch(typeof(FindAGameManager), "HandleList")]
    [HarmonyPostfix]
    private static void FindAGameManager_HandleList_Postfix(FindAGameManager __instance, HttpMatchmakerManager.FindGamesListFilteredResponse response)
    {
        if (__instance == null || __instance.gameContainers == null || response == null) return;
        if (response.Games == null) return;

        bool sortEnabled = AmethystConfig.RoomSortByPlayerCount != null && AmethystConfig.RoomSortByPlayerCount.Value;
        bool expandEnabled = AmethystConfig.ExpandLobbySearch != null && AmethystConfig.ExpandLobbySearch.Value;

        try
        {
            GameListing[] games = response.Games.ToArray();

            if (sortEnabled && games.Length >= 2)
            {
                for (int i = 1; i < games.Length; i++)
                {
                    GameListing current = games[i];
                    if (current == null) continue;
                    int j = i - 1;
                    while (j >= 0)
                    {
                        GameListing prev = games[j];
                        if (prev == null) break;
                        if (Compare(current, prev) >= 0) break;
                        games[j + 1] = prev;
                        j--;
                    }
                    games[j + 1] = current;
                }
            }

            if (!sortEnabled && !expandEnabled) return;

            __instance.ResetContainers();

            int gameNum = 0;
            int count = 0;

            while (count < __instance.gameContainers.Length && count < games.Length)
            {
                GameListing game = games[count];
                if (game != null && game.Options != null)
                {
                    GameContainer con = __instance.gameContainers[gameNum];
                    if (con == null) break;
                    con.gameObject.SetActive(true);
                    con.SetGameListing(game);
                    con.SetupGameInfo();
                    gameNum++;
                }
                count++;
            }
        }
        catch { }
    }

    private static int Compare(GameListing x, GameListing y)
    {
        int byCount = y.PlayerCount.CompareTo(x.PlayerCount);
        if (byCount != 0) return byCount;

        string hostX = x.TrueHostName ?? string.Empty;
        string hostY = y.TrueHostName ?? string.Empty;
        return string.Compare(hostX, hostY, StringComparison.OrdinalIgnoreCase);
    }

    internal static void WriteHostInfo(GameContainer container)
    {
        if (container == null) return;
        if (AmethystConfig.RoomInfoDisplay != null && !AmethystConfig.RoomInfoDisplay.Value) return;

        try
        {
            Transform child = container.transform.Find("Container");
            if (child == null) return;

            Transform tmproObject = child.Find("TrueHostName_TMP");
            TMP_Text tmpro = tmproObject != null ? tmproObject.GetComponent<TextMeshPro>() : null;
            if (tmpro == null) tmpro = CreateNewTextMeshPro(child);
            if (tmpro == null) return;

            tmpro.font = container.capacity != null ? container.capacity.font : tmpro.font;
            tmpro.fontSize = 3f;
            tmpro.text = FormatGameInfoText(container.gameListing);
            tmpro.gameObject.SetActive(true);
        }
        catch { }
    }

    private static TMP_Text CreateNewTextMeshPro(Transform parent)
    {
        
        var tmproObject = new GameObject("TrueHostName_TMP").transform;
        tmproObject.SetParent(parent, true);

        var aspectPos = tmproObject.gameObject.AddComponent<AspectPosition>();
        aspectPos.Alignment = AspectPosition.EdgeAlignments.Center;
        aspectPos.anchorPoint = new Vector2(0.2f, 0.5f);
        aspectPos.DistanceFromEdge = new Vector3(10.9f, -2.17f, -2f);
        aspectPos.AdjustPosition();

        return tmproObject.gameObject.AddComponent<TextMeshPro>();
    }

    private static string FormatGameInfoText(GameListing listing)
    {
        
        if (listing == null) return string.Empty;
        string hostStr = !string.IsNullOrEmpty(listing.TrueHostName) ? listing.TrueHostName : listing.HostName;
        if (string.IsNullOrWhiteSpace(hostStr)) hostStr = "Unknown";
        hostStr = hostStr.Replace("<", "\u2039").Replace(">", "\u203A");

        string platform = GetPlatformName(listing.Platform);
        if (string.IsNullOrEmpty(platform)) platform = "Unknown";

        string code;
        try { code = GameCode.IntToGameName(listing.GameId); } catch { code = string.Empty; }
        if (string.IsNullOrWhiteSpace(code)) code = "Unknown";

        return $"{hostStr}{Environment.NewLine}<size=65%>{platform} ({code})";
    }

    private static string GetPlatformName(Platforms platform)
    {
        return platform switch
        {
            Platforms.StandaloneSteamPC => "Steam",
            Platforms.StandaloneEpicPC => "Epic Games",
            Platforms.StandaloneWin10 => "Microsoft Store",
            Platforms.StandaloneMac => "Mac OS",
            Platforms.StandaloneItch => "Itch.io",
            Platforms.Xbox => "Xbox",
            Platforms.Playstation => "Playstation",
            Platforms.Switch => "Switch",
            Platforms.Android => "Android",
            Platforms.IPhone => "IPhone",
            Platforms.Unknown => "None",
            _ => string.Empty,
        };
    }
}

[HarmonyPatch(typeof(GameContainer), "SetupGameInfo")]
internal static class AmethystGameContainerInfoPatch
{
    private static void Postfix(GameContainer __instance)
    {
        AmethystLobbySearchPatches.WriteHostInfo(__instance);
    }
}

internal static class AmethystFindGameUiColors
{
    internal static void StyleNavigationButton(PassiveButton button)
    {
        if (button == null) return;
        foreach (var sprite in button.GetComponentsInChildren<SpriteRenderer>(true))
            AmethystUiSpriteTone.Apply(sprite);
        Color normal = Color.Lerp(Theme, Color.black, 0.25f);
        Color hover = Color.Lerp(Theme, Color.white, 0.2f);
        Color disabled = new Color(0.32f, 0.30f, 0.36f, 1f);
        button.gameObject.SetUIColors(normal);
        if (button.activeSprites != null) button.activeSprites.SetUIColors(hover);
        if (button.selectedSprites != null) button.selectedSprites.SetUIColors(hover);
        if (button.onClickSprites != null) button.onClickSprites.SetUIColors(Theme);
        if (button.disabledSprites != null) button.disabledSprites.SetUIColors(disabled);

        foreach (var roll in button.GetComponentsInChildren<ButtonRolloverHandler>(true))
        {
            roll.UseObjectsOutColor = false;
            roll.OutColor = normal;
            roll.OverColor = hover;
            roll.UnselectedColor = disabled;
            if (roll.Target != null) roll.Target.color = normal;
            if (roll.Target2 != null) roll.Target2.color = normal;
        }
        button.activeTextColor = Color.white;
        button.inactiveTextColor = Color.white;
        button.selectedTextColor = Color.white;
        button.selectedInactiveTextColor = Color.white;
        button.disabledTextColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        if (button.buttonText != null) button.buttonText.color = Color.white;
    }

    internal static Color Theme
    {
        get { try { return AmethystStyle.Current.Accent; } catch { return Color.white; } }
    }

    internal static void SetUIColors(this GameObject go, params string[] avoidGoName)
    {
        go.SetUIColors(null, null, avoidGoName);
    }

    internal static void SetUIColors(this GameObject go, Func<SpriteRenderer, bool> check = null, params string[] avoidGoName)
    {
        go.SetUIColors(null, check, avoidGoName);
    }

    internal static void SetUIColors(this GameObject go, Color? color = null, Func<SpriteRenderer, bool> check = null, params string[] avoidGoName)
    {
        if (go == null) return; 
        var sprites = go.GetComponentsInChildren<SpriteRenderer>(true);
        foreach (var sprite in sprites)
        {
            if (sprite == null) continue; 
            if (avoidGoName.Any(name => sprite.gameObject.name == name)) continue;
            if (check == null || check(sprite))
                AddColor(sprite, color);
        }
    }

    internal static void AddColor(SpriteRenderer sprite, Color? color = null)
    {
        if (sprite == null) return; 

        Color c = color ?? Theme;
        sprite.color = new Color(c.r, c.g, c.b, sprite.color.a);
    }
}
