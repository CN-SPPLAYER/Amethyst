using UnityEngine;

namespace Amethyst.Patches;

internal static class AmethystPerformance
{
    
    internal const int CadenceNormal = 20;
    internal const int CadenceLowLoad = 40;

    internal const int RenderStrideNormal = 1;
    internal const int RenderStrideLowLoad = 3;

    private static int _cfgFrame = -1;
    private static bool _lowLoad;

    internal static bool LowLoad
    {
        get { Refresh(); return _lowLoad; }
    }

    private static void Refresh()
    {
        int frame = Time.frameCount;
        if (frame == _cfgFrame) return;
        _cfgFrame = frame;

        try { _lowLoad = AmethystConfig.PerfLowLoad != null && AmethystConfig.PerfLowLoad.Value; }
        catch { _lowLoad = false; }
    }

    internal static int CadenceFor()
    {
        Refresh();
        return _lowLoad ? CadenceLowLoad : CadenceNormal;
    }

    internal static int RenderStride
    {
        get { Refresh(); return _lowLoad ? RenderStrideLowLoad : RenderStrideNormal; }
    }

    internal static void Reset()
    {
        _cfgFrame = -1;
    }
}
