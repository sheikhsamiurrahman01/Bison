using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class AIManager : MonoBehaviour
{
    public GameObject playerPrefab;
    public Transform spawnPoint;
    public Formation formation;
    public Transform target;

    private float xtyle;

    private List<(Transform box, GameObject[] points)> sortedBoxes;

    private void Start()
    {
        if (formation == null || playerPrefab == null || spawnPoint == null)
        {
            Debug.LogWarning("AIManager: Missing references!");
            return;
        }

        formation.GeneratePoints();

        var allBoxes = new List<(Transform box, GameObject[] points)>();

        for (int i = 0; i < formation.boxes.Length; i++)
        {
            if (formation.boxes[i] == null) continue;

            var points = formation.GetPointsForBox(i);

            if (points != null)
                allBoxes.Add((formation.boxes[i], points));
        }

        sortedBoxes = allBoxes
            .OrderBy(b => Vector3.Distance(spawnPoint.position, b.box.position))
            .ToList();
    }


    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            SpawnZombie();
        }
    }


    public GameObject SpawnZombie()
    {
        foreach (var box in sortedBoxes)
        {
            foreach (var point in box.points)
            {
                PointMarker marker = point.GetComponent<PointMarker>();

                if (marker != null && !marker.occupied)
                {
                    GameObject player = Instantiate(
                        playerPrefab,
                        spawnPoint.position,
                        Quaternion.identity
                    );


                    ZombieLocomotion locomotion = player.GetComponent<ZombieLocomotion>();

                    if (locomotion != null)
                    {
                        locomotion.SetDestination(point.transform, target);

                        locomotion.animStyle = xtyle;

                        xtyle++;

                        if (xtyle > 2)
                            xtyle = 0;
                    }



                    Debug.Log("Zombie Spawned");

                    return player; // spawn one zombie per T press
                }
            }
        }
        return null; // No available spawn point
        Debug.Log("No available spawn point!");
    }
}