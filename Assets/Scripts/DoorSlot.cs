using System.Collections;
using UnityEngine;

public class DoorSlot : MonoBehaviour
{
    [SerializeField] GameObject doorway;
    [SerializeField] GameObject solidWall;
    [SerializeField] GameObject doorHardware;
    [SerializeField] GameObject lockedSignal;
    [SerializeField] GameObject openSignal;
    [SerializeField] bool canConnect = true;
    [SerializeField] bool isOpen;
    // Corridors turn this off so the door of a room/corridor connection is shown on the room side
    [SerializeField] bool prefersDoor = true;

    [Header("Roller shutter")]
    // Slats bottom first. Open = rolled up inside the housing above the opening.
    [SerializeField] Transform[] shutterSlats;
    [SerializeField] float slatHeight = 0.25f;
    [SerializeField] float openingHeight = 2.5f;
    [SerializeField] float stowedHeight = 2.75f;
    [SerializeField] float doorDuration = 0.8f;

    [Header("Sounds")]
    [SerializeField] AudioClip[] closeSounds;
    [SerializeField] AudioClip[] openSounds;

    public DoorSlot ConnectedTo { get; private set; }
    public bool CanConnect => canConnect;
    public bool IsConnected => ConnectedTo != null;

    bool ownsDoor = true;
    float closedAmount;
    Coroutine doorRoutine;

    private void Awake()
    {
        Refresh();
    }

    public bool Connect(DoorSlot other)
    {
        if (!canConnect || !other.canConnect) return false;

        ConnectedTo = other;
        other.ConnectedTo = this;
        // Both slots of a connection share one door, and only one of them shows it
        ownsDoor = prefersDoor || !other.prefersDoor;
        other.ownsDoor = !ownsDoor;
        SetOpen(true);
        return true;
    }

    public void SetOpen(bool open)
    {
        isOpen = open;
        Refresh();
        if (ConnectedTo && ConnectedTo.isOpen != open) ConnectedTo.SetOpen(open);
    }

    void Refresh()
    {
        bool open = isOpen && canConnect;
        // A connected door that gets closed (room lock-down) keeps its frame and rolls the shutter down.
        // Slots that were never connected are just wall.
        bool locked = !open && IsConnected;
        if(doorway) doorway.SetActive(open || locked);
        if(solidWall) solidWall.SetActive(!open && !locked);
        if(doorHardware) doorHardware.SetActive(ownsDoor);
        if(lockedSignal) lockedSignal.SetActive(locked && ownsDoor);
        if(openSignal) openSignal.SetActive(open && ownsDoor);
        MoveShutter(locked ? 1f : 0f);
    }

    void MoveShutter(float target)
    {
        // The shutter keeps its prefab (rolled up) position in the editor
        if (!Application.isPlaying || shutterSlats == null || shutterSlats.Length == 0) return;

        if (doorRoutine != null) StopCoroutine(doorRoutine);
        if (isActiveAndEnabled) doorRoutine = StartCoroutine(AnimateShutter(target));
        else PlaceShutter(closedAmount = target);
    }

    IEnumerator AnimateShutter(float target)
    {
        // Only the slot that shows the door plays the sound (both slots of a connection animate)
        if (ownsDoor && !Mathf.Approximately(closedAmount, target))
            SoundFX.Play(target > closedAmount ? closeSounds : openSounds, transform.position + Vector3.up * 2f, 0.8f);

        while (!Mathf.Approximately(closedAmount, target))
        {
            closedAmount = Mathf.MoveTowards(closedAmount, target, Time.deltaTime / doorDuration);
            PlaceShutter(closedAmount);
            yield return null;
        }
        doorRoutine = null;
    }

    // The bottom edge comes down from the top of the opening; slats above it stay in the housing
    void PlaceShutter(float amount)
    {
        float bottomEdge = openingHeight * (1f - Mathf.SmoothStep(0f, 1f, amount));
        for (int i = 0; i < shutterSlats.Length; i++)
        {
            float y = Mathf.Min(bottomEdge + slatHeight * (i + 0.5f), stowedHeight);
            Vector3 p = shutterSlats[i].localPosition;
            shutterSlats[i].localPosition = new Vector3(p.x, y, p.z);
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this == null || !gameObject.scene.IsValid()) return;
            Refresh();
        };
    }
#endif

    private void OnDrawGizmos()
    {
        Gizmos.color = !canConnect ? Color.red : isOpen ? Color.green : Color.yellow;
        Vector3 start = transform.position + Vector3.up;
        Gizmos.DrawRay(start, transform.forward * 1.5f);
        Gizmos.DrawSphere(start + transform.forward * 1.5f, 0.1f);
    }
}
