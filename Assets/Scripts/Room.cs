using UnityEngine;
using System.Collections.Generic;

public class Room : MonoBehaviour
{
    [SerializeField] Vector3 size = new Vector3(8.2f, 4f, 8.2f);

    DoorSlot[] slots;
    readonly List<GameObject> enemies = new();
    bool doorsLocked;

    bool spawnOnEnter;
    bool hasSpawned;

    public DoorSlot[] Slots
    {
        get
        {
            if (slots == null) slots = GetComponentsInChildren<DoorSlot>();
            return slots;
        }
    }

    public Bounds GetBounds()
    {
        Vector3 worldSize = transform.rotation * size;
        worldSize = new Vector3(Mathf.Abs(worldSize.x), Mathf.Abs(worldSize.y), Mathf.Abs(worldSize.z));
        return new Bounds(transform.position + Vector3.up * size.y / 2f, worldSize);
    }

    public void ArmEnemySpaw()
    {
        spawnOnEnter = true;

        BoxCollider trigger = gameObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.isTrigger = true;
        trigger.center = Vector3.up * size.y / 2;
        trigger.size = size - new Vector3(2f, 0f, 2f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!spawnOnEnter || hasSpawned || !other.CompareTag("Player")) return;

        hasSpawned = true;
        SpawnEnemies();
        if (enemies.Count > 0) SetDoorsOpen(false);
    }

    void SetDoorsOpen(bool open)
    {
        doorsLocked = !open;
        foreach (DoorSlot slot in Slots)
            if (slot.IsConnected) slot.SetOpen(open);
    }

    public void SpawnEnemies()
    {
        foreach (SpawnPoint point in GetComponentsInChildren<SpawnPoint>())
        {
            GameObject enemy = point.Spawn(transform);
            if(enemy) enemies.Add(enemy);
        }
            
    }

    private void Update()
    {
        if (!doorsLocked) return;

        // bodies stay in the level now, so count an enemy as gone once it is dead
        enemies.RemoveAll(enemy => enemy == null || (enemy.TryGetComponent(out Enemy e) && e.IsDead));
        if (enemies.Count == 0) SetDoorsOpen(true);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Bounds bounds = GetBounds();
        Gizmos.DrawWireCube(bounds.center, bounds.size);
    }
    
}
