using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    Font font;
    GameObject hud, menu, pause, gameOver;
    Text scoreTxt, hiTxt, waveTxt, comboTxt, powerTxt, bannerTxt, goScoreTxt, goRecordTxt, menuHiTxt;
    Text[] volumeLabels = new Text[2];
    Image fade, flash, bossBack, bossFill;
    readonly List<Image> hearts = new List<Image>();
    readonly List<Image> bombs = new List<Image>();
    Button menuFirst, pauseFirst, gameOverFirst;
    GameState shown = (GameState)(-1);
    bool gameOverShown;
    Coroutine fadeCo, flashCo;

    void Awake()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.transform.SetParent(transform, false);
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        var cgo = new GameObject("Canvas");
        cgo.transform.SetParent(transform, false);
        var canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = cgo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();

        BuildHud(cgo.transform);
        BuildMenu(cgo.transform);
        BuildPause(cgo.transform);
        BuildGameOver(cgo.transform);

        flash = MakeImage(cgo.transform, "Flash", Art.White, new Color(1, 1, 1, 0), Vector2.zero, Vector2.one);
        flash.raycastTarget = false;
        fade = MakeImage(cgo.transform, "Fade", Art.White, Color.black, Vector2.zero, Vector2.one);
        fade.raycastTarget = false;
    }

    RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    Image MakeImage(Transform parent, string name, Sprite sprite, Color color, Vector2 aMin, Vector2 aMax)
    {
        var rt = NewRect(name, parent);
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        return img;
    }

    Image MakeIcon(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    Text MakeText(Transform parent, string name, string text, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box, Color? color = null)
    {
        var rt = NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.alignment = align;
        t.text = text;
        t.color = color ?? Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var o = rt.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0, 0, 0, 0.9f);
        o.effectDistance = new Vector2(2f, -2f);
        return t;
    }

    Button MakeButton(Transform parent, string label, float y, UnityAction onClick, out Text labelText)
    {
        var rt = NewRect(label, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(560f, 84f);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = Art.White;
        img.color = Color.white;
        var b = rt.gameObject.AddComponent<Button>();
        var cb = b.colors;
        cb.normalColor = new Color(0.12f, 0.14f, 0.32f, 0.92f);
        cb.highlightedColor = new Color(0.85f, 0.55f, 0.15f, 1f);
        cb.selectedColor = new Color(0.85f, 0.55f, 0.15f, 1f);
        cb.pressedColor = new Color(0.6f, 0.35f, 0.05f, 1f);
        cb.colorMultiplier = 1f;
        b.colors = cb;
        b.targetGraphic = img;
        b.onClick.AddListener(onClick);
        labelText = MakeText(rt, "Label", label, 44, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 84f));
        return b;
    }

    GameObject MakePanel(Transform parent, string name, Color dim)
    {
        var img = MakeImage(parent, name, Art.White, dim, Vector2.zero, Vector2.one);
        return img.gameObject;
    }

    void BuildHud(Transform parent)
    {
        var hudRt = NewRect("HUD", parent);
        hudRt.anchorMin = Vector2.zero;    
        hudRt.anchorMax = Vector2.one; 
        hudRt.offsetMin = hudRt.offsetMax = Vector2.zero;
        hud = hudRt.gameObject;
        var h = hud.transform;
        var tl = new Vector2(0f, 1f);
        var tc = new Vector2(0.5f, 1f);
        var tr = new Vector2(1f, 1f);
        var bl = new Vector2(0f, 0f);

        scoreTxt = MakeText(h, "Score", "", 52, TextAnchor.UpperLeft, tl, new Vector2(30f, -20f), new Vector2(700f, 60f));
        hiTxt = MakeText(h, "HiScore", "", 30, TextAnchor.UpperLeft, tl, new Vector2(30f, -82f), new Vector2(700f, 40f), new Color(1f, 0.85f, 0.4f));
        comboTxt = MakeText(h, "Combo", "", 40, TextAnchor.UpperLeft, tl, new Vector2(30f, -125f), new Vector2(700f, 50f), new Color(0.5f, 1f, 0.6f));
        waveTxt = MakeText(h, "Wave", "", 44, TextAnchor.UpperCenter, tc, new Vector2(0f, -20f), new Vector2(600f, 56f));
        powerTxt = MakeText(h, "Power", "", 32, TextAnchor.LowerLeft, bl, new Vector2(30f, 30f), new Vector2(900f, 44f), new Color(0.6f, 0.95f, 1f));

        for (int i = 0; i < TwinBee.MaxHearts; i++)
            hearts.Add(MakeIcon(h, "Heart" + i, Art.Heart, tr, new Vector2(-40f - i * 62f, -40f), new Vector2(52f, 48f)));
        for (int i = 0; i < TwinBee.MaxBombs; i++)
            bombs.Add(MakeIcon(h, "Bomb" + i, Art.Bomb, tr, new Vector2(-40f - i * 52f, -100f), new Vector2(42f, 42f)));

        bossBack = MakeIcon(h, "BossBack", Art.White, tc, new Vector2(0f, -90f), new Vector2(700f, 26f));
        bossBack.color = new Color(0f, 0f, 0f, 0.7f);
        var fillRt = NewRect("BossFill", bossBack.transform);
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(4f, 4f);
        fillRt.offsetMax = new Vector2(-4f, -4f);
        bossFill = fillRt.gameObject.AddComponent<Image>();
        bossFill.sprite = Art.White;
        bossFill.type = Image.Type.Filled;
        bossFill.fillMethod = Image.FillMethod.Horizontal;
        bossFill.color = new Color(1f, 0.3f, 0.25f);
        bossFill.raycastTarget = false;
        bossBack.gameObject.SetActive(false);

        bannerTxt = MakeText(h, "Banner", "", 110, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(1400f, 160f), new Color(1f, 0.95f, 0.5f));
    }

    void BuildMenu(Transform parent)
    {
        menu = MakePanel(parent, "Menu", new Color(0.01f, 0.01f, 0.08f, 0.88f));
        var m = menu.transform;
        var c = new Vector2(0.5f, 0.5f);
        MakeText(m, "Title", "SPACE SHOOTER", 130, TextAnchor.MiddleCenter, c, new Vector2(0f, 300f), new Vector2(1500f, 180f), new Color(1f, 0.85f, 0.3f));
        menuHiTxt = MakeText(m, "Hi", "", 40, TextAnchor.MiddleCenter, c, new Vector2(0f, 190f), new Vector2(900f, 60f), new Color(0.6f, 0.95f, 1f));

        Text dummy;
        menuFirst = MakeButton(m, "JUGAR", 60f, () => { if (GameManager.Instance != null) GameManager.Instance.StartGame(); }, out dummy);
        MakeButton(m, "VOLUMEN", -50f, () => { if (GameManager.Instance != null) GameManager.Instance.CycleVolume(); }, out volumeLabels[0]);
#if !UNITY_WEBGL
        MakeButton(m, "SALIR", -160f, () => { if (GameManager.Instance != null) GameManager.Instance.Quit(); }, out dummy);
#endif
        MakeText(m, "Controls1", "WASD mover  ·  Clic izquierdo disparar  ·  Espacio bomba  ·  Esc pausa", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(1700f, 44f));
        MakeText(m, "Controls2", "Mando: stick izquierdo mover  ·  B disparar  ·  Y bomba  ·  Start pausa", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1700f, 44f), new Color(0.8f, 0.8f, 0.9f));
    }

    void BuildPause(Transform parent)
    {
        pause = MakePanel(parent, "Pause", new Color(0f, 0f, 0.05f, 0.75f));
        var p = pause.transform;
        var c = new Vector2(0.5f, 0.5f);
        MakeText(p, "Title", "PAUSA", 120, TextAnchor.MiddleCenter, c, new Vector2(0f, 250f), new Vector2(1000f, 160f));

        Text dummy;
        pauseFirst = MakeButton(p, "CONTINUAR", 80f, () => { if (GameManager.Instance != null) GameManager.Instance.TogglePause(); }, out dummy);
        MakeButton(p, "VOLUMEN", -30f, () => { if (GameManager.Instance != null) GameManager.Instance.CycleVolume(); }, out volumeLabels[1]);
        MakeButton(p, "MENÚ PRINCIPAL", -140f, () => { if (GameManager.Instance != null) GameManager.Instance.Restart(true); }, out dummy);
    }

    void BuildGameOver(Transform parent)
    {
        gameOver = MakePanel(parent, "GameOver", new Color(0.1f, 0f, 0.02f, 0.8f));
        var g = gameOver.transform;
        var c = new Vector2(0.5f, 0.5f);
        MakeText(g, "Title", "FIN DEL JUEGO", 120, TextAnchor.MiddleCenter, c, new Vector2(0f, 270f), new Vector2(1400f, 160f), new Color(1f, 0.4f, 0.35f));
        goScoreTxt = MakeText(g, "Score", "", 60, TextAnchor.MiddleCenter, c, new Vector2(0f, 150f), new Vector2(1000f, 80f));
        goRecordTxt = MakeText(g, "Record", "", 44, TextAnchor.MiddleCenter, c, new Vector2(0f, 85f), new Vector2(1000f, 60f), new Color(1f, 0.85f, 0.3f));

        Text dummy;
        gameOverFirst = MakeButton(g, "REINTENTAR", -30f, () => { if (GameManager.Instance != null) GameManager.Instance.Restart(false); }, out dummy);
        MakeButton(g, "MENÚ PRINCIPAL", -140f, () => { if (GameManager.Instance != null) GameManager.Instance.Restart(true); }, out dummy);
    }

    public void FadeIn()
    {
        if (fade == null) return;
        if (fadeCo != null) StopCoroutine(fadeCo);
        fadeCo = StartCoroutine(FadeTo(0f, 0.6f, 1f));
    }

    public void FadeOut(float duration)
    {
        if (fadeCo != null) StopCoroutine(fadeCo);
        fadeCo = StartCoroutine(FadeTo(1f, duration, -1f));
    }

    IEnumerator FadeTo(float target, float duration, float startAlpha)
    {
        float from = startAlpha >= 0f ? startAlpha : fade.color.a;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(fade, Mathf.Lerp(from, target, t / duration));
            yield return null;
        }
        SetAlpha(fade, target);
    }

    public void Flash(Color color, float duration)
    {
        if (flashCo != null) StopCoroutine(flashCo);
        flashCo = StartCoroutine(FlashCo(color, duration));
    }

    IEnumerator FlashCo(Color color, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            Color c = color;
            c.a = color.a * (1f - t / duration);
            flash.color = c;
            yield return null;
        }
        SetAlpha(flash, 0f);
    }

    static void SetAlpha(Image img, float a)
    {
        var c = img.color;
        c.a = a;
        img.color = c;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        var state = GameManager.State;
        if (state != shown)
        {
            shown = state;
            gameOverShown = false;
            hud.SetActive(state != GameState.Menu);
            menu.SetActive(state == GameState.Menu);
            pause.SetActive(state == GameState.Paused);
            gameOver.SetActive(false);
            if (state == GameState.Menu) Select(menuFirst);
            else if (state == GameState.Paused) Select(pauseFirst);
        }

        if (state == GameState.GameOver && !gameOverShown && Time.unscaledTime > gm.GameOverAt + 1.4f)
        {
            gameOverShown = true;
            gameOver.SetActive(true);
            goScoreTxt.text = "PUNTUACIÓN: " + gm.Score;
            goRecordTxt.text = gm.NewRecord ? "¡NUEVO RÉCORD!" : "RÉCORD: " + gm.HighScore;
            Select(gameOverFirst);
        }

        string vol = "VOLUMEN: " + Mathf.RoundToInt(gm.Volume * 100f) + "%";
        for (int i = 0; i < volumeLabels.Length; i++)
            if (volumeLabels[i] != null) volumeLabels[i].text = vol;

        if (state == GameState.Menu)
        {
            menuHiTxt.text = "RÉCORD: " + gm.HighScore;
            return;
        }

        scoreTxt.text = "PUNTOS  " + gm.Score;
        hiTxt.text = "RÉCORD  " + gm.HighScore;
        waveTxt.text = gm.Wave > 0 ? "OLEADA " + gm.Wave : "";
        comboTxt.text = gm.Multiplier > 1 ? "COMBO x" + gm.Multiplier : "";

        var tb = TwinBee.Instance;
        int lives = tb != null ? tb.Lives : 0;
        int bombCount = tb != null ? tb.Bombs : 0;
        for (int i = 0; i < hearts.Count; i++) hearts[i].enabled = i < lives;
        for (int i = 0; i < bombs.Count; i++) bombs[i].enabled = i < bombCount;

        string power = "";
        if (tb != null)
        {
            if (tb.TripleTime > 0f) power += "TRIPLE " + Mathf.CeilToInt(tb.TripleTime) + "s    ";
            if (tb.SpeedTime > 0f) power += "VELOCIDAD " + Mathf.CeilToInt(tb.SpeedTime) + "s    ";
            if (tb.HasShield) power += "ESCUDO";
        }
        powerTxt.text = power;

        var boss = Enemy.Boss;
        bossBack.gameObject.SetActive(boss != null);
        if (boss != null) bossFill.fillAmount = boss.Health / (float)boss.MaxHealth;

        float remaining = gm.BannerUntil - Time.time;
        if (remaining > 0f && !string.IsNullOrEmpty(gm.BannerText))
        {
            bannerTxt.text = gm.BannerText;
            var col = bannerTxt.color;
            col.a = Mathf.Clamp01(remaining * 2f);
            bannerTxt.color = col;
        }
        else
        {
            bannerTxt.text = "";
        }
    }

    void Select(Button b)
    {
        if (b != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(b.gameObject);
    }
}