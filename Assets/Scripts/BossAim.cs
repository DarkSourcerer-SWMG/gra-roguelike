using UnityEngine;

// Turns the boss sphere (the "Body" bone) so its eye looks at a target. Runs after the Animator,
// on top of whatever pose the current clip gives. It is a separate component from Boss so it keeps
// running after Enemy.Die() disables Boss, and can ease the sphere back to the animated pose.
[DefaultExecutionOrder(100)]
public class BossAim : MonoBehaviour
{
    [SerializeField] Transform body;
    [SerializeField] Transform muzzle;
    [Tooltip("How fast the aim blends in/out when tracking starts or stops (per second).")]
    [SerializeField] float blendSpeed = 1.5f;

    public bool Tracking { get; set; }
    public Vector3 TargetPoint { get; set; }
    public float TurnSpeed { get; set; } = 60f;   // degrees per second

    // Where the laser starts and which way the eye is looking (after aiming)
    public Vector3 MuzzlePosition => muzzle.position;
    public Vector3 Forward => (muzzle.position - body.position).normalized;

    Vector3 aimDirection;
    float weight;

    private void LateUpdate()
    {
        if (!body || !muzzle) return;

        // Eye direction in the pose the Animator just applied
        Vector3 animated = (muzzle.position - body.position).normalized;
        if (aimDirection == Vector3.zero) aimDirection = animated;

        if (Tracking)
        {
            Vector3 wanted = (TargetPoint - body.position).normalized;
            aimDirection = Vector3.RotateTowards(aimDirection, wanted, TurnSpeed * Mathf.Deg2Rad * Time.deltaTime, 0f);
        }

        weight = Mathf.MoveTowards(weight, Tracking ? 1f : 0f, blendSpeed * Time.deltaTime);
        if (weight <= 0f)
        {
            aimDirection = animated;
            return;
        }

        // The sphere turns about its own centre, so it stays seated in the collar on the cable
        Quaternion turn = Quaternion.FromToRotation(animated, aimDirection);
        body.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * body.rotation;
    }
}
