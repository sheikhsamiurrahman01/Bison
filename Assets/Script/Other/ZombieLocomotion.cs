using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;

public class ZombieLocomotion : MonoBehaviour
{
    private NavMeshAgent agent;
    private Animator animator;   // 👉 Animator reference

    public Transform formationPoints;
    public Transform targets;

    public float attackRange = 4f;
    public float animStyle =0;
    bool isAttacking = false;



    float attackCooldown = 0f;
    float attackTimer = 0f;
    bool isAttackAnimating = false;
    bool attack = false;
    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();   // 👉 Animator component খুঁজে নাও

    }

    private void Update()
    {
        

        SetDestination(formationPoints, targets);

        // 👉 Animation logic: agent এর velocity থেকে speed বের করে Animator এ পাঠাও
        if (animator != null && agent != null)
        {
            float currentSpeed = agent.velocity.magnitude;
            animator.SetFloat("speed", currentSpeed);
            animator.SetFloat("style", animStyle); // 👉 animStyle parameter সেট করো
        }
        if(attack == true)
        {
            Attack();
        }
    }

    public void SetDestination(Transform formationPoint, Transform target)
    {
        targets = target;
        formationPoints = formationPoint;
        if (!agent.pathPending && agent.remainingDistance <= attackRange)
        {
            float distToTarget = Vector3.Distance(transform.position, target.position);
           
            if (distToTarget <= 1.5f && isAttacking == false)
            {
                // Target থেকে দূরে যাওয়ার দিক বের করো
                Vector3 dir = (transform.position - target.position).normalized;
                Vector3 newPos = transform.position + dir * 3f; // ছোট distance

                if (NavMesh.SamplePosition(newPos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                {
                    agent.SetDestination(hit.position);
                    Debug.Log("Too close to the target, moving away.");
                }
            }
            else
            {
                agent.SetDestination(targets.position);
            }
        }
        else
        {
            agent.SetDestination(formationPoints.position);
            attack = true;
        }
    }
  
    private void Attack()
    {
        attack = true;
        float distToTarget = Vector3.Distance(transform.position, targets.position);

        if (distToTarget <= 1.5f && !isAttackAnimating && attackCooldown <= 0f)
        {
            Debug.Log("Attack Started");
            isAttacking = true;
            RotateTowardsTarget();
            animator.Play("Attack");
            isAttackAnimating = true;
            attackTimer = 0.4f;
        }

        if (isAttackAnimating)
        {
            attackTimer -= Time.deltaTime;
            if (attackTimer <= 0f)
            {
                isAttacking = false;
                isAttackAnimating = false;
                Debug.Log("Attack Finished, Cooldown Started");
                attackCooldown = 1.2f;
            }
        }

        if (attackCooldown > 0f)
        {
            attackCooldown -= Time.deltaTime;
            attack = false;
        }
    }
    private void RotateTowardsTarget()
    {
        if (targets == null) return;

        Vector3 direction = (targets.position - transform.position).normalized;
        direction.y = 0;

        if (direction != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 5f * Time.deltaTime);
        }
    }
}
