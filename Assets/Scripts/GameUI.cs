using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// The game's interface: menu, shop, in-game display, pause menu and game over screen.
// It builds itself with code when the game starts, so nothing needs to be added to the scene.
//
// The screens are designed for a portrait phone (1080 x 1920). On any other shape of window,
// the whole interface shrinks to fit inside it, so nothing overlaps.
//
// Optional: for a different look, put a font file named UIFont in a folder called Resources.
public class GameUI : MonoBehaviour
{
    private static GameUI instance;

    private const float DesignWidth = 1080f;
    private const float DesignHeight = 1920f;

    // Power-up pills hang below the pause button
    private const float PillTop = -250f;

    // Colours
    private static readonly Color Gold = new Color(0.91f, 0.73f, 0.33f);
    private static readonly Color GoldBright = new Color(1f, 0.88f, 0.52f);
    private static readonly Color GoldDim = new Color(0.50f, 0.38f, 0.18f);
    private static readonly Color PanelDark = new Color(0.08f, 0.07f, 0.08f, 0.94f);
    private static readonly Color CardDark = new Color(0.14f, 0.12f, 0.13f, 1f);
    private static readonly Color ButtonGold = new Color(0.86f, 0.66f, 0.26f);
    private static readonly Color ButtonDark = new Color(0.17f, 0.14f, 0.13f, 0.96f);
    private static readonly Color TextLight = new Color(0.96f, 0.92f, 0.84f);
    private static readonly Color TextMuted = new Color(0.78f, 0.72f, 0.62f);
    private static readonly Color TextOnGold = new Color(0.20f, 0.11f, 0.02f);
    private static readonly Color Danger = new Color(1f, 0.38f, 0.28f);
    private static readonly Color MagnetColor = new Color(1f, 0.38f, 0.38f);
    private static readonly Color ShieldColor = new Color(0.40f, 0.88f, 1f);
    private static readonly Color DoubleColor = new Color(0.50f, 0.95f, 0.50f);

    private class CoinChip
    {
        public RectTransform Root;
        public Text Value;
        public int Last = -1;
    }

    private class ShopCard
    {
        public Button Button;
        public Text Label;
        public Image Border;
        public string BuyText;
    }

    private class PowerPill
    {
        public RectTransform Root;
        public Text Seconds;
        public Image Fill;
        public int LastSeconds = -1;
    }

    private Font font;
    private CanvasScaler scaler;
    private RectTransform safeRoot;
    private Rect lastSafeArea;

    private CanvasGroup menuGroup;
    private CanvasGroup shopGroup;
    private CanvasGroup hudGroup;
    private CanvasGroup gameOverGroup;
    private CanvasGroup pauseButtonGroup;
    private CanvasGroup pauseGroup;
    private CanvasGroup countdownGroup;

    // Menu
    private Text titleText;
    private CoinChip menuCoins;
    private Text menuBest;
    private Text soundLabel;
    private int shownMenuBest = -1;

    // Shop
    private RectTransform shopPanel;
    private CoinChip shopCoins;
    private readonly List<ShopCard> shopCards = new List<ShopCard>();
    private bool shopBuilt;

    // In-game display
    private Text scoreValue;
    private CoinChip hudCoins;
    private Text hudBest;
    private RectTransform warningRoot;
    private CanvasGroup warningGroup;
    private PowerPill magnetPill;
    private PowerPill shieldPill;
    private PowerPill doublePill;
    private int lastScore = -1;
    private int lastCoins = -1;
    private int lastBest = -1;
    private float coinPunch;

    // Pause menu and countdown
    private Text pauseScore;
    private CoinChip pauseCoins;
    private Text pauseSoundLabel;
    private RectTransform countdownRoot;
    private Text countdownText;
    private int shownPauseScore = -1;
    private int shownCountdown = -1;

    // Game over
    private Text gameOverScore;
    private CoinChip gameOverCoins;
    private Text gameOverBest;
    private RectTransform newBestRoot;
    private bool gameOverFilled;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (instance != null) return;

        GameObject host = new GameObject("GameUI");
        host.AddComponent<GameUI>();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        font = Resources.Load<Font>("UIFont");
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        EnsureEventSystem();
        BuildCanvas();

        BuildMenu();
        BuildShop();
        BuildHud();
        BuildGameOver();
        BuildPause();

        FitToScreen();
        ApplySafeArea();
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        FitToScreen();
        if (Screen.safeArea != lastSafeArea) ApplySafeArea();

        float dt = Time.unscaledDeltaTime;
        GameState state = gm.State;

        bool playing = state == GameState.Playing;

        Fade(menuGroup, state == GameState.Menu, dt);
        Fade(shopGroup, state == GameState.Shop, dt);
        Fade(hudGroup, playing || state == GameState.GameOver, dt);
        Fade(gameOverGroup, state == GameState.GameOver, dt);

        Fade(pauseButtonGroup, playing && !gm.IsPaused, dt);
        Fade(pauseGroup, playing && gm.IsPaused && !gm.IsResuming, dt);
        Fade(countdownGroup, playing && gm.IsResuming, dt);

        if (state != GameState.GameOver) gameOverFilled = false;

        switch (state)
        {
            case GameState.Menu:
                UpdateMenu(gm);
                break;
            case GameState.Shop:
                UpdateShop(gm);
                break;
            case GameState.Playing:
                UpdateHud(gm, dt);
                break;
            case GameState.GameOver:
                UpdateHud(gm, dt);
                UpdateGameOver(gm);
                break;
        }

        if (pauseGroup.alpha > 0f) UpdatePauseMenu(gm);
        if (countdownGroup.alpha > 0f) UpdateCountdown(gm);
    }

    private static void Fade(CanvasGroup group, bool show, float dt)
    {
        bool visible = show || group.alpha > 0f;
        if (group.gameObject.activeSelf != visible) group.gameObject.SetActive(visible);

        group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, dt * 6f);

        bool usable = show && group.alpha > 0.5f;
        group.interactable = usable;
        group.blocksRaycasts = usable;
    }

    // ---------- Setup ----------

    private void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;

        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.transform.SetParent(transform, false);
        eventSystem.AddComponent<EventSystem>();

        InputSystemUIInputModule module = eventSystem.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();
    }

    private void BuildCanvas()
    {
        GameObject canvasObject = new GameObject("GameCanvas");
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(DesignWidth, DesignHeight);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

        canvasObject.AddComponent<GraphicRaycaster>();

        // Everything lives inside the safe area, so notches and rounded corners never cover it
        safeRoot = NewStretch("SafeArea", canvasObject.transform, Vector2.zero, Vector2.zero);
    }

    // Scales the whole interface so the 1080 x 1920 design always fits inside the screen.
    // On a tall phone it fills the width, and on a wide window it fills the height.
    private void FitToScreen()
    {
        if (scaler == null || Screen.height <= 0) return;

        float screenAspect = (float)Screen.width / Screen.height;
        float designAspect = DesignWidth / DesignHeight;

        scaler.matchWidthOrHeight = screenAspect > designAspect ? 1f : 0f;
    }

    private void ApplySafeArea()
    {
        Rect safe = Screen.safeArea;
        lastSafeArea = safe;

        if (Screen.width <= 0 || Screen.height <= 0) return;

        Vector2 min = safe.position;
        Vector2 max = safe.position + safe.size;

        min.x /= Screen.width;
        min.y /= Screen.height;
        max.x /= Screen.width;
        max.y /= Screen.height;

        safeRoot.anchorMin = min;
        safeRoot.anchorMax = max;
        safeRoot.offsetMin = Vector2.zero;
        safeRoot.offsetMax = Vector2.zero;
    }

    // ---------- Menu ----------

    private void BuildMenu()
    {
        menuGroup = NewGroup("Menu");
        Transform m = menuGroup.transform;

        // Darker top and bottom, so the text is easy to read over the scene
        AddImage(NewStretch("Vignette", m, Vector2.zero, Vector2.zero), UiSprites.Vignette, Color.white, false);

        titleText = AddLabel(m, "Title", "ENDLESS RUNNER", 118, Gold,
            new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(1000f, 200f), TextAnchor.MiddleCenter);
        titleText.resizeTextForBestFit = true;
        titleText.resizeTextMinSize = 40;
        titleText.resizeTextMaxSize = 118;

        AddImage(NewRect("Divider", m, new Vector2(0.5f, 1f), new Vector2(0f, -450f), new Vector2(560f, 6f)),
            UiSprites.White, Gold, false);

        menuCoins = AddCoinChip(m, "Coins", new Vector2(0.5f, 0.60f), Vector2.zero, new Vector2(460f, 120f));

        menuBest = AddLabel(m, "Best", "BEST  0", 46, TextLight,
            new Vector2(0.5f, 0.53f), Vector2.zero, new Vector2(700f, 80f), TextAnchor.MiddleCenter);

        AddButton(m, "PlayButton", "PLAY", new Vector2(0.5f, 0.38f), Vector2.zero, new Vector2(580f, 180f), true,
            () =>
            {
                GameManager g = GameManager.Instance;
                if (g != null) g.StartGame();
            });

        AddButton(m, "ShopButton", "SHOP", new Vector2(0.5f, 0.27f), Vector2.zero, new Vector2(580f, 140f), false,
            () =>
            {
                GameManager g = GameManager.Instance;
                if (g != null) g.OpenShop();
            });

        Button sound = AddButton(m, "SoundButton", "SOUND: ON", new Vector2(1f, 0f), new Vector2(-190f, 90f),
            new Vector2(320f, 100f), false, () => SoundManager.ToggleMute());
        soundLabel = sound.GetComponentInChildren<Text>();

        AddLabel(m, "Hint", "Swipe left and right to change lane\nSwipe up to jump, down to slide", 36, TextMuted,
            new Vector2(0.5f, 0f), new Vector2(-60f, 250f), new Vector2(800f, 120f), TextAnchor.MiddleCenter);
    }

    private void UpdateMenu(GameManager gm)
    {
        if (titleText.text != gm.GameTitle) titleText.text = gm.GameTitle;

        SetCoins(menuCoins, gm.TotalCoins);

        if (gm.BestScore != shownMenuBest)
        {
            shownMenuBest = gm.BestScore;
            menuBest.text = "BEST  " + shownMenuBest;
        }

        string soundText = SoundManager.IsMuted ? "SOUND: OFF" : "SOUND: ON";
        if (soundLabel.text != soundText) soundLabel.text = soundText;
    }

    // ---------- Shop ----------

    private void BuildShop()
    {
        shopGroup = NewGroup("Shop");
        Transform s = shopGroup.transform;

        AddImage(NewStretch("Dim", s, Vector2.zero, Vector2.zero), UiSprites.White, new Color(0f, 0f, 0f, 0.6f), false);

        shopPanel = NewPanel("Panel", s, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, 1440f), PanelDark, Gold);

        AddLabel(shopPanel, "Title", "SHOP", 100, Gold,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 610f), new Vector2(700f, 140f), TextAnchor.MiddleCenter);

        shopCoins = AddCoinChip(shopPanel, "Coins", new Vector2(0.5f, 0.5f), new Vector2(0f, 470f), new Vector2(440f, 110f));

        AddButton(shopPanel, "BackButton", "BACK", new Vector2(0.5f, 0.5f), new Vector2(0f, -640f),
            new Vector2(460f, 110f), false,
            () =>
            {
                GameManager g = GameManager.Instance;
                if (g != null) g.CloseShop();
            });
    }

    // The cards are made the first time the shop opens, once the game manager exists
    private void EnsureShopCards(GameManager gm)
    {
        if (shopBuilt) return;
        shopBuilt = true;

        for (int i = 0; i < gm.SkinCount; i++)
        {
            int index = i;
            int column = i % 2;
            int row = i / 2;

            Vector2 position = new Vector2(column == 0 ? -225f : 225f, 210f - row * 310f);
            RectTransform card = NewPanel("Card " + i, shopPanel, new Vector2(0.5f, 0.5f), position,
                new Vector2(420f, 280f), CardDark, GoldDim);

            // Colour sample
            RectTransform swatch = NewRect("Swatch", card, new Vector2(0.5f, 0.5f), new Vector2(-130f, 35f), new Vector2(130f, 130f));
            AddImage(swatch, UiSprites.Panel, gm.SkinSwatch(i), true);
            AddImage(NewStretch("Border", swatch, Vector2.zero, Vector2.zero), UiSprites.Border,
                new Color(1f, 1f, 1f, 0.55f), true);

            AddLabel(card, "Name", gm.SkinName(i).ToUpper(), 46, TextLight,
                new Vector2(0.5f, 0.5f), new Vector2(75f, 40f), new Vector2(240f, 80f), TextAnchor.MiddleLeft);

            Button button = AddButton(card, "Action", "", new Vector2(0.5f, 0.5f), new Vector2(0f, -85f),
                new Vector2(370f, 90f), true,
                () =>
                {
                    GameManager g = GameManager.Instance;
                    if (g == null) return;

                    g.BuyOrEquip(index);
                    SoundManager.Play(SoundManager.Sfx.Click);
                });

            ShopCard shopCard = new ShopCard();
            shopCard.Button = button;
            shopCard.Label = button.GetComponentInChildren<Text>();
            shopCard.Border = card.Find("Border").GetComponent<Image>();
            shopCard.BuyText = "BUY  " + gm.SkinPrice(i);
            shopCards.Add(shopCard);
        }
    }

    private void UpdateShop(GameManager gm)
    {
        EnsureShopCards(gm);
        SetCoins(shopCoins, gm.TotalCoins);

        for (int i = 0; i < shopCards.Count; i++)
        {
            ShopCard card = shopCards[i];

            bool owned = gm.IsSkinOwned(i);
            bool selected = gm.SelectedSkin == i;

            string label = selected ? "EQUIPPED" : (owned ? "EQUIP" : card.BuyText);
            if (card.Label.text != label) card.Label.text = label;

            card.Button.interactable = owned ? !selected : gm.TotalCoins >= gm.SkinPrice(i);
            card.Border.color = selected ? GoldBright : GoldDim;
        }
    }

    // ---------- In-game display ----------

    private void BuildHud()
    {
        hudGroup = NewGroup("Hud");
        Transform h = hudGroup.transform;

        // Score
        RectTransform scoreCard = NewPanel("ScoreCard", h, new Vector2(0f, 1f), new Vector2(220f, -105f),
            new Vector2(380f, 150f), PanelDark, GoldDim);

        AddLabel(scoreCard, "ScoreTitle", "SCORE", 30, TextMuted,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 42f), new Vector2(340f, 40f), TextAnchor.MiddleCenter);

        scoreValue = AddLabel(scoreCard, "ScoreValue", "0", 76, GoldBright,
            new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(340f, 90f), TextAnchor.MiddleCenter);

        // Coins and best score
        hudCoins = AddCoinChip(h, "Coins", new Vector2(0f, 1f), new Vector2(190f, -245f), new Vector2(320f, 90f));

        hudBest = AddLabel(h, "Best", "BEST  0", 34, TextMuted,
            new Vector2(0f, 1f), new Vector2(190f, -320f), new Vector2(320f, 50f), TextAnchor.MiddleCenter);

        // Warning when the monster is close
        warningRoot = NewPanel("Warning", h, new Vector2(0.5f, 1f), new Vector2(0f, -135f), new Vector2(680f, 110f),
            new Color(0.45f, 0.06f, 0.06f, 0.92f), Danger);
        AddLabel(warningRoot, "Text", "MONSTER IS CLOSE!", 50, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(660f, 100f), TextAnchor.MiddleCenter);
        warningGroup = warningRoot.gameObject.AddComponent<CanvasGroup>();
        warningGroup.alpha = 0f;
        warningRoot.gameObject.SetActive(false);

        // Power-up pills
        magnetPill = AddPill(h, "Magnet", UiSprites.Magnet, "", MagnetColor);
        shieldPill = AddPill(h, "Shield", UiSprites.Shield, "", ShieldColor);
        doublePill = AddPill(h, "Double", UiSprites.Circle, "2X", DoubleColor);
    }

    private PowerPill AddPill(Transform parent, string name, Sprite icon, string iconText, Color color)
    {
        RectTransform root = NewPanel(name, parent, new Vector2(1f, 1f), new Vector2(-195f, PillTop),
            new Vector2(330f, 110f), PanelDark, color);

        RectTransform iconRect = NewRect("Icon", root, new Vector2(0.5f, 0.5f), new Vector2(-115f, 0f), new Vector2(80f, 80f));
        AddImage(iconRect, icon, iconText.Length > 0 ? color : Color.white, false);

        if (iconText.Length > 0)
        {
            AddLabel(iconRect, "IconText", iconText, 36, TextOnGold,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80f, 80f), TextAnchor.MiddleCenter)
                .GetComponent<Outline>().enabled = false;
        }

        PowerPill pill = new PowerPill();
        pill.Root = root;

        pill.Seconds = AddLabel(root, "Seconds", "0s", 44, TextLight,
            new Vector2(0.5f, 0.5f), new Vector2(60f, 20f), new Vector2(180f, 50f), TextAnchor.MiddleRight);

        RectTransform barBack = NewRect("BarBack", root, new Vector2(0.5f, 0.5f), new Vector2(60f, -26f), new Vector2(180f, 16f));
        AddImage(barBack, UiSprites.White, new Color(0f, 0f, 0f, 0.6f), false);

        RectTransform barFill = NewStretch("BarFill", barBack, Vector2.zero, Vector2.zero);
        Image fill = AddImage(barFill, UiSprites.White, color, false);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1f;
        pill.Fill = fill;

        root.gameObject.SetActive(false);
        return pill;
    }

    private void UpdateHud(GameManager gm, float dt)
    {
        if (gm.Score != lastScore)
        {
            lastScore = gm.Score;
            scoreValue.text = lastScore.ToString();
        }

        if (gm.Coins != lastCoins)
        {
            if (gm.Coins > lastCoins && lastCoins >= 0) coinPunch = 1f;
            lastCoins = gm.Coins;
        }

        SetCoins(hudCoins, gm.Coins);

        // The coin counter pops each time you pick one up
        coinPunch = Mathf.Max(0f, coinPunch - dt * 5f);
        hudCoins.Root.localScale = Vector3.one * (1f + 0.25f * coinPunch * coinPunch);

        if (gm.BestScore != lastBest)
        {
            lastBest = gm.BestScore;
            hudBest.text = "BEST  " + lastBest;
        }

        // Pulsing warning
        bool close = gm.State == GameState.Playing && gm.IsStumbled;
        warningGroup.alpha = Mathf.MoveTowards(warningGroup.alpha, close ? 1f : 0f, dt * 8f);

        bool warningVisible = close || warningGroup.alpha > 0f;
        if (warningRoot.gameObject.activeSelf != warningVisible) warningRoot.gameObject.SetActive(warningVisible);
        warningRoot.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(Time.unscaledTime * 10f));

        // Power-ups stack from the top right, under the pause button
        int slot = 0;
        slot = UpdatePill(magnetPill, gm.MagnetActive, gm.MagnetFraction, gm.MagnetSeconds, slot);
        slot = UpdatePill(shieldPill, gm.ShieldActive, gm.ShieldFraction, gm.ShieldSeconds, slot);
        UpdatePill(doublePill, gm.DoubleScoreActive, gm.DoubleScoreFraction, gm.DoubleScoreSeconds, slot);
    }

    private int UpdatePill(PowerPill pill, bool active, float fraction, float seconds, int slot)
    {
        if (pill.Root.gameObject.activeSelf != active) pill.Root.gameObject.SetActive(active);
        if (!active) return slot;

        pill.Root.anchoredPosition = new Vector2(-195f, PillTop - slot * 125f);
        pill.Fill.fillAmount = fraction;

        int whole = Mathf.CeilToInt(seconds);
        if (pill.LastSeconds != whole)
        {
            pill.LastSeconds = whole;
            pill.Seconds.text = whole + "s";
        }

        return slot + 1;
    }

    // ---------- Pause button, pause menu and countdown ----------

    private void BuildPause()
    {
        // The round pause button, top right
        pauseButtonGroup = NewGroup("PauseButton");
        AddPauseButton(pauseButtonGroup.transform, () =>
        {
            GameManager g = GameManager.Instance;
            if (g == null) return;

            SoundManager.Play(SoundManager.Sfx.Click);
            g.Pause();
        });

        // The pause menu
        pauseGroup = NewGroup("PauseMenu");
        Transform p = pauseGroup.transform;

        AddImage(NewStretch("Dim", p, Vector2.zero, Vector2.zero), UiSprites.White, new Color(0f, 0f, 0f, 0.7f), false);

        RectTransform panel = NewPanel("Panel", p, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 1100f), PanelDark, Gold);

        AddLabel(panel, "Title", "PAUSED", 110, Gold,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 440f), new Vector2(700f, 150f), TextAnchor.MiddleCenter);

        pauseScore = AddLabel(panel, "Score", "SCORE  0", 56, GoldBright,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 320f), new Vector2(700f, 80f), TextAnchor.MiddleCenter);

        pauseCoins = AddCoinChip(panel, "Coins", new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(460f, 110f));

        AddButton(panel, "ResumeButton", "RESUME", new Vector2(0.5f, 0.5f), new Vector2(0f, 20f),
            new Vector2(580f, 160f), true,
            () =>
            {
                GameManager g = GameManager.Instance;
                if (g == null) return;

                SoundManager.Play(SoundManager.Sfx.Click);
                g.Resume();
            });

        AddButton(panel, "RestartButton", "RESTART", new Vector2(0.5f, 0.5f), new Vector2(0f, -150f),
            new Vector2(580f, 120f), false,
            () =>
            {
                GameManager g = GameManager.Instance;
                if (g != null) g.Restart();
            });

        AddButton(panel, "MenuButton", "MENU", new Vector2(0.5f, 0.5f), new Vector2(0f, -290f),
            new Vector2(580f, 120f), false,
            () =>
            {
                GameManager g = GameManager.Instance;
                if (g != null) g.GoToMenu();
            });

        Button sound = AddButton(panel, "SoundButton", "SOUND: ON", new Vector2(0.5f, 0.5f), new Vector2(0f, -440f),
            new Vector2(380f, 100f), false, () => SoundManager.ToggleMute());
        pauseSoundLabel = sound.GetComponentInChildren<Text>();

        // The 3-2-1 countdown after pressing resume
        countdownGroup = NewGroup("Countdown");
        Transform c = countdownGroup.transform;

        AddImage(NewStretch("Dim", c, Vector2.zero, Vector2.zero), UiSprites.White, new Color(0f, 0f, 0f, 0.35f), false);

        countdownRoot = NewRect("Number", c, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500f, 400f));
        countdownText = AddText(countdownRoot, "3", 320, GoldBright, TextAnchor.MiddleCenter, true);

        AddLabel(c, "Ready", "GET READY", 64, TextLight,
            new Vector2(0.5f, 0.5f), new Vector2(0f, -260f), new Vector2(800f, 100f), TextAnchor.MiddleCenter);
    }

    private Button AddPauseButton(Transform parent, UnityAction onClick)
    {
        RectTransform rt = NewRect("PauseButton", parent, new Vector2(1f, 1f), new Vector2(-100f, -100f), new Vector2(130f, 130f));

        Image fill = AddImage(rt, UiSprites.Panel, ButtonDark, true);
        fill.raycastTarget = true;

        AddImage(NewStretch("Border", rt, Vector2.zero, Vector2.zero), UiSprites.Border, Gold, true);

        // Two bars make the pause symbol
        for (int side = -1; side <= 1; side += 2)
        {
            RectTransform bar = NewRect("Bar", rt, new Vector2(0.5f, 0.5f), new Vector2(side * 18f, 0f), new Vector2(20f, 60f));
            AddImage(bar, UiSprites.White, GoldBright, false);
        }

        Button button = rt.gameObject.AddComponent<Button>();
        StyleButton(button, fill);
        button.onClick.AddListener(onClick);
        return button;
    }

    private void UpdatePauseMenu(GameManager gm)
    {
        if (gm.Score != shownPauseScore)
        {
            shownPauseScore = gm.Score;
            pauseScore.text = "SCORE  " + shownPauseScore;
        }

        SetCoins(pauseCoins, gm.Coins);

        string soundText = SoundManager.IsMuted ? "SOUND: OFF" : "SOUND: ON";
        if (pauseSoundLabel.text != soundText) pauseSoundLabel.text = soundText;
    }

    private void UpdateCountdown(GameManager gm)
    {
        int number = gm.ResumeNumber;

        if (number != shownCountdown)
        {
            shownCountdown = number;
            countdownText.text = number.ToString();
        }

        // Each number starts big and shrinks
        float secondsLeft = gm.ResumeSecondsLeft;
        float progress = Mathf.Ceil(secondsLeft) - secondsLeft;
        countdownRoot.localScale = Vector3.one * (1.25f - 0.25f * progress);
    }

    // ---------- Game over ----------

    private void BuildGameOver()
    {
        gameOverGroup = NewGroup("GameOver");
        Transform g = gameOverGroup.transform;

        AddImage(NewStretch("Dim", g, Vector2.zero, Vector2.zero), UiSprites.White, new Color(0f, 0f, 0f, 0.65f), false);

        RectTransform panel = NewPanel("Panel", g, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 1180f), PanelDark, Gold);

        AddLabel(panel, "Title", "CAUGHT!", 120, Danger,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 470f), new Vector2(760f, 160f), TextAnchor.MiddleCenter);

        newBestRoot = NewRect("NewBest", panel, new Vector2(0.5f, 0.5f), new Vector2(0f, 365f), new Vector2(520f, 80f));
        AddLabel(newBestRoot, "Text", "NEW BEST!", 56, GoldBright,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 80f), TextAnchor.MiddleCenter);

        AddLabel(panel, "ScoreTitle", "SCORE", 40, TextMuted,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 265f), new Vector2(500f, 60f), TextAnchor.MiddleCenter);

        gameOverScore = AddLabel(panel, "ScoreValue", "0", 150, GoldBright,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 160f), new Vector2(700f, 190f), TextAnchor.MiddleCenter);

        AddImage(NewRect("Divider", panel, new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(560f, 6f)),
            UiSprites.White, GoldDim, false);

        gameOverCoins = AddCoinChip(panel, "Coins", new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(460f, 110f));

        gameOverBest = AddLabel(panel, "Best", "BEST  0", 50, TextLight,
            new Vector2(0.5f, 0.5f), new Vector2(0f, -160f), new Vector2(700f, 80f), TextAnchor.MiddleCenter);

        AddButton(panel, "RestartButton", "RESTART", new Vector2(0.5f, 0.5f), new Vector2(0f, -320f),
            new Vector2(580f, 160f), true,
            () =>
            {
                GameManager gm = GameManager.Instance;
                if (gm != null) gm.Restart();
            });

        AddButton(panel, "MenuButton", "MENU", new Vector2(0.5f, 0.5f), new Vector2(0f, -490f),
            new Vector2(580f, 120f), false,
            () =>
            {
                GameManager gm = GameManager.Instance;
                if (gm != null) gm.GoToMenu();
            });
    }

    private void UpdateGameOver(GameManager gm)
    {
        if (!gameOverFilled)
        {
            gameOverFilled = true;

            gameOverScore.text = gm.Score.ToString();
            gameOverBest.text = "BEST  " + gm.BestScore;
            newBestRoot.gameObject.SetActive(gm.IsNewBest);
        }

        SetCoins(gameOverCoins, gm.Coins);

        if (newBestRoot.gameObject.activeSelf)
        {
            newBestRoot.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.unscaledTime * 6f));
        }
    }

    // ---------- Building blocks ----------

    private CanvasGroup NewGroup(string name)
    {
        RectTransform rt = NewStretch(name, safeRoot, Vector2.zero, Vector2.zero);

        CanvasGroup group = rt.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        rt.gameObject.SetActive(false);
        return group;
    }

    // A box placed by an anchor point, an offset from it, and a size
    private RectTransform NewRect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);

        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;

        return rt;
    }

    // A box that fills its parent (minus the given edges)
    private RectTransform NewStretch(string name, Transform parent, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);

        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;

        return rt;
    }

    private Image AddImage(RectTransform rt, Sprite sprite, Color color, bool sliced)
    {
        Image image = rt.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = false;
        return image;
    }

    private RectTransform NewPanel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size,
        Color fill, Color borderColor)
    {
        RectTransform rt = NewRect(name, parent, anchor, position, size);
        AddImage(rt, UiSprites.Panel, fill, true);
        AddImage(NewStretch("Border", rt, Vector2.zero, Vector2.zero), UiSprites.Border, borderColor, true);
        return rt;
    }

    private Text AddText(RectTransform rt, string content, int size, Color color, TextAnchor align, bool outline)
    {
        Text text = rt.gameObject.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.color = color;
        text.alignment = align;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;

        if (outline)
        {
            Outline edge = rt.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(0f, 0f, 0f, 0.85f);
            edge.effectDistance = new Vector2(3f, -3f);
        }

        return text;
    }

    private Text AddLabel(Transform parent, string name, string content, int size, Color color,
        Vector2 anchor, Vector2 position, Vector2 box, TextAnchor align)
    {
        RectTransform rt = NewRect(name, parent, anchor, position, box);
        return AddText(rt, content, size, color, align, true);
    }

    // The colours a button turns when it is pressed or switched off
    private static void StyleButton(Button button, Graphic target)
    {
        button.targetGraphic = target;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.70f, 0.70f, 0.70f, 1f);
        colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.85f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
    }

    private Button AddButton(Transform parent, string name, string label, Vector2 anchor, Vector2 position,
        Vector2 size, bool primary, UnityAction onClick)
    {
        RectTransform rt = NewRect(name, parent, anchor, position, size);

        Image fill = AddImage(rt, UiSprites.Panel, primary ? ButtonGold : ButtonDark, true);
        fill.raycastTarget = true;

        AddImage(NewStretch("Border", rt, Vector2.zero, Vector2.zero), UiSprites.Border,
            primary ? GoldBright : Gold, true);

        RectTransform labelRect = NewStretch("Label", rt, Vector2.zero, Vector2.zero);
        AddText(labelRect, label, Mathf.RoundToInt(size.y * 0.42f), primary ? TextOnGold : TextLight,
            TextAnchor.MiddleCenter, !primary);

        Button button = rt.gameObject.AddComponent<Button>();
        StyleButton(button, fill);
        button.onClick.AddListener(onClick);
        return button;
    }

    private CoinChip AddCoinChip(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        CoinChip chip = new CoinChip();
        chip.Root = NewPanel(name, parent, anchor, position, size, PanelDark, Gold);

        float icon = size.y * 0.72f;
        RectTransform iconRect = NewRect("Coin", chip.Root, new Vector2(0f, 0.5f), new Vector2(size.y * 0.58f, 0f), new Vector2(icon, icon));
        AddImage(iconRect, UiSprites.Coin, Color.white, false);

        RectTransform valueRect = NewStretch("Value", chip.Root, new Vector2(size.y * 1.15f, 0f), new Vector2(-size.y * 0.3f, 0f));
        chip.Value = AddText(valueRect, "0", Mathf.RoundToInt(size.y * 0.55f), GoldBright, TextAnchor.MiddleLeft, true);

        return chip;
    }

    private static void SetCoins(CoinChip chip, int value)
    {
        if (chip.Last == value) return;

        chip.Last = value;
        chip.Value.text = value.ToString();
    }
}