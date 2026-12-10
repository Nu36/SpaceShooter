using System.Collections.Generic;
using UnityEngine;

public class EnemyBullet : MonoBehaviour
{
    public static readonly List<EnemyBullet> All = new List<EnemyBullet>();

    Vector3 velocity;

    public static void Spawn(Vector3 pos, Vector2 dir, float speed)
    {
        var go = new GameObject("EnemyBullet");
        go.transform.position = pos;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Art.Orb;
        sr.sortingOrder = 6;

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.2f;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        var b = go.AddComponent<EnemyBullet>();
        b.velocity = (Vector3)(dir.normalized * speed);
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Update()
    {
        transform.position += velocity * Time.deltaTime;

        var r = GameManager.ScreenRect();
        r.xMin -= 2f; r.xMax += 2f; r.yMin -= 2f; r.yMax += 2f;
        if (!r.Contains(transform.position)) Destroy(gameObject);
    }
}
