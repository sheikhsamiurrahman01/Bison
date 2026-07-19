using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

public class AdvancedLaserHitDetector : MonoBehaviour
{
    private Animator animator;
    public float health=100;
    public BoxCollider boxCollider;
    public NavMeshAgent agent;
    void Start()
    {
        animator = GetComponent<Animator>();
        SetupRagdoll();
    }


    public void PlayHitAnimation(Vector3 localHit,float damage)
    {
        if (animator == null) return;

        string animationName = "";
        health -= damage; // Decrease health by 10 on each hit
        if (health >= 0) return;
        // Raise the cutoff for legs from 0.5f to 0.65f
        if (localHit.y > 0.65f) // now only hits above 65% are "Up"
        {
            // Upper body / arms
            if (localHit.z >= 0)
            {
                animationName = localHit.x >= 0 ? "Zombie_Hit_RightArm" : "Zombie_Hit_LeftArm";
            }
            else
            {
                animationName = localHit.x >= 0 ? "Zombie_Hit_RightArm" : "Zombie_Hit_LeftArm";
            }
        }
        else
        {
            // Lower body / legs (covers more of the collider now)
            if (localHit.z >= 0)
            {
                animationName = localHit.x >= 0 ? "Zombie_Hit_RightLeg" : "Zombie_Hit_LeftLeg";
            }
            else
            {
                animationName = localHit.x >= 0 ? "Zombie_Hit_RightLeg" : "Zombie_Hit_LeftLeg";
            }
        }

        Debug.Log($"🎬 Playing animation: {animationName}");
        animator.Play(animationName);
        agent.speed = 0; // Disable NavMeshAgent to stop movement
        boxCollider.enabled = false;

        //  ActivateRagdoll();
        //   Destroy(this.gameObject);
    }
    void ActivateRagdoll()
    {
        animator.enabled = false;
        boxCollider.enabled = false;
        agent.speed = 0; // Disable NavMeshAgent to stop movement

        foreach (Rigidbody rb in GetComponentsInChildren<Rigidbody>())
        {
            rb.isKinematic = false;
        }

       
        Debug.Log("💀 Enemy ragdoll activated!");
    }
    private void SetupRagdoll()
    {
        foreach (Rigidbody rb in GetComponentsInChildren<Rigidbody>())
        {
            rb.isKinematic = false;
           
        }
    }
}
