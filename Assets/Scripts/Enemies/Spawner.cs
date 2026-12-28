using System.Collections;
using UnityEngine;

public class Spawner : MonoBehaviour
{
    [SerializeField] private GameObject _enemyToSpawnPrefab;
    [SerializeField] private float _spawnInterval = 15f; // seconds

    // Instead of spawning on time interval, this one will check for total number of type in scene and spawn to reach that cap
    [SerializeField] private bool _spawnTotalCount = false;
    [SerializeField] private int _spawnCount = 1;

    private bool _active = false;
    private void Start()
    {
        StartCoroutine(SpawnEnemy());
    }

    private void OnDestroy()
    {
    }

    private void Update()
    {
        if (!_active || !_spawnTotalCount)
        {
            return;
        }

        SpawnEnemyCount();
    }

    private void SpawnEnemyCount()
    {
        int currentCount = FindObjectsByType<Angler>().Length;
        while (currentCount < _spawnCount)
        {
            Instantiate(_enemyToSpawnPrefab, transform.position, transform.rotation);
            currentCount++;
        }
    }

    private IEnumerator SpawnEnemy() 
    {
        while (true)
        {
            GameObject obj = Instantiate(_enemyToSpawnPrefab, transform.position, transform.rotation);
            Enemy enemy = obj.GetComponent<Enemy>();
            if (enemy)
            {
                enemy.SpawnInit();
            }
            yield return new WaitForSeconds(_spawnInterval);
        }
    }

}
