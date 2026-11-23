using StarterAssets;
using UnityEngine;

public class HeadBob : MonoBehaviour
{
    [SerializeField] Transform cameraRoot;
    [SerializeField] float walkFrequency = 8f;
    [SerializeField] float sprintFrequency = 11f;
    [SerializeField] float verticalAmmount = 0.05f;
    [SerializeField] float horizontalAmmount = 0.025f;
    [SerializeField] float blendSpeed = 8f;

    CharacterController controller;
    FirstPersonController firstPersonController;
    Vector3 startPosition;
    float timer;
    float bobWeight;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        firstPersonController = GetComponent<FirstPersonController>();
        startPosition = cameraRoot.localPosition;
    }

    private void LateUpdate()
    {
        Vector3 horizontalVelocity = controller.velocity;
        horizontalVelocity.y = 0f;
        float speed = horizontalVelocity.magnitude;

        bool isWalking = firstPersonController.Grounded && speed > 0.1f;

        bobWeight = Mathf.MoveTowards(bobWeight, isWalking ? 1f : 0f, Time.deltaTime * blendSpeed);

        if (isWalking)
        {
            float sprintPercent = Mathf.InverseLerp(firstPersonController.MoveSpeed, firstPersonController.SprintSpeed, speed);
            timer += Time.deltaTime * Mathf.Lerp(walkFrequency, sprintFrequency, sprintPercent);
        }

        Vector3 offset = new Vector3(Mathf.Sin(timer) * horizontalAmmount, Mathf.Sin(timer * 2f) * verticalAmmount, 0f);

        cameraRoot.localPosition = startPosition + offset * bobWeight;
    }
}
