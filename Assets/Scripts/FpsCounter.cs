using UnityEngine;

// Shows the frame rate, and the slowest single frame of the last few seconds,
// in the bottom left corner. Set Visible to true while testing, and false for a release.
public class FpsCounter : MonoBehaviour
{
    private static readonly bool Visible = false;

    private float smoothedFps = 30f;
    private float worstFrame;
    private float shownWorst;
    private float windowTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (!Visible) return;

        GameObject host = new GameObject("FpsCounter");
        host.AddComponent<FpsCounter>();
        DontDestroyOnLoad(host);
    }

    void Update()
    {
        float delta = Time.unscaledDeltaTime;
        if (delta <= 0f) return;

        smoothedFps = Mathf.Lerp(smoothedFps, 1f / delta, 0.05f);

        worstFrame = Mathf.Max(worstFrame, delta);
        windowTime += delta;

        if (windowTime > 3f)
        {
            shownWorst = worstFrame;
            worstFrame = 0f;
            windowTime = 0f;
        }
    }

    void OnGUI()
    {
        float unit = Mathf.Max(Mathf.Min(Screen.height / 20f, Screen.width / 16f), 12f);
        int worstMs = Mathf.RoundToInt(shownWorst * 1000f);

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = Mathf.RoundToInt(unit * 0.6f);
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = worstMs > 80 ? new Color(1f, 0.5f, 0.4f) : new Color(0.6f, 1f, 0.6f);

        GUI.Label(new Rect(unit * 0.5f, Screen.height - unit * 1.8f, unit * 14f, unit * 1.4f),
            "FPS " + Mathf.RoundToInt(smoothedFps) + "   worst " + worstMs + " ms", style);
    }
}