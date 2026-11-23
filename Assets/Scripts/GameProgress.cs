using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Story and puzzle progress for one play-through.
///   flags    : yes/no facts, such as "vault_key" or "read_mirror"   (Dictionary)
///   counters : things you collect, such as "film" (3 needed)        (Dictionary)
///   pre-armed: a puzzle that was solved before you picked up the item. The item arms when picked up.
/// Reset by GameManager when the game scene starts.
/// </summary>
public static class GameProgress
{
    static readonly Dictionary<string, bool> flags = new Dictionary<string, bool>();
    static readonly Dictionary<string, int> counters = new Dictionary<string, int>();
    static readonly HashSet<string> preArmed = new HashSet<string>();

    /// <summary>Fires whenever a flag or counter changes.</summary>
    public static event Action Changed;

    /// <summary>Time.time when this play-through started.</summary>
    public static float StartTime { get; private set; }

    public static void Reset()
    {
        flags.Clear();
        counters.Clear();
        preArmed.Clear();
        StartTime = Time.time;
    }

    // ---------- flags ----------
    public static void SetFlag(string name, bool value = true)
    {
        if (string.IsNullOrEmpty(name)) return;
        flags[name] = value;
        Changed?.Invoke();
    }

    public static bool HasFlag(string name)
    {
        return !string.IsNullOrEmpty(name) && flags.TryGetValue(name, out bool v) && v;
    }

    // ---------- counters ----------
    public static int AddCounter(string name, int amount = 1)
    {
        counters.TryGetValue(name, out int current);
        current += amount;
        counters[name] = current;
        Changed?.Invoke();
        return current;
    }

    public static int GetCounter(string name)
    {
        return counters.TryGetValue(name, out int v) ? v : 0;
    }

    // ---------- items solved before they were found ----------
    public static void PreArm(string itemId)
    {
        if (!string.IsNullOrEmpty(itemId)) preArmed.Add(itemId);
    }

    public static bool ConsumePreArm(string itemId)
    {
        return preArmed.Remove(itemId);
    }
}
