
using System.Collections.Generic;
using UnityEngine;

public class CollectibleSpawner : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject coinPrefab;
    public GameObject heartPrefab;

    [Header("World Positions")]
    public float dayY = 2f;
    public float nightY = 0.75f;

    [Header("Spawn Interval")]
    public float minSpawnInterval = 2.5f;
    public float maxSpawnInterval = 3.5f;

    private Camera mainCamera;
    private float spawnTimer;
    private float nextSpawnTime;

    private List<GameObject> spawnedObjects =
        new List<GameObject>();

    void Start()
    {
        mainCamera = Camera.main;
        SetNextSpawnTime();
    }

    void Update()
    {
        SpawnTimer();
        MoveObjects();
        RemoveOffscreenObjects();
    }

    void SetNextSpawnTime()
    {
        nextSpawnTime = Random.Range(
            minSpawnInterval,
            maxSpawnInterval
        );
    }

    void SpawnTimer()
    {
        spawnTimer += Time.deltaTime;

        if (spawnTimer >= nextSpawnTime)
        {
            SpawnCollectible();

            spawnTimer = 0f;
            SetNextSpawnTime();
        }
    }

    void SpawnCollectible()
    {
        GameObject prefab = Random.value < 0.5f
            ? coinPrefab
            : heartPrefab;

        if (prefab == null)
            return;

        bool spawnAtNight = Random.value < 0.5f;

        float spawnY = spawnAtNight ? nightY : dayY;

        Quaternion rotation = spawnAtNight
            ? Quaternion.Euler(0f, 0f, 180f)
            : Quaternion.identity;

        float spawnX = mainCamera.ViewportToWorldPoint(
            new Vector3(1.05f, 0.5f, 10f)
        ).x;

        GameObject obj = Instantiate(
            prefab,
            new Vector3(spawnX, spawnY, 0f),
            rotation
        );

        spawnedObjects.Add(obj);
    }

    void MoveObjects()
    {
        float movement = EndlessBackground.CurrentSpeed *
                         Time.deltaTime;

        for (int i = spawnedObjects.Count - 1; i >= 0; i--)
        {
            GameObject obj = spawnedObjects[i];

            if (obj == null)
            {
                spawnedObjects.RemoveAt(i);
                continue;
            }

            obj.transform.position +=
                Vector3.left * movement;
        }
    }

    void RemoveOffscreenObjects()
    {
        float leftEdge = mainCamera.ViewportToWorldPoint(
            new Vector3(0f, 0.5f, 10f)
        ).x - 2f;

        for (int i = spawnedObjects.Count - 1; i >= 0; i--)
        {
            GameObject obj = spawnedObjects[i];

            if (obj == null)
            {
                spawnedObjects.RemoveAt(i);
                continue;
            }

            if (obj.transform.position.x < leftEdge)
            {
                Destroy(obj);
                spawnedObjects.RemoveAt(i);
            }
        }
    }
}
