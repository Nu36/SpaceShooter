using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EnemyKind { Grunt, ZigZag, Shooter, Boss }

public class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> All = new List<Enemy>();
    public static Enemy Boss { get; private set; }

    [SerializeField] private float speed = -10f;
    [SerializeField] private float lifeTime = 10f;

    [Header("Extras")]
    [SerializeField] private EnemyKind kind = EnemyKind.Grunt;
    [SerializeField] private int health = 1;
    [SerializeField] private int scoreValue = 100;

    public int Health { get { return health; } }
    public int MaxHealth { get; private set; } = 1;
    public bool IsBoss { get { return kind == EnemyKind.Boss; } }

    SpriteRenderer[] renderers;
    Color[] baseColors;
    float spawnX, age, fireTimer, radialTimer;
    float sway, yBase;
    bool dead, hovering;
    Coroutine flashCo;

    void Awake()
    {
        MaxHealth = health;
        renderers = GetComponentsInChildren<SpriteRenderer>();
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i].color;
    }

    void OnEnable() { All.Add(this); }

    void OnDisable()
    {
        All.Remove(this);
        if (Boss == this) Boss = null;
    }

    public void Configure(EnemyKind k, int wave, int bossIndex = 0)
    {
        kind = k;
        spawnX = transform.position.x;
        fireTimer = Random.Range(0.8f, 1.6f);
        radialTimer = 2f;
        Color tint = Color.white;

        switch (k)
        {
            case EnemyKind.Grunt:
                speed = -Mathf.Min(3.5f + 0.2f * wave, 7f);
                health = 1 + (wave >= 8 ? 1 : 0);
                scoreValue = 100;
                lifeTime = 30f;
                break;
            case EnemyKind.ZigZag:
                speed = -2.6f;
                health = 2;
                scoreValue = 200;
                lifeTime = 30f;
                tint = new Color(0.75f, 0.55f, 1f);
                break;
            case EnemyKind.Shooter:
                speed = -3f;
                health = 3;
                scoreValue = 300;
                lifeTime = 45f;
                tint = new Color(1f, 0.5f, 0.5f);
                break;
            case EnemyKind.Boss:
                speed = -2f;
                health = 35 + 12 * bossIndex;
                scoreValue = 5000;
                lifeTime = 9999f;
                tint = new Color(1f, 0.7f, 0.3f);
                transform.localScale = transform.localScale * 3f;
                Boss = this;
                break;
        }

        MaxHealth = health;
        for (int i = 0; i < renderers.Length; i++)
        {
            baseColors[i] = renderers[i].color * tint;
            renderers[i].color = baseColors[i];
        }
    }

    void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        Rect rect = GameManager.ScreenRect();
        Vector3 p = transform.position;
        bool playerAlive = TwinBee.Instance != null && TwinBee.Instance.IsAlive;

        switch (kind)
        {
            case EnemyKind.Grunt:
                p.y += speed * dt;
                break;

            case EnemyKind.ZigZag:
                p.y += speed * dt;
                p.x = Mathf.Clamp(spawnX + Mathf.Sin(age * 2.2f) * 3f, rect.xMin + 0.6f, rect.xMax - 0.6f);
                break;

            case EnemyKind.Shooter:
                {
                    float hoverY = rect.yMax - 2.3f;
                    if (!hovering)
                    {
                        p.y += speed * dt;
                        if (p.y <= hoverY)
                        {
                            hovering = true;
                            yBase = p.y;
                        }
                    }
                    else
                    {
                        sway += dt;
                        if (sway > 12f) yBase += speed * 2f * dt;
                        p.x = Mathf.Clamp(spawnX + Mathf.Sin(sway * 1.1f) * 4f, rect.xMin + 0.8f, rect.xMax - 0.8f);
                        p.y = yBase + Mathf.Sin(sway * 2f) * 0.25f;
                    }

                    fireTimer -= dt;
                    if (fireTimer <= 0f && p.y < rect.yMax - 0.5f && playerAlive)
                    {
                        fireTimer = 1.7f;
                        FireAimed(p, 1, 0f, 5.5f);
                    }
                    break;
                }

            case EnemyKind.Boss:
                {
                    float topY = rect.yMax - 2.6f;
                    if (p.y > topY)
                    {
                        p.y += speed * dt;
                    }
                    else
                    {
                        bool phase2 = health < MaxHealth / 2;
                        float amp = rect.width / 2f - 2.5f;
                        p.y = topY;
                        sway += dt * (phase2 ? 0.9f : 0.6f);
                        p.x = rect.center.x + Mathf.Sin(sway) * amp;

                        fireTimer -= dt;
                        if (fireTimer <= 0f && playerAlive)
                        {
                            fireTimer = phase2 ? 0.9f : 1.3f;
                            FireAimed(p, 3, 14f, 6f);
                        }
                        radialTimer -= dt;
                        if (radialTimer <= 0f && playerAlive)
                        {
                            radialTimer = phase2 ? 2.4f : 3.6f;
                            FireRadial(p, phase2 ? 18 : 12, 4.2f);
                        }
                    }
                    break;
                }
        }

        transform.position = p;

        if (kind != EnemyKind.Boss && p.y < rect.yMin - 1.5f) Destroy(gameObject);
    }


    void FireAimed(Vector3 from, int count, float spreadDeg, float bulletSpeed)
    {
        Vector2 dir = (TwinBee.Instance.transform.position - from).normalized;
        for (int i = 0; i < count; i++)
        {
            float angle = (i - (count - 1) / 2f) * spreadDeg;
            EnemyBullet.Spawn(from, Rotate(dir, angle), bulletSpeed);
        }
        AudioManager.Play(Sfx.EnemyShoot, 0.5f, Random.Range(0.9f, 1.1f));
    }

    void FireRadial(Vector3 from, int count, float bulletSpeed)
    {
        float offset = Random.Range(0f, 360f);
        for (int i = 0; i < count; i++)
            EnemyBullet.Spawn(from, Rotate(Vector2.down, offset + i * 360f / count), bulletSpeed);
        AudioManager.Play(Sfx.EnemyShoot, 0.7f, 0.7f);
    }

    static Vector2 Rotate(Vector2 v, float degrees)
    {
        float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }

    public void TakeDamage(int amount)
    {
        if (dead) return;
        health -= amount;
        if (health <= 0)
        {
            Die();
            return;
        }
        AudioManager.Play(Sfx.EnemyHit, 0.6f, Random.Range(0.9f, 1.2f));
        if (flashCo != null) StopCoroutine(flashCo);
        flashCo = StartCoroutine(HitFlash());
    }

    IEnumerator HitFlash()
    {
        for (int i = 0; i < renderers.Length; i++) renderers[i].color = Color.Lerp(baseColors[i], Color.white, 0.85f);
        yield return new WaitForSeconds(0.06f);
        for (int i = 0; i < renderers.Length; i++) renderers[i].color = baseColors[i];
    }

    void Die()
    {
        dead = true;
        Vector3 pos = transform.position;
        var gm = GameManager.Instance;
        if (gm != null) gm.AddScore(scoreValue);

        Color c = baseColors.Length > 0 ? baseColors[0] : Color.white;
        c.a = 1f;
        if (IsBoss)
        {
            Fx.Burst(pos, c, 140, 9f, 0.35f, 1.4f);
            Fx.Burst(pos, Color.white, 60, 5f, 0.25f, 1.0f);
            AudioManager.Play(Sfx.BigExplosion);
            if (gm != null)
            {
                gm.Shake(0.5f, 0.7f);
                if (gm.Ui != null) gm.Ui.Flash(new Color(1f, 1f, 1f, 0.6f), 0.4f);
                gm.ShowBanner("¡JEFE DERROTADO!", 2.5f);
            }
            if (TwinBee.Instance != null) TwinBee.Instance.AddBomb(1);
            PowerUp.Spawn(pos, PowerUpType.Life);
        }
        else
        {
            Fx.Burst(pos, c, 26, 5f, 0.2f, 0.7f);
            AudioManager.Play(Sfx.Explosion, 0.8f, Random.Range(0.9f, 1.15f));
            float dropChance = kind == EnemyKind.Shooter ? 0.25f : kind == EnemyKind.ZigZag ? 0.15f : 0.08f;
            if (Random.value < dropChance) PowerUp.Spawn(pos, PowerUp.RandomType());
        }

        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        var shot = other.GetComponentInParent<Shot>();
        if (shot == null) return;
        shot.Consume();
        TakeDamage(shot.Damage);
    }
}