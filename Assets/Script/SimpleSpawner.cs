using System.Collections.Generic;
using UnityEngine;

public class SimpleSpawner : MonoBehaviour
{
    public GameObject zombiePrefab;
    public List<Transform> spawnPoints;

    public int poolSize = 50;

    public int startZombieCount = 10;
    public int increasePerWave = 10;

    private List<GameObject> pool = new List<GameObject>();
    private List<GameObject> aliveZombies = new List<GameObject>();

    private int currentWave = 1;
    private int waveTarget;

    private bool endlessMode = false;

    [SerializeField] private AIManager aiManager;
    void Start()
    {
        CreatePool();

        waveTarget = startZombieCount;

        SpawnWave();
    }


    void Update()
    {
        CheckDead();
    }


    void CreatePool()
    {
        for (int i = 0; i < poolSize; i++)
        {
            GameObject obj = Instantiate(zombiePrefab);

            obj.SetActive(false);

            pool.Add(obj);
        }
    }


    void SpawnWave()
    {
        int spawnAmount = Mathf.Min(waveTarget, poolSize);

        for (int i = 0; i < spawnAmount; i++)
        {
            SpawnZombie();
        }

        Debug.Log("Wave " + currentWave);
    }


    void SpawnZombie()
    {
        foreach (GameObject zombie in pool)
        {
            if (!zombie.activeSelf)
            {
                Transform point =
                spawnPoints[Random.Range(0, spawnPoints.Count)];


                zombie.transform.position = point.position;
                zombie.transform.rotation = point.rotation;


                Health hp = zombie.GetComponent<Health>();

                hp.currentHealth = 100;


                zombie.SetActive(true);

                aliveZombies.Add(zombie);

                return;
            }
        }
    }


    void CheckDead()
    {
        for (int i = aliveZombies.Count - 1; i >= 0; i--)
        {
            GameObject zombie = aliveZombies[i];


            Health hp = zombie.GetComponent<Health>();


            if (hp.currentHealth <= 0)
            {
                ReturnZombie(zombie);

                aliveZombies.RemoveAt(i);


                // AFTER POOL LIMIT
                if (endlessMode)
                {
                    SpawnZombie();
                }
            }
        }


        // All zombies killed
        if (aliveZombies.Count == 0)
        {
            NextWave();
        }
    }


    void ReturnZombie(GameObject zombie)
    {
        zombie.SetActive(false);
    }


    void NextWave()
    {
        currentWave++;

        waveTarget += increasePerWave;


        // reached pool limit
        if (waveTarget > poolSize)
        {
            endlessMode = true;
        }


        SpawnWave();
    }
}