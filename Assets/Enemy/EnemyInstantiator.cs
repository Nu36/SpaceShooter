using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

public class EnemyInstantiator : MonoBehaviour
{
    [SerializeField] GameObject enemyPreFab;
    [SerializeField] Transform topLeft;
    [SerializeField] Transform bottomRight;

    void Start()
    {
        StartCoroutine(WaveCoroutine());
    }

    IEnumerator WaitPlaying()
    {
        while (!GameManager.IsPlaying) yield return null;
    }

    IEnumerator WaveCoroutine()
    {
        yield return WaitPlaying();
        yield return new WaitForSeconds(0.8f);

        int wave = 0;
        while (true)
        {
            wave++;
            bool bossWave = wave % 5 == 0;
            if (GameManager.Instance != null)
                GameManager.Instance.SetWave(wave, bossWave ? "¡¡ JEFE !!" : "OLEADA " + wave);
            yield return new WaitForSeconds(2.2f);

            if (bossWave)
            {
                yield return WaitPlaying();
                Spawn(EnemyKind.Boss, GameManager.ScreenRect().center.x, wave, wave / 5 - 1);
                while (Enemy.Boss != null) yield return null;
            }
            else
            {
                int count = 5 + wave * 2;
                float interval = Mathf.Max(0.45f, 1.6f - wave * 0.08f);
                for (int i = 0; i < count; i++)
                {
                    yield return WaitPlaying();
                    Spawn(PickKind(wave), RandomX(), wave);
                    yield return new WaitForSeconds(interval);
                }

                float waited = 0f;
                while (Enemy.All.Count > 0 && waited < 15f)
                {
                    waited += Time.deltaTime;
                    yield return null;
                }
            }

            yield return new WaitForSeconds(1.5f);
        }
    }

    EnemyKind PickKind(int wave)
    {
        float r = Random.value;
        if (wave >= 3 && r < Mathf.Min(0.15f + 0.01f * wave, 0.3f)) return EnemyKind.Shooter;
        if (wave >= 2 && r < 0.5f) return EnemyKind.ZigZag;
        return EnemyKind.Grunt;
    }

    float RandomX()
    {
        Rect r = GameManager.ScreenRect();
        float a = topLeft != null ? topLeft.position.x : r.xMin + 1f;
        float b = bottomRight != null ? bottomRight.position.x : r.xMax - 1f;
        float min = Mathf.Max(Mathf.Min(a, b), r.xMin + 1f);
        float max = Mathf.Min(Mathf.Max(a, b), r.xMax - 1f);
        if (min > max) { min = r.xMin + 1f; max = r.xMax - 1f; }
        return Random.Range(min, max);
    }

    void Spawn(EnemyKind kind, float x, int wave, int bossIndex = 0)
    {
        Vector3 pos = new Vector3(x, GameManager.ScreenRect().yMax + 1.2f, 0f);
        GameObject go = Instantiate(enemyPreFab, pos, Quaternion.identity);
        go.GetComponent<Enemy>().Configure(kind, wave, bossIndex);
    }
}
