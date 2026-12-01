using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

public class EnemyInstantiator : MonoBehaviour
{
    [SerializeField] GameObject enemyPreFab;
    [SerializeField] Transform topLeft;
    [SerializeField] Transform bottomRight;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        StartCoroutine(InstantiateCoroutine());
    }

    IEnumerator InstantiateCoroutine() {
        while (true)
        {
            yield return new WaitForSeconds(3f);
            float randx = Random.Range(topLeft.position.x, bottomRight.position.x);
            float randy = Random.Range(topLeft.position.y, bottomRight.position.y);

            Vector3 Instatiationposition = new Vector3(randx, randy, 0f);

            Instantiate(enemyPreFab, Instatiationposition, Quaternion.identity);
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
