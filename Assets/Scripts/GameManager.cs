using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum GameState
{
    Menu,
    Shop,
    Playing,
    GameOver
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // Lets "Restart" skip the menu (this survives the scene reload)
    private static bool skipMenuOnLoad;

    private struct SkinInfo
    {
        public readonly string Name;
        public readonly Color Color;
        public readonly int Price;

        public SkinInfo(string name, Color color, int price)
        {
            Name = name;
            Color = color;
            Price = price;
        }
    }

    private static readonly SkinInfo[] skins = new SkinInfo[]
    {
        new SkinInfo("Classic", new Color(0.90f, 0.90f, 0.90f), 0),
        new SkinInfo("Ocean",   new Color(0.20f, 0.50f, 1.00f), 100),
        new SkinInfo("Forest",  new Color(0.20f, 0.75f, 0.30f), 150),
        new SkinInfo("Sunset",  new Color(1.00f, 0.45f, 0.20f), 250),
        new SkinInfo("Royal",   new Color(0.55f, 0.25f, 0.90f), 400),
        new SkinInfo("Gold",    new Color(1.00f, 0.82f, 0.10f), 600),
    };

    [SerializeField] private Transform player;
    [SerializeField] private string gameTitle = "ENDLESS RUNNER";

    [Header("Speed")]
    [SerializeField] private float startSpeed = 8f;
    [SerializeField] private float maxSpeed = 18f;
    [SerializeField] private float speedIncreasePerSecond = 0.08f;
    [SerializeField] private float stumbledSpeedFactor = 0.85f;

    [Header("Monster")]
    [SerializeField] private float invulnerableTime = 1.5f;
    [SerializeField] private float recoveryTime = 8f;

    [Header("Power-ups")]
    [SerializeField] private float magnetDuration = 10f;
    [SerializeField] private float shieldDuration = 15f;
    [SerializeField] private float doubleScoreDuration = 10f;
    [SerializeField] private float shieldBreakGraceTime = 1f;

    [Header("Scoring")]
    [SerializeField] private int pointsPerCoin = 10;

    public GameState State { get; private set; }
    public bool IsPlaying => State == GameState.Playing;
    public bool IsGameOver => State == GameState.GameOver;

    public bool IsStumbled { get; private set; }
    public bool IsInvulnerable => invulnerableTimer > 0f;
    public float CurrentSpeed { get; private set; }

    public Transform PlayerTransform => player;
    public bool MagnetActive => magnetTimer > 0f;
    public bool ShieldActive => shieldTimer > 0f;
    public bool DoubleScoreActive => doubleScoreTimer > 0f;
    public float ScoreMultiplier => DoubleScoreActive ? 2f : 1f;

    // Power-up countdowns, for the interface
    public float MagnetSeconds => Mathf.Max(0f, magnetTimer);
    public float ShieldSeconds => Mathf.Max(0f, shieldTimer);
    public float DoubleScoreSeconds => Mathf.Max(0f, doubleScoreTimer);
    public float MagnetFraction => magnetDuration > 0f ? Mathf.Clamp01(magnetTimer / magnetDuration) : 0f;
    public float ShieldFraction => shieldDuration > 0f ? Mathf.Clamp01(shieldTimer / shieldDuration) : 0f;
    public float DoubleScoreFraction => doubleScoreDuration > 0f ? Mathf.Clamp01(doubleScoreTimer / doubleScoreDuration) : 0f;

    public string GameTitle => gameTitle;

    public int Distance { get; private set; }
    public int Coins { get; private set; }
    public int Score { get; private set; }
    public int BestScore { get; private set; }
    public int TotalCoins { get; private set; }
    public bool IsNewBest { get; private set; }

    public int SelectedSkin { get; private set; }
    public Color SkinColor => skins[SelectedSkin].Color;

    // Shop, for the interface
    public int SkinCount => skins.Length;
    public string SkinName(int index) { return skins[index].Name; }
    public Color SkinSwatch(int index) { return skins[index].Color; }
    public int SkinPrice(int index) { return skins[index].Price; }
    public bool IsSkinOwned(int index) { return IsOwned(index); }
    public void BuyOrEquip(int index) { BuyOrEquipSkin(index); }

    private float startZ;
    private float lastZ;
    private float scoreAccumulator;
    private float runTime;
    private float invulnerableTimer;
    private float stumbleTimer;

    private float magnetTimer;
    private float shieldTimer;
    private float doubleScoreTimer;

    void Awake()
    {
        Instance = this;

        BestScore = PlayerPrefs.GetInt("BestScore", 0);
        TotalCoins = PlayerPrefs.GetInt("TotalCoins", 0);
        CurrentSpeed = startSpeed;

        SelectedSkin = Mathf.Clamp(PlayerPrefs.GetInt("SelectedSkin", 0), 0, skins.Length - 1);
        if (!IsOwned(SelectedSkin)) SelectedSkin = 0;

        bool startPlaying = skipMenuOnLoad;
        skipMenuOnLoad = false;
        State = startPlaying ? GameState.Playing : GameState.Menu;
    }

    void Start()
    {
        if (player != null)
        {
            startZ = player.position.z;
            lastZ = startZ;
        }
    }

    void Update()
    {
        if (player == null) return;

#if UNITY_EDITOR
        HandleDebugKeys();
#endif

        if (State == GameState.Playing)
        {
            UpdateRun();
        }
        else if (State == GameState.GameOver)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) Restart();
        }
    }

    private void UpdateRun()
    {
        float dt = Time.deltaTime;
        runTime += dt;

        if (invulnerableTimer > 0f) invulnerableTimer -= dt;
        if (magnetTimer > 0f) magnetTimer -= dt;
        if (shieldTimer > 0f) shieldTimer -= dt;
        if (doubleScoreTimer > 0f) doubleScoreTimer -= dt;

        if (IsStumbled)
        {
            stumbleTimer -= dt;
            if (stumbleTimer <= 0f) IsStumbled = false;
        }

        float baseSpeed = Mathf.Min(maxSpeed, startSpeed + runTime * speedIncreasePerSecond);
        CurrentSpeed = IsStumbled ? baseSpeed * stumbledSpeedFactor : baseSpeed;

        // Score grows with distance, and the 2x power-up doubles what is earned
        float z = player.position.z;
        float distanceGained = Mathf.Max(0f, z - lastZ);
        lastZ = z;
        scoreAccumulator += distanceGained * ScoreMultiplier;

        Distance = Mathf.Max(0, Mathf.FloorToInt(z - startZ));
        Score = Mathf.FloorToInt(scoreAccumulator);
    }

    // ---------- Called by the interface ----------

    public void StartGame()
    {
        if (State == GameState.Menu) StartRun();
    }

    public void OpenShop()
    {
        if (State == GameState.Menu) State = GameState.Shop;
    }

    public void CloseShop()
    {
        if (State == GameState.Shop) State = GameState.Menu;
    }

    private void StartRun()
    {
        if (player != null)
        {
            startZ = player.position.z;
            lastZ = startZ;
        }

        State = GameState.Playing;
    }

    // ---------- Gameplay ----------

    public void AddCoin()
    {
        if (!IsPlaying) return;

        Coins++;
        scoreAccumulator += pointsPerCoin * ScoreMultiplier;
        Score = Mathf.FloorToInt(scoreAccumulator);
    }

    public void ActivatePowerUp(PowerUpType type)
    {
        if (!IsPlaying) return;

        switch (type)
        {
            case PowerUpType.Magnet:
                magnetTimer = magnetDuration;
                break;
            case PowerUpType.Shield:
                shieldTimer = shieldDuration;
                break;
            case PowerUpType.DoubleScore:
                doubleScoreTimer = doubleScoreDuration;
                break;
        }
    }

    public void PlayerHitObstacle()
    {
        if (!IsPlaying || IsInvulnerable) return;

        if (ShieldActive)
        {
            // The shield takes the hit and breaks
            shieldTimer = 0f;
            invulnerableTimer = shieldBreakGraceTime;
            return;
        }

        if (IsStumbled)
        {
            // Second hit while the monster is right behind you
            GameOver();
            return;
        }

        IsStumbled = true;
        stumbleTimer = recoveryTime;
        invulnerableTimer = invulnerableTime;
    }

    public void GameOver()
    {
        if (State == GameState.GameOver) return;

        State = GameState.GameOver;

        IsNewBest = Score > BestScore && Score > 0;
        if (IsNewBest)
        {
            BestScore = Score;
            PlayerPrefs.SetInt("BestScore", BestScore);
        }

        TotalCoins += Coins;
        PlayerPrefs.SetInt("TotalCoins", TotalCoins);
        PlayerPrefs.Save();
    }

    public void Restart()
    {
        skipMenuOnLoad = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMenu()
    {
        skipMenuOnLoad = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ---------- Skins ----------

    private bool IsOwned(int index)
    {
        return index == 0 || PlayerPrefs.GetInt("SkinOwned_" + index, 0) == 1;
    }

    private void SelectSkin(int index)
    {
        SelectedSkin = index;
        PlayerPrefs.SetInt("SelectedSkin", index);
        PlayerPrefs.Save();
    }

    private void BuyOrEquipSkin(int index)
    {
        if (IsOwned(index))
        {
            SelectSkin(index);
            return;
        }

        int price = skins[index].Price;
        if (TotalCoins < price) return;

        TotalCoins -= price;
        PlayerPrefs.SetInt("TotalCoins", TotalCoins);
        PlayerPrefs.SetInt("SkinOwned_" + index, 1);
        SelectSkin(index);
    }

#if UNITY_EDITOR
    // Testing helpers (only exist inside the Unity editor):
    //   C      = add 500 coins (in menu or shop)
    //   Delete = erase all saved data (in menu or shop)
    private void HandleDebugKeys()
    {
        if (State != GameState.Menu && State != GameState.Shop) return;

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.cKey.wasPressedThisFrame)
        {
            TotalCoins += 500;
            PlayerPrefs.SetInt("TotalCoins", TotalCoins);
            PlayerPrefs.Save();
        }

        if (kb.deleteKey.wasPressedThisFrame)
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            GoToMenu();
        }
    }
#endif
}