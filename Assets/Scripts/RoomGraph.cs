using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The building as a graph (GDD): rooms are nodes, doors are edges.
/// Built from every RoomNode and Door in the scene when the game starts.
/// Breadth-first search (BFS) is used for:
///   - the nearest safe room (respawn, and the hint shown while you are chased)
///   - choosing where the Curator patrols next (only rooms he can reach, never a safe room)
///   - checking whether a sound can be investigated by the Curator
/// Setup: add to one object in the game scene (for example "Managers").
/// </summary>
public class RoomGraph : MonoBehaviour
{
    public static RoomGraph Instance { get; private set; }

    readonly List<RoomNode> rooms = new List<RoomNode>();
    // Adjacency list: each room maps to the doors that touch it.
    readonly Dictionary<RoomNode, List<Door>> adjacency = new Dictionary<RoomNode, List<Door>>();

    public IReadOnlyList<RoomNode> Rooms => rooms;

    void Awake()
    {
        Instance = this;
        Build();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Build()
    {
        rooms.Clear();
        adjacency.Clear();

        foreach (RoomNode r in FindUtil.All<RoomNode>())
        {
            rooms.Add(r);
            adjacency[r] = new List<Door>();
        }

        foreach (Door d in FindUtil.All<Door>())
        {
            if (d.roomA != null && adjacency.ContainsKey(d.roomA)) adjacency[d.roomA].Add(d);
            if (d.roomB != null && adjacency.ContainsKey(d.roomB)) adjacency[d.roomB].Add(d);
        }
    }

    /// <summary>Which room is this point in? Null in a doorway or outside.</summary>
    public RoomNode RoomAt(Vector3 point)
    {
        foreach (RoomNode r in rooms)
        {
            if (r != null && r.Contains(point)) return r;
        }
        return null;
    }

    public bool IsInSafeRoom(Vector3 point)
    {
        RoomNode r = RoomAt(point);
        return r != null && r.isSafe;
    }

    static RoomNode OtherSide(Door d, RoomNode from)
    {
        return d.roomA == from ? d.roomB : d.roomA;
    }

    /// <summary>
    /// BFS from a room to the closest safe room. doorsAway is how many doors you pass.
    /// Locked doors are skipped, because you cannot walk through them.
    /// </summary>
    public RoomNode NearestSafeRoom(RoomNode start, out int doorsAway)
    {
        doorsAway = -1;
        if (start == null || !adjacency.ContainsKey(start)) return null;

        var queue = new Queue<RoomNode>();
        var distance = new Dictionary<RoomNode, int>();
        queue.Enqueue(start);
        distance[start] = 0;

        while (queue.Count > 0)
        {
            RoomNode room = queue.Dequeue();
            if (room.isSafe)
            {
                doorsAway = distance[room];
                return room;
            }

            foreach (Door d in adjacency[room])
            {
                if (d.IsLocked) continue;
                RoomNode next = OtherSide(d, room);
                if (next == null || distance.ContainsKey(next)) continue;
                distance[next] = distance[room] + 1;
                queue.Enqueue(next);
            }
        }
        return null;
    }

    /// <summary>
    /// Rooms the Curator could walk to from 'from': open doors only, and never through a safe room.
    /// </summary>
    List<RoomNode> CuratorReachable(RoomNode from)
    {
        var result = new List<RoomNode>();
        if (from == null || !adjacency.ContainsKey(from)) return result;

        var queue = new Queue<RoomNode>();
        var seen = new HashSet<RoomNode>();
        queue.Enqueue(from);
        seen.Add(from);

        while (queue.Count > 0)
        {
            RoomNode room = queue.Dequeue();
            result.Add(room);

            foreach (Door d in adjacency[room])
            {
                if (d.IsLocked) continue;
                RoomNode next = OtherSide(d, room);
                if (next == null || next.isSafe || seen.Contains(next)) continue;
                seen.Add(next);
                queue.Enqueue(next);
            }
        }
        return result;
    }

    /// <summary>Picks the next room the Curator patrols to (not the one he is in, never a safe room).</summary>
    public RoomNode PickPatrolRoom(RoomNode from)
    {
        List<RoomNode> options = CuratorReachable(from);
        options.Remove(from);

        if (options.Count == 0)
        {
            // He may be standing in a doorway. Fall back to any room that is not safe.
            foreach (RoomNode r in rooms)
            {
                if (r != null && !r.isSafe && r != from) options.Add(r);
            }
        }
        return options.Count > 0 ? options[Random.Range(0, options.Count)] : null;
    }

    /// <summary>Can the Curator investigate a sound at this point? False in safe rooms or behind locked doors.</summary>
    public bool CanCuratorInvestigate(Vector3 curatorPos, Vector3 target)
    {
        RoomNode targetRoom = RoomAt(target);
        if (targetRoom == null) return true;   // doorways and unknown spots are fine
        if (targetRoom.isSafe) return false;

        RoomNode here = RoomAt(curatorPos);
        if (here == null) return true;
        return CuratorReachable(here).Contains(targetRoom);
    }
}
