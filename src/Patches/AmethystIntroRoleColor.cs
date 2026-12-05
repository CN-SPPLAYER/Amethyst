using System;
using System.Collections;
using System.Reflection;
using AmongUs.GameOptions;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using TMPro;
using UnityEngine;
using Amethyst;

namespace Amethyst.Patches;

internal static class AmethystIntroRoleColor
{
    private static bool _active;

    internal static bool Active => _active;
    internal static void Begin() => _active = true;
    internal static void End() => _active = false;

    internal static void ApplyTo(IntroCutscene intro)
    {
        if (!AmethystRoleColors.Enabled) return;
        if (intro == null) return;

        try
        {
            _active = true;

            PlayerControl local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null || local.Data.Role == null) return;

            RoleBehaviour role = local.Data.Role;
            Color want = AmethystRoleColors.ColorOf(role.Role);

            Apply(intro.YouAreText, want);
            Apply(intro.RoleText, want);
            Apply(intro.RoleBlurbText, want);
        }
        catch { }
    }

    internal static void Tick()
    {
        if (!_active) return;
        try { ApplyTo(IntroCutscene.Instance); } catch { }
    }

    private static void Apply(TextMeshPro text, Color want)
    {
        if (text == null) return;
        try
        {
            Color cur = text.color;
            if (Mathf.Abs(cur.r - want.r) > 0.004f
                || Mathf.Abs(cur.g - want.g) > 0.004f
                || Mathf.Abs(cur.b - want.b) > 0.004f)
            {
                want.a = cur.a;
                text.color = want;
            }
        }
        catch { }
    }

    internal static void StartBarFade(IntroCutscene intro)
    {
        try
        {
            if (intro == null) return;
            if (!AmethystRoleColors.Enabled) return;

            PlayerControl local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null || local.Data.Role == null) return;

            Color want = AmethystRoleColors.ColorOf(local.Data.Role.Role);
            AmongUsClient client = AmongUsClient.Instance;
            if (client == null) return;

            client.StartCoroutine(CoBarFade(intro, want).WrapToIl2Cpp());
        }
        catch { }
    }

    private static IEnumerator CoBarFade(IntroCutscene intro, Color want)
    {
        yield return new WaitForSecondsRealtime(1f);

        const float duration = 1.1f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (!StepBar(intro, want, elapsed / duration)) yield break;
            elapsed += 0.02f;
            yield return new WaitForSecondsRealtime(0.02f);
        }

        PinBar(intro, want);
    }

    private static bool StepBar(IntroCutscene intro, Color want, float t)
    {
        try
        {
            MeshRenderer bar = ResolveBar(intro);
            if (bar == null) return false;

            Color cur = bar.material.color;
            Color next = Color.Lerp(cur, want, t);
            next.a = cur.a;
            bar.material.color = next;
            return true;
        }
        catch { return false; }
    }

    private static void PinBar(IntroCutscene intro, Color want)
    {
        try
        {
            MeshRenderer bar = ResolveBar(intro);
            if (bar == null) return;

            Color c = want;
            c.a = bar.material.color.a;
            bar.material.color = c;
        }
        catch { }
    }

    private static MeshRenderer ResolveBar(IntroCutscene intro)
    {
        if (intro == null) return null;

        MeshRenderer bar = intro.BackgroundBar;
        if (bar == null) return null;
        if (bar.material == null) return null;

        return bar;
    }
}

[HarmonyPatch]
internal static class AmethystShowRoleStateMachinePatch
{
    
    internal static MethodBase TargetMethod()
    {
        try
        {
            Type intro = typeof(IntroCutscene);
            foreach (Type nested in intro.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
            {
                
                bool nameLooksRight = nested.Name.IndexOf("ShowRole", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!nameLooksRight) continue;

                MethodInfo moveNext = nested.GetMethod("MoveNext",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (moveNext != null)
                {
                    return moveNext;
                }
            }

            AmethystPlugin.Logger?.LogWarning("[IntroRoleColor] ShowRole state machine not found; falling back to per-frame tick.");
        }
        catch (Exception ex)
        {
            AmethystPlugin.Logger?.LogWarning($"[IntroRoleColor] TargetMethod failed: {ex.Message}");
        }
        return null;
    }

    private static void Postfix(object __instance, ref bool __result)
    {
        try
        {
            if (!__result) return;   

            IntroCutscene intro = ResolveIntro(__instance);
            if (intro == null) return;

            AmethystIntroRoleColor.ApplyTo(intro);
        }
        catch { }
    }

    private static IntroCutscene ResolveIntro(object stateMachine)
    {
        if (stateMachine == null) return null;

        try
        {
            PropertyInfo prop = AccessTools.Property(stateMachine.GetType(), "__4__this");
            if (prop != null)
            {
                object owner = prop.GetValue(stateMachine);
                if (owner is IntroCutscene ic) return ic;
            }
        }
        catch { }

        try { return IntroCutscene.Instance; } catch { return null; }
    }
}

[HarmonyPatch(typeof(IntroCutscene), "OnDestroy")]
internal static class AmethystIntroRoleColorDestroyPatch
{
    private static void Postfix() => AmethystIntroRoleColor.End();
}

[HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.BeginCrewmate))]
internal static class AmethystIntroBarCrewmatePatch
{
    private static void Postfix(IntroCutscene __instance) => AmethystIntroRoleColor.StartBarFade(__instance);
}

[HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.BeginImpostor))]
internal static class AmethystIntroBarImpostorPatch
{
    private static void Postfix(IntroCutscene __instance) => AmethystIntroRoleColor.StartBarFade(__instance);
}
