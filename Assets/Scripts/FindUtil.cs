using UnityEngine;

/// <summary>
/// Finds objects in the scene. Wraps the Unity 6 methods and the older ones,
/// so the same code compiles on both.
/// </summary>
public static class FindUtil
{
    public static T[] All<T>() where T : Object
    {
#if UNITY_2023_1_OR_NEWER
        return Object.FindObjectsByType<T>(FindObjectsSortMode.None);
#else
        return Object.FindObjectsOfType<T>();
#endif
    }

    public static T First<T>() where T : Object
    {
#if UNITY_2023_1_OR_NEWER
        return Object.FindFirstObjectByType<T>();
#else
        return Object.FindObjectOfType<T>();
#endif
    }
}
