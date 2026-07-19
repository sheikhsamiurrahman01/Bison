using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class FormationManager : MonoBehaviour
{
    public Transform target;
    public float spacing = 2f;
    public int formationIndex = 0; // Set 0,1,2,3,etc for each zombie

    private NavMeshAgent agent;
    private Vector3 offset;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        float angle = formationIndex * 60f * Mathf.Deg2Rad;
        offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * spacing;
    }

    void Update()
    {
        if (target == null || agent == null) return;
        agent.SetDestination(target.position + offset);
    }
}

