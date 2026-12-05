using System;
using System.Collections;
using Amethyst.Patches;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace Amethyst;

public sealed class AmethystVersionChecker : MonoBehaviour
{
	internal enum CheckState
	{
		Checking,
		Ok,
		Failed
	}

	private const string Url = "https://api.github.com/repos/CN-SPPLAYER/Amethyst/releases/latest";

	private const int TimeoutSeconds = 8;

	internal static bool UpdateAvailable;

	internal static string LatestVersion = string.Empty;

	internal static CheckState State = CheckState.Checking;

	internal static bool Outdated;

	internal static bool UpToDate;

	internal static bool GatePending = true;

	internal static bool Finished => State != CheckState.Checking;

	public AmethystVersionChecker(IntPtr ptr)
		: base(ptr)
	{
	}

	internal static void ReleaseGate()
	{
		GatePending = false;
	}

	internal static void ForceFailed()
	{
		if (State == CheckState.Checking)
		{
			State = CheckState.Failed;
		}
	}

	private void Start()
	{
		try
		{
			((MonoBehaviour)this).StartCoroutine(CollectionExtensions.WrapToIl2Cpp(Fetch()));
		}
		catch
		{
			State = CheckState.Failed;
		}
		try
		{
			((MonoBehaviour)this).StartCoroutine(CollectionExtensions.WrapToIl2Cpp(SafetyNet()));
		}
		catch
		{
		}
	}

	private static IEnumerator SafetyNet()
	{
		float t = 0f;
		while (t < 13f)
		{
			if (!GatePending)
			{
				yield break;
			}
			t += Time.unscaledDeltaTime;
			yield return null;
		}
		ForceFailed();
		try
		{
		}
		catch
		{
			GatePending = false;
		}
	}

	private static IEnumerator Fetch()
	{
		UnityWebRequest req = null;
		try
		{
			req = UnityWebRequest.Get("https://api.github.com/repos/CN-SPPLAYER/Amethyst/releases/latest");
			if (req != null)
			{
				req.timeout = 8;
				req.SetRequestHeader("Accept", "application/vnd.github+json");
				req.SetRequestHeader("User-Agent", "Amethyst-Updater");
			}
		}
		catch
		{
		}
		if (req == null)
		{
			State = CheckState.Failed;
			yield break;
		}
		yield return req.SendWebRequest();
		bool flag = false;
		try
		{
			if ((int)req.result == 1 && req.downloadHandler != null && AmethystRelease.TryParse(req.downloadHandler.text, out var info) && !string.IsNullOrEmpty(info.Version))
			{
				LatestVersion = info.Version;
				int num = AmethystRelease.Compare(AmethystPlugin.PluginVersion, info.Version);
				Outdated = num > 0;
				UpToDate = num <= 0;
				UpdateAvailable = Outdated;
				flag = true;
			}
		}
		catch
		{
		}
		finally
		{
			try
			{
				req.Dispose();
			}
			catch
			{
			}
		}
		State = (flag ? CheckState.Ok : CheckState.Failed);
	}
}
