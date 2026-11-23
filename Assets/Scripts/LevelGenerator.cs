using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.UIElements;


public class LevelGenerator : MonoBehaviour
{
    [SerializeField] Room startRoom;
    [SerializeField] Room[] roomPrefabs;
    [SerializeField] Room[] corridorPrefabs;
    [SerializeField] int roomCount = 6;
    [SerializeField] int attemptsPerSlot = 10;
    [SerializeField] int seed;
    [SerializeField] NavMeshSurface navMeshSurface;

    readonly List<Room> placedRooms = new();
    readonly List<DoorSlot> openSlots = new();

    void Start()
    {
        Generate();
    }

    [ContextMenu("Generate")]
    public void Generate()
    {
        Clear();

        int usedSeed = seed != 0 ? seed : Random.Range(1, int.MaxValue);
        Random.InitState(usedSeed);
        Debug.Log($"Level seed: {usedSeed}");

        Room start = Spawn(startRoom);
        AddRoom(start);

        int roomsPlaced = 1;
        while (roomsPlaced < roomCount && openSlots.Count > 0)
        {
            DoorSlot target = openSlots[Random.Range(0, openSlots.Count)];
            openSlots.Remove(target);

            if (TryAttachCorridorAndRoom(target)) roomsPlaced++;
        }

        if (roomsPlaced < roomCount)
        {
            Debug.LogWarning($"Only placed {roomsPlaced} of {roomCount} rooms");
        }

        if (navMeshSurface) navMeshSurface.BuildNavMesh();

        if (Application.isPlaying)
        {
            foreach (Room room in placedRooms)
                if (room != start) room.ArmEnemySpaw();
        }
    }

    bool TryAttachCorridorAndRoom(DoorSlot target)
    {
        for (int i = 0; i < attemptsPerSlot; i++)
        {
            Room corridor = TryPlace(RandomFrom(corridorPrefabs), target, out DoorSlot corridorEntry);
            if (!corridor) continue;

            placedRooms.Add(corridor);

            foreach (DoorSlot corridorExit in Shuffled(corridor.Slots))
            {
                if (corridorExit == corridorEntry || !corridorExit.CanConnect) continue;

                Room room = TryPlace(RandomFrom(roomPrefabs), corridorExit, out DoorSlot roomEntry);
                if (!room) continue;

                target.Connect(corridorEntry);
                corridorExit.Connect(roomEntry);
                AddRoom(room);
                return true;
            }

            placedRooms.Remove(corridor);
            Discard(corridor.gameObject);
        }
        return false;
    }

    Room TryPlace(Room prefab, DoorSlot target, out DoorSlot entry)
    {
        Room room = Spawn(prefab);

        foreach (DoorSlot slot in Shuffled(room.Slots))
        {
            if (!slot.CanConnect) continue;

            Align(room, slot, target);
            if (!Overlaps(room.GetBounds()))
            {
                entry = slot;
                return room;
            }
        }

        Discard(room.gameObject);
        entry = null;
        return null;
    }

    // Doors only open through Connect, regardless of how the prefab was saved.
    Room Spawn(Room prefab)
    {
        Room room = Instantiate(prefab, transform);
        foreach (DoorSlot slot in room.Slots) slot.SetOpen(false);
        return room;
    }

    void Align(Room room, DoorSlot slot, DoorSlot target)
    {
        float angle = Vector3.SignedAngle(slot.transform.forward, -target.transform.forward, Vector3.up);
        room.transform.Rotate(0f, angle, 0f, Space.World);
        room.transform.rotation = Quaternion.Euler(0f, Mathf.Round(room.transform.eulerAngles.y / 90f) * 90f, 0f);

        room.transform.position += target.transform.position - slot.transform.position;
        Vector3 p = room.transform.position;
        room.transform.position = new Vector3(Snap(p.x), Snap(p.y), Snap(p.z));
    }

    bool Overlaps(Bounds bounds)
    {
        bounds.Expand(-0.1f);
        foreach (Room placed in placedRooms)
            if (bounds.Intersects(placed.GetBounds())) return true;
        return false;
    }

    void AddRoom(Room room)
    {
        placedRooms.Add(room);
        foreach (DoorSlot slot in room.Slots)
            if (slot.CanConnect && !slot.IsConnected) openSlots.Add(slot);
    }

    void Clear()
    {
        placedRooms.Clear();
        openSlots.Clear();
        for(int i = transform.childCount -1; i>=0; i--)
            Discard(transform.GetChild(i).gameObject);
    }

    void Discard(GameObject go)
    {
        go.SetActive(false);
        if (Application.isPlaying) Destroy(go);
        else DestroyImmediate(go);
    }

    static T RandomFrom<T>(T[] items) => items[Random.Range(0, items.Length)];

    static List<T> Shuffled<T>(T[] items)
    {
        List<T> list = new(items);
        for(int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]); 
        }
        return list;
    }

    static float Snap(float value) => Mathf.Round(value * 100f) / 100f;

}
