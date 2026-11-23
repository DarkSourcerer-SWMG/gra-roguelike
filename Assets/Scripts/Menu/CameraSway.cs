using UnityEngine;

// Slow, small drift and roll so a static menu camera feels like it's aboard a ship.
public class CameraSway : MonoBehaviour
{
    [SerializeField] float positionAmount = 0.03f;
    [SerializeField] float rollAmount = 0.6f;
    [SerializeField] float speed = 0.35f;

    Vector3 startPosition;
    Quaternion startRotation;

    void Start()
    {
        startPosition = transform.localPosition;
        startRotation = transform.localRotation;
    }

    void Update()
    {
        float t = Time.time * speed;
        Vector3 offset = new Vector3(Mathf.Sin(t * 0.7f), Mathf.Sin(t * 1.3f) * 0.6f, 0f) * positionAmount;
        float roll = Mathf.Sin(t * 0.9f) * rollAmount;
        float pitch = Mathf.Sin(t * 0.55f) * rollAmount * 0.4f;
        transform.localPosition = startPosition + offset;
        transform.localRotation = startRotation * Quaternion.Euler(pitch, 0f, roll);
    }
}
