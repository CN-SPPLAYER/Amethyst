using System;
using System.Collections.Generic;
using UnityEngine;

namespace Amethyst.Api;

public sealed class Dispatcher : MonoBehaviour
{
    private static Dispatcher _instance;

    private readonly Queue<Action> _queue = new Queue<Action>();
    private readonly object _gate = new object();

    public Dispatcher(IntPtr ptr) : base(ptr)
    {
    }

    internal static Dispatcher Ensure()
    {
        if (_instance != null) return _instance;

        try
        {
            GameObject host = new GameObject("AmethystApiDispatcher");
            UnityEngine.Object.DontDestroyOnLoad(host);
            _instance = host.AddComponent<Dispatcher>();
        }
        catch (Exception)
        {
        }

        return _instance;
    }

    public static void Enqueue(Action action)
    {
        if (action == null) return;

        Dispatcher dispatcher = _instance ?? Ensure();
        if (dispatcher == null)
        {
            try { action(); } catch (Exception) { }
            return;
        }

        lock (dispatcher._gate) dispatcher._queue.Enqueue(action);
    }

    private void Update()
    {
        while (true)
        {
            Action action;
            lock (_gate)
            {
                if (_queue.Count == 0) return;
                action = _queue.Dequeue();
            }

            try { action(); }
            catch (Exception error) { AmethystPlugin.Logger?.LogWarning("[Api] dispatch failed: " + error.Message); }
        }
    }
}
