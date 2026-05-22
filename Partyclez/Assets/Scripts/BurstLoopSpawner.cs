using UnityEngine;

//Looper for burst system effects
public class BurstLoopSpawner : MonoBehaviour
{
    [Header("Burst Prefab")]
    [SerializeField] GameObject burstPrefab;

    [Header("Loop")]
    [SerializeField] bool playOnStart = true;
    [SerializeField] float interval = 1.5f;
    [SerializeField] float destroyAfter = 3f;

    float timer;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (playOnStart)
        {
            SpawnBurst();
        }
    }

    // Update is called once per frame
    void Update()
    {
        timer += Time.deltaTime;

        if (timer >= interval)
        {
            timer = 0f;
            SpawnBurst();
        }
    }
    void SpawnBurst()
    {
        if (burstPrefab == null)
        {
            Debug.LogWarning("BurstLoopSpawner is missing a burst prefab.", this);
            return;
        }

        GameObject spawnedBurst = Instantiate(burstPrefab, transform.position, transform.rotation);

        Destroy(spawnedBurst, destroyAfter);
    }
}
