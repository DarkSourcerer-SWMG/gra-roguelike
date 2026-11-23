using UnityEngine;

// Lives next to the Animator so it can receive the Animation Events on the slash clip.
public class MeleeAnimationEvents : MonoBehaviour
{
    [SerializeField] SlashTrail slashTrail;
    [SerializeField] ParticleSystem bladeSparks;
    Weapon weapon;

    private void Awake()
    {
        weapon = GetComponentInParent<Weapon>();
    }

    public void SlashStart()
    {
        slashTrail.StartTrail();
        bladeSparks.Play();
    }

    public void SlashContact()
    {
        weapon.ResolveMeleeHit();
    }

    public void SlashEnd()
    {
        slashTrail.StopTrail();
    }
}
