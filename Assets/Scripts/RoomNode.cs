using UnityEngine;

/// <summary>
/// One room of the Hollow Archive: a node in the room graph (GDD: rooms are nodes, doors are edges).
/// Put it on an empty object at the room's center and set the size to match the walls.
/// Safe rooms have a reading lamp. The Curator will not enter them.
/// </summary>
public class RoomNode : MonoBehaviour
{
    public string roomName = "Room";
    public bool isSafe;

    [Tooltip("Width (x), height (y) and depth (z) of the room. Used to tell which room a point is in.")]
    public Vector3 size = new Vector3(10f, 4f, 10f);

    [Tooltip("Places the Curator walks to when he patrols this room. Empty = the room center.")]
    public Transform[] patrolPoints;

    [Tooltip("Where the player appears when sent back to this room. Empty = the room center.")]
    public Transform respawnPoint;

    public bool Contains(Vector3 p)
    {
        Vector3 d = p - transform.position;
        return Mathf.Abs(d.x) <= size.x * 0.5f
            && Mathf.Abs(d.z) <= size.z * 0.5f
            && Mathf.Abs(d.y) <= size.y;
    }

    public Vector3 RandomPatrolPoint()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return transform.position;
        Transform t = patrolPoints[Random.Range(0, patrolPoints.Length)];
        return t != null ? t.position : transform.position;
    }

    public Vector3 RespawnPosition => respawnPoint != null ? respawnPoint.position : transform.position;

    public Quaternion RespawnRotation => respawnPoint != null ? respawnPoint.rotation : transform.rotation;

    void OnDrawGizmos()
    {
        Gizmos.color = isSafe ? new Color(1f, 0.85f, 0.3f, 0.35f) : new Color(0.3f, 0.5f, 1f, 0.2f);
        Gizmos.DrawWireCube(transform.position + Vector3.up * (size.y * 0.5f), size);
    }
}
