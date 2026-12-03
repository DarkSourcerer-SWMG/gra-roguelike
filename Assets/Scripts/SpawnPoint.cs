using UnityEngine;

public class SpawnPoint : MonoBehaviour
{
    [SerializeField] GameObject[] enemyPrefabs;
    [SerializeField, Range(0f, 1f)] float spawnChance = 1f;
    [Tooltip("Green teleport effect played when an enemy appears here (leave empty for none).")]
    [SerializeField] EnemyTeleport teleportEffect;

    public GameObject Spawn(Transform parent)
    {
        if (enemyPrefabs.Length == 0 || Random.value > spawnChance) return null;
        GameObject prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
        GameObject enemy = Instantiate(prefab, transform.position, transform.rotation, parent);
        if (teleportEffect) EnemyTeleport.Play(teleportEffect, enemy);
        return enemy;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.magenta;
        Vector3 center = transform.position + Vector3.up * 0.5f;
        Gizmos.DrawWireSphere(center, 0.5f);
        Gizmos.DrawRay(center, transform.forward);
    }
}
