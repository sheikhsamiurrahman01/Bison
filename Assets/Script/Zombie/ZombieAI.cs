using UnityEngine;
using UnityEngine.AI;

public class ZombieAI : MonoBehaviour
{
    public Transform target;
    public float stoppingDistance = 2f;
    public float separationRadius = 2f;
    public float separationForce = 3f;

    private NavMeshAgent agent;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.stoppingDistance = stoppingDistance;
    }

    void Update()
    {
        if (target == null || agent == null) return;

        Vector3 finalTarget = target.position;

        Collider[] zombies = Physics.OverlapSphere(transform.position, separationRadius);
        foreach (Collider zombie in zombies)
        {
            if (zombie.gameObject == gameObject) continue;

            Vector3 away = transform.position - zombie.transform.position;
            float distance = away.magnitude;
            if (distance < separationRadius && distance > 0)
            {
                float strength = (1 - distance / separationRadius) * separationForce;
                finalTarget += away.normalized * strength;
            }
        }

        agent.SetDestination(finalTarget);
    }
}