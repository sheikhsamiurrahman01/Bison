using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static RootMotion.Demos.CharacterThirdPerson;

public class AIManager : MonoBehaviour
{
    public GameObject playerPrefab;
    public Transform spawnPoint;
    public Formation formation;
    public int maxPlayerCount = 14;   // সর্বোচ্চ spawn সংখ্যা
    public Transform target;

    private int spawned = 0;
    private float xtyle;
    private void Start()
    {
        StartCoroutine(SpawnPlayersRoutine());
    }

    IEnumerator SpawnPlayersRoutine()
    {
        if (formation == null || playerPrefab == null || spawnPoint == null)
        {
            Debug.LogWarning("AIManager: Missing references!");
            yield break;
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

        var sortedBoxes = allBoxes.OrderBy(b => Vector3.Distance(spawnPoint.position, b.box.position)).ToList();

        // Loop until maxPlayerCount reached
        foreach (var box in sortedBoxes)
        {
            foreach (var point in box.points)
            {
                if (spawned >= maxPlayerCount) yield break;

                PointMarker marker = point.GetComponent<PointMarker>();
                if (marker != null && !marker.occupied)
                {
                    GameObject player = Instantiate(playerPrefab, spawnPoint.position, Quaternion.identity);
                    ZombieLocomotion locomotion = player.GetComponent<ZombieLocomotion>();
                    if (locomotion != null)
                    {
                        locomotion.SetDestination(point.transform, target);

                        locomotion.animStyle = xtyle;
                        xtyle++;
                        if (xtyle > 2) xtyle = 0;
                    }

                    marker.occupied = true;
                    spawned++;

                    // 👉 Random delay between 0.5–1.2 seconds before next spawn
                    yield return new WaitForSeconds(Random.Range(0.5f, 1.2f));
                }
            }
        }
    }
}
