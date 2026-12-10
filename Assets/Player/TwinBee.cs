using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class TwinBee : MonoBehaviour
{
    public static TwinBee Instance { get; private set; }

    [Header("PreFabs")]
    [SerializeField] GameObject shotPreFab;
    [SerializeField] Transform shotPosition;

    [Header("InputActions")]
    [SerializeField] InputActionReference move;
    [Space()]
    [SerializeField] InputActionReference shot;
    [SerializeField] InputActionReference bomb;

    [Header("Extras")]
    [SerializeField] int maxLives = 3;
    [SerializeField] int startBombs = 2;
    [SerializeField] float moveSpeed = 10f;
    [SerializeField] float fireCooldown = 0.18f;
    [SerializeField] float invulnerableTime = 1.5f;

    public const int MaxHearts = 5;
    public const int MaxBombs = 5;

    public int Lives { get; private set; }
    public int Bombs { get; private set; }
    public bool HasShield { get; private set; }
    public float TripleTime { get; private set; }
    public float SpeedTime { get; private set; }
    public bool IsAlive { get { return !dead; } }

    SpriteRenderer sr;
    Collider2D hitbox;
    GameObject shieldGO;
    ParticleSystem thruster;
    float nextShot, invulnerable;
    bool dead;

    private void Awake()
    {
        Instance = this;
        Lives = maxLives;
        Bombs = startBombs;

        sr = GetComponent<SpriteRenderer>();

        hitbox = GetComponent<Collider2D>();
        if (hitbox == null)
        {
            var c = gameObject.AddComponent<CircleCollider2D>();
            c.isTrigger = true;
            float scale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
            c.radius = Mathf.Min(sr.bounds.extents.x, sr.bounds.extents.y) * 0.6f / scale;
            hitbox = c;
        }
        if (GetComponent<Rigidbody2D>() == null)
        {
            var rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        BuildVisuals();
    }

    void BuildVisuals()
    {
        shieldGO = new GameObject("Shield");
        shieldGO.transform.SetParent(transform, false);
        var ssr = shieldGO.AddComponent<SpriteRenderer>();
        ssr.sprite = Art.Ring;
        ssr.color = new Color(0.3f, 0.9f, 1f, 0.9f);
        ssr.sortingOrder = sr.sortingOrder + 1;
        float s = Mathf.Max(sr.bounds.size.x, sr.bounds.size.y) * 1.5f;
        shieldGO.transform.localScale = Vector3.one * (s / Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x)));
        shieldGO.SetActive(false);

        float down = sr.bounds.extents.y / Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.y));
        thruster = Fx.Thruster(transform, new Vector3(0f, -down * 0.9f, 0f));
    }

    private void OnEnable()
    {
        move.action.Enable();
        shot.action.Enable();
        bomb.action.Enable();

        move.action.started += OnMove;
        move.action.performed += OnMove;
        move.action.canceled += OnMove;

        shot.action.started += OnShot;
        bomb.action.started += OnBomb;
    }

    void Start()
    {

    }

    void Update()
    {
        if (!GameManager.IsPlaying || dead)
        {
            mustShot = false;
            mustBomb = false;
            return;
        }

        float dt = Time.deltaTime;
        if (TripleTime > 0f) TripleTime -= dt;
        if (SpeedTime > 0f) SpeedTime -= dt;

        if (invulnerable > 0f)
        {
            invulnerable -= dt;
            Color c = sr.color;
            c.a = ((int)(Time.time * 20f) % 2 == 0) ? 0.3f : 1f;
            sr.color = c;
            if (invulnerable <= 0f)
            {
                c.a = 1f;
                sr.color = c;
            }
        }
        if (shieldGO.activeSelf)
        {
            float pulse = 1f + Mathf.Sin(Time.time * 8f) * 0.04f;
            shieldGO.GetComponent<SpriteRenderer>().color = new Color(0.3f, 0.9f, 1f, 0.7f * pulse);
        }

        bool wantShot = mustShot || shot.action.IsPressed();
        mustShot = false;
        if (wantShot && Time.time >= nextShot)
        {
            nextShot = Time.time + fireCooldown;
            Fire();
        }

        if (mustBomb)
        {
            mustBomb = false;
            UseBomb();
        }
    }

    void Fire()
    {
        Vector3 pos = shotPosition.position;
        if (TripleTime > 0f)
        {
            Instantiate(shotPreFab, pos, Quaternion.Euler(0f, 0f, -14f));
            Instantiate(shotPreFab, pos, Quaternion.identity);
            Instantiate(shotPreFab, pos, Quaternion.Euler(0f, 0f, 14f));
        }
        else
        {
            Instantiate(shotPreFab, pos, Quaternion.identity);
        }
        AudioManager.Play(Sfx.Shoot, 0.6f, UnityEngine.Random.Range(0.95f, 1.08f));
    }

    private void FixedUpdate()
    {
        if (!GameManager.IsPlaying || dead) return;

        float speed = moveSpeed * (SpeedTime > 0f ? 1.5f : 1f);
        Vector3 p = transform.position + (Vector3)(rawMovement * speed) * Time.deltaTime;

        Rect r = GameManager.ScreenRect();
        p.x = Mathf.Clamp(p.x, r.xMin + 0.6f, r.xMax - 0.6f);
        p.y = Mathf.Clamp(p.y, r.yMin + 0.6f, r.yMax - 0.6f);
        transform.position = p;
    }

    private void OnDisable()
    {
        move.action.Disable();
        shot.action.Disable();
        bomb.action.Disable();

        move.action.started -= OnMove;
        move.action.performed -= OnMove;
        move.action.canceled -= OnMove;

        shot.action.started -= OnShot;
        bomb.action.started -= OnBomb;
    }

    Vector2 rawMovement;

    private void OnMove(InputAction.CallbackContext ctx)
    {
        rawMovement = ctx.ReadValue<Vector2>();
    }

    bool mustShot;
    private void OnShot(InputAction.CallbackContext context)
    {
        mustShot = true;
    }

    bool mustBomb;
    private void OnBomb(InputAction.CallbackContext context)
    {
        mustBomb = true;
    }

    public void AddBomb(int n)
    {
        Bombs = Mathf.Min(Bombs + n, MaxBombs);
    }

    void UseBomb()
    {
        if (Bombs <= 0) return;
        Bombs--;

        foreach (var e in new List<Enemy>(Enemy.All))
            if (e != null) e.TakeDamage(e.IsBoss ? 15 : 999);
        foreach (var b in new List<EnemyBullet>(EnemyBullet.All))
            if (b != null) Destroy(b.gameObject);

        Fx.Burst(transform.position, new Color(0.5f, 0.9f, 1f), 90, 16f, 0.3f, 0.9f);
        AudioManager.Play(Sfx.Bomb);
        var gm = GameManager.Instance;
        if (gm != null)
        {
            gm.Shake(0.35f, 0.4f);
            if (gm.Ui != null) gm.Ui.Flash(new Color(1f, 1f, 1f, 0.55f), 0.35f);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (dead) return;

        var pu = other.GetComponentInParent<PowerUp>();
        if (pu != null)
        {
            Collect(pu);
            return;
        }

        if (invulnerable > 0f) return;

        var bullet = other.GetComponentInParent<EnemyBullet>();
        if (bullet != null)
        {
            Destroy(bullet.gameObject);
            TakeHit();
            return;
        }

        var enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            enemy.TakeDamage(enemy.IsBoss ? 2 : 999); 
            TakeHit();
        }
    }

    void TakeHit()
    {
        var gm = GameManager.Instance;
        if (gm != null) gm.ResetCombo();

        if (HasShield)
        {
            HasShield = false;
            shieldGO.SetActive(false);
            invulnerable = 0.7f;
            Fx.Burst(transform.position, new Color(0.3f, 0.9f, 1f), 30, 6f, 0.2f, 0.5f);
            AudioManager.Play(Sfx.PlayerHit, 0.6f, 1.6f);
            if (gm != null) gm.Shake(0.15f, 0.2f);
            return;
        }

        Lives--;
        TripleTime = 0f; 
        AudioManager.Play(Sfx.PlayerHit);
        if (gm != null)
        {
            gm.Shake(0.3f, 0.3f);
            if (gm.Ui != null) gm.Ui.Flash(new Color(1f, 0.1f, 0.1f, 0.4f), 0.3f);
        }

        if (Lives <= 0)
        {
            Die();
            return;
        }
        invulnerable = invulnerableTime;
    }

    void Die()
    {
        dead = true;
        sr.enabled = false;
        hitbox.enabled = false;
        shieldGO.SetActive(false);
        if (thruster != null) thruster.Stop();
        Fx.Burst(transform.position, new Color(1f, 0.6f, 0.2f), 80, 8f, 0.3f, 1.2f);
        Fx.Burst(transform.position, Color.white, 30, 4f, 0.2f, 0.8f);
        AudioManager.Play(Sfx.BigExplosion);
        if (GameManager.Instance != null)
        {
            GameManager.Instance.Shake(0.5f, 0.6f);
            GameManager.Instance.GameOver();
        }
    }

    void Collect(PowerUp pu)
    {
        switch (pu.Type)
        {
            case PowerUpType.Triple: TripleTime = 10f; break;
            case PowerUpType.Speed: SpeedTime = 8f; break;
            case PowerUpType.Shield:
                HasShield = true;
                shieldGO.SetActive(true);
                break;
            case PowerUpType.Life:
                if (Lives < MaxHearts) Lives++;
                else if (GameManager.Instance != null) GameManager.Instance.AddScore(500);
                break;
        }
        Fx.Burst(pu.transform.position, Color.white, 16, 4f, 0.15f, 0.5f);
        AudioManager.Play(Sfx.PowerUp);
        Destroy(pu.gameObject);
    }
}
