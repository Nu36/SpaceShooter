using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum GameState { Menu, Playing, Paused, GameOver }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public static GameState State { get; private set; } = GameState.Menu;
    public static bool IsPlaying { get { return State == GameState.Playing; } }

    static bool skipMenu;

    public int Score { get; private set; }
    public int HighScore { get; private set; }
    public bool NewRecord { get; private set; }
    public int Wave { get; private set; }
    public int Combo { get; private set; }
    public int Multiplier { get { return 1 + Mathf.Min(Combo / 4, 4); } }
    public float Volume { get; private set; } = 1f;
    public float GameOverAt { get; private set; }
    public string BannerText { get; private set; } = "";
    public float BannerUntil { get; private set; }
    public UIManager Ui { get; private set; }

    float comboTimer;
    Transform starfield;
    Coroutine shakeCo;
    Vector3 camOrigin;
    bool restarting;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        new GameObject("GameManager").AddComponent<GameManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        HighScore = PlayerPrefs.GetInt("SpaceShooter_HighScore", 0);
        Volume = PlayerPrefs.GetFloat("SpaceShooter_Volume", 1f);
        ApplyVolume();

        gameObject.AddComponent<AudioManager>();
        Ui = gameObject.AddComponent<UIManager>();

        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy()
    {
        if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Score = 0;
        Wave = 0;
        Combo = 0;
        NewRecord = false;
        BannerText = "";
        restarting = false;

        State = skipMenu ? GameState.Playing : GameState.Menu;
        skipMenu = false;
        Time.timeScale = IsPlaying ? 1f : 0f;
        AudioManager.SetMusicLevel(0.4f);

        var cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.02f, 0.09f);
        }

        if (starfield == null) starfield = Fx.CreateStarfield(transform);
        var r = ScreenRect();
        starfield.position = new Vector3(r.center.x, r.yMax + 0.5f, 0f);

        if (Ui != null) Ui.FadeIn();
    }

    void Update()
    {
        var kb = Keyboard.current;
        var gp = Gamepad.current;
        bool pausePressed = (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame))
                         || (gp != null && gp.startButton.wasPressedThisFrame);
        if (pausePressed) TogglePause();

        if (comboTimer > 0f)
        {
            comboTimer -= Time.deltaTime;
            if (comboTimer <= 0f) Combo = 0;
        }
    }

    public static Rect ScreenRect()
    {
        var cam = Camera.main;
        if (cam == null) return new Rect(-8.9f, -5f, 17.8f, 10f);
        float h = cam.orthographicSize * 2f, w = h * cam.aspect;
        Vector3 c = cam.transform.position;
        return new Rect(c.x - w / 2f, c.y - h / 2f, w, h);
    }


    public void StartGame()
    {
        if (State != GameState.Menu) return;
        State = GameState.Playing;
        Time.timeScale = 1f;
        AudioManager.Play(Sfx.Click);
    }

    public void TogglePause()
    {
        if (State == GameState.Playing)
        {
            State = GameState.Paused;
            Time.timeScale = 0f;
            AudioManager.SetMusicLevel(0.15f);
        }
        else if (State == GameState.Paused)
        {
            State = GameState.Playing;
            Time.timeScale = 1f;
            AudioManager.SetMusicLevel(0.4f);
        }
    }

    public void GameOver()
    {
        if (State != GameState.Playing) return;
        State = GameState.GameOver;
        GameOverAt = Time.unscaledTime;
        Time.timeScale = 0.35f;
        PlayerPrefs.SetInt("SpaceShooter_HighScore", HighScore);
        PlayerPrefs.Save();
        AudioManager.SetMusicLevel(0.15f);
        AudioManager.Play(Sfx.GameOver);
    }

    public void Restart(bool toMenu)
    {
        if (restarting) return;
        restarting = true;
        AudioManager.Play(Sfx.Click);
        StartCoroutine(RestartCo(toMenu));
    }

    IEnumerator RestartCo(bool toMenu)
    {
        if (Ui != null) Ui.FadeOut(0.35f);
        yield return new WaitForSecondsRealtime(0.4f);
        skipMenu = !toMenu;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    void ApplyVolume()
    {
        AudioListener.volume = Volume * Volume;
    }

    public void CycleVolume()
    {
        Volume = Volume > 0.9f ? 0.66f : Volume > 0.6f ? 0.33f : Volume > 0.3f ? 0f : 1f;
        ApplyVolume();
        PlayerPrefs.SetFloat("SpaceShooter_Volume", Volume);
        AudioManager.Play(Sfx.Click);
    }

    public void AddScore(int points)
    {
        Combo++;
        comboTimer = 3f;
        Score += points * Multiplier;
        if (Score > HighScore)
        {
            HighScore = Score;
            NewRecord = true;
        }
    }

    public void ResetCombo()
    {
        Combo = 0;
        comboTimer = 0f;
    }

    public void SetWave(int wave, string banner)
    {
        Wave = wave;
        ShowBanner(banner, 2.2f);
    }

    public void ShowBanner(string text, float seconds)
    {
        BannerText = text;
        BannerUntil = Time.time + seconds;
    }

    public void Shake(float magnitude, float duration)
    {
        var cam = Camera.main;
        if (cam == null) return;
        if (shakeCo != null)
        {
            StopCoroutine(shakeCo);
            cam.transform.position = camOrigin;
        }
        camOrigin = cam.transform.position;
        shakeCo = StartCoroutine(ShakeCo(cam, magnitude, duration));
    }

    IEnumerator ShakeCo(Camera cam, float magnitude, float duration)
    {
        float t = 0f;
        while (t < duration && cam != null)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - t / duration;
            cam.transform.position = camOrigin + (Vector3)(Random.insideUnitCircle * magnitude * k);
            yield return null;
        }
        if (cam != null) cam.transform.position = camOrigin;
        shakeCo = null;
    }
}