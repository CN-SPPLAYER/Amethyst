using System;
using System.Collections.Generic;

namespace Amethyst.Api;

public interface ILocalizationProvider
{
    bool TryGetString(string key, out string value);
}

public static class LocalizationManager
{
    private static readonly List<ILocalizationProvider> Providers = new List<ILocalizationProvider>();

    public static void Register(ILocalizationProvider provider)
    {
        if (provider == null) return;
        if (Providers.Contains(provider)) return;
        Providers.Add(provider);
    }

    public static bool Unregister(ILocalizationProvider provider)
    {
        return provider != null && Providers.Remove(provider);
    }

    public static bool TryGet(string key, out string value)
    {
        value = null;
        if (string.IsNullOrEmpty(key)) return false;

        for (int i = 0; i < Providers.Count; i++)
        {
            ILocalizationProvider provider = Providers[i];
            if (provider == null) continue;

            try
            {
                if (!provider.TryGetString(key, out string text)) continue;
                if (string.IsNullOrEmpty(text)) continue;
                value = text;
                return true;
            }
            catch (Exception)
            {
            }
        }

        return false;
    }

    public sealed class DictionaryProvider : ILocalizationProvider
    {
        private readonly Dictionary<string, string> _values;

        public DictionaryProvider(Dictionary<string, string> values)
        {
            _values = values ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        public Dictionary<string, string> Values => _values;

        public bool TryGetString(string key, out string value) => _values.TryGetValue(key, out value);
    }
}
