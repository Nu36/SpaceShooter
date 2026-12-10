using UnityEngine;

public enum PowerUpType { Triple, Shield, Speed, Life }

public class PowerUp : MonoBehaviour
{
    public PowerUpType Type { get; private set; }

    float t;

    public static PowerUp Spawn(Vector3 pos, PowerUpType type)
    {
        var go = new GameObject("PowerUp_" + type);
        go.transform.position = pos;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Art.PowerIcon(type);
        sr.sortingOrder = 8;

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.4f;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        var p = go.AddComponent<PowerUp>();
        p.Type = type;
        return p;
    }

    public static PowerUpType RandomType()
    {
        float r = Random.value;
        if (r < 0.35f) return PowerUpType.Triple;
        if (r < 0.60f) return PowerUpType.Shield;
        if (r < 0.88f) return PowerUpType.Speed;
        return PowerUpType.Life;
    }

    void Update()
    {
        t += Time.deltaTime;
        transform.position += Vector3.down * 1.8f * Time.deltaTime;
        float s = 1f + Mathf.Sin(t * 6f) * 0.1f;
        transform.localScale = new Vector3(s, s, 1f);

        if (transform.position.y < GameManager.ScreenRect().yMin - 1f) Destroy(gameObject);
    }
}
