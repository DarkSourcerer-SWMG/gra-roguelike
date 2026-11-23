using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Minimal UI minimap: explored rooms as flat blocks, enemies as dots, player arrow in the middle.
// Rooms come from the Room components, so it follows whatever the level generator builds.
// Put it on a masked UI panel (RectMask2D); "content" is an empty child that gets moved and rotated.
public class Minimap : MonoBehaviour
{
    [SerializeField] RectTransform content;
    [SerializeField] RectTransform playerIcon;
    [SerializeField] float viewRange = 36f;          // metres shown across the map
    [SerializeField] bool rotateWithPlayer = true;   // true: facing direction is always up

    [Header("Rooms")]
    [SerializeField] bool revealOnVisit = true;      // only draw rooms the player has been in or near
    [SerializeField] float revealDistance = 3f;
    [SerializeField] float roomGap = 0.4f;           // metres trimmed off each edge so rooms read as separate blocks
    [SerializeField] Color roomColor = new Color(1f, 0.75f, 0.25f, 0.14f);
    [SerializeField] Color currentRoomColor = new Color(1f, 0.75f, 0.25f, 0.3f);

    [Header("Enemies")]
    [SerializeField] Color enemyColor = new Color(1f, 0.2f, 0.12f, 1f);
    [SerializeField] float enemyDotSize = 6f;

    const float RefreshInterval = 0.25f;

    Transform player;
    RectTransform rect;
    readonly Dictionary<Room, Image> roomImages = new();
    readonly HashSet<Room> visited = new();
    readonly List<Image> enemyDots = new();
    Enemy[] enemies = new Enemy[0];
    float refreshTimer;

    private void Awake()
    {
        rect = (RectTransform)transform;
    }

    private void Start()
    {
        PlayerHealth playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (playerHealth) player = playerHealth.transform;
    }

    private void LateUpdate()
    {
        if (!player || !content) return;

        refreshTimer -= Time.deltaTime;
        if (refreshTimer <= 0f)
        {
            refreshTimer = RefreshInterval;
            RefreshRooms();
            enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        }

        float scale = rect.rect.width / viewRange;
        UpdateRooms(scale);
        UpdateEnemies(scale);

        // keep the player in the middle; rotate the world so the facing direction points up
        Vector2 playerPos = Flat(player.position);
        Quaternion rotation = rotateWithPlayer ? Quaternion.Euler(0f, 0f, player.eulerAngles.y) : Quaternion.identity;
        content.localRotation = rotation;
        content.anchoredPosition = rotation * (-playerPos * scale);
        if (playerIcon) playerIcon.localRotation = rotateWithPlayer ? Quaternion.identity : Quaternion.Euler(0f, 0f, -player.eulerAngles.y);
    }

    void RefreshRooms()
    {
        foreach (Room room in FindObjectsByType<Room>(FindObjectsSortMode.None))
        {
            if (roomImages.ContainsKey(room)) continue;
            Image image = CreateImage("Room", roomColor);
            image.transform.SetAsFirstSibling();   // rooms under the enemy dots
            roomImages[room] = image;
        }

        List<Room> removed = null;
        foreach (KeyValuePair<Room, Image> pair in roomImages)
            if (!pair.Key) (removed ??= new List<Room>()).Add(pair.Key);
        if (removed == null) return;
        foreach (Room room in removed)
        {
            Destroy(roomImages[room].gameObject);
            roomImages.Remove(room);
            visited.Remove(room);
        }
    }

    void UpdateRooms(float scale)
    {
        foreach (KeyValuePair<Room, Image> pair in roomImages)
        {
            Room room = pair.Key;
            Image image = pair.Value;
            if (!room || !room.gameObject.activeInHierarchy)
            {
                image.enabled = false;
                continue;
            }

            Bounds bounds = room.GetBounds();
            Vector3 flatPlayer = new Vector3(player.position.x, bounds.center.y, player.position.z);
            bool inside = bounds.Contains(flatPlayer);
            if (bounds.SqrDistance(flatPlayer) <= revealDistance * revealDistance) visited.Add(room);

            bool show = !revealOnVisit || visited.Contains(room);
            image.enabled = show;
            if (!show) continue;

            image.color = inside ? currentRoomColor : roomColor;
            RectTransform rt = image.rectTransform;
            rt.anchoredPosition = Flat(bounds.center) * scale;
            rt.sizeDelta = new Vector2(
                Mathf.Max(0f, bounds.size.x - roomGap * 2f),
                Mathf.Max(0f, bounds.size.z - roomGap * 2f)) * scale;
        }
    }

    void UpdateEnemies(float scale)
    {
        int count = 0;
        foreach (Enemy enemy in enemies)
        {
            if (!enemy || enemy.IsDead) continue;
            if (count == enemyDots.Count) enemyDots.Add(CreateImage("Enemy", enemyColor));

            Image dot = enemyDots[count++];
            dot.enabled = true;
            dot.rectTransform.anchoredPosition = Flat(enemy.transform.position) * scale;
            dot.rectTransform.sizeDelta = Vector2.one * enemyDotSize;
        }
        for (int i = count; i < enemyDots.Count; i++) enemyDots[i].enabled = false;
    }

    Image CreateImage(string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(content, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
}
