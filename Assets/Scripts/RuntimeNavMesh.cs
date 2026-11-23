using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Builds the NavMesh from the level's floors and walls when the game starts, so no
/// manual baking is needed. Doors and loose props are not part of it, which means
/// the Curator can walk through doorways (the Door script opens the door for him).
/// The Curator starts switched off and is switched on here, after the NavMesh exists.
/// Setup: add to the "Managers" object. Level Root = the object that holds floors and walls.
/// </summary>
[DefaultExecutionOrder(-10000)]
public class RuntimeNavMesh : MonoBehaviour
{
    [SerializeField] Transform levelRoot;
    [Tooltip("Objects that start switched off and are switched on after the bake (the Curator).")]
    [SerializeField] GameObject[] activateAfterBake;

    NavMeshDataInstance instance;

    void Awake()
    {
        if (levelRoot == null) Debug.LogWarning("RuntimeNavMesh: Level Root is not assigned.", this);
        else Bake();

        if (activateAfterBake == null) return;
        foreach (GameObject go in activateAfterBake)
        {
            if (go != null) go.SetActive(true);
        }
    }

    void OnDestroy()
    {
        if (instance.valid) instance.Remove();
    }

    void Bake()
    {
        var sources = new List<NavMeshBuildSource>();
        var markups = new List<NavMeshBuildMarkup>();
        NavMeshBuilder.CollectSources(levelRoot, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);

        Bounds bounds = new Bounds(levelRoot.position, Vector3.one);
        foreach (Collider c in levelRoot.GetComponentsInChildren<Collider>())
            bounds.Encapsulate(c.bounds);
        bounds.Expand(2f);

        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
        NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        if (data == null)
        {
            Debug.LogWarning("RuntimeNavMesh: the NavMesh could not be built.", this);
            return;
        }
        instance = NavMesh.AddNavMeshData(data);
    }
}
