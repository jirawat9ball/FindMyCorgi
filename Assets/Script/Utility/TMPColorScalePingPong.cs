using UnityEngine;
using TMPro;

public class TMPColorScalePingPong : MonoBehaviour
{
    // --- Public Variables (Editable in Inspector) ---
    [Header("Target Component")]
    [Tooltip("The TextMeshPro component to change the color of.")]
    public TextMeshProUGUI textMeshProComponent;

    [Header("Color Animation")]
    [Tooltip("The first color in the ping-pong cycle.")]
    public Color colorStart = Color.white;
    [Tooltip("The second color in the ping-pong cycle.")]
    public Color colorEnd = Color.red;

    [Header("Scale Animation")]
    [Tooltip("The starting scale in the ping-pong cycle.")]
    public Vector3 scaleStart = Vector3.one;
    [Tooltip("The ending scale in the ping-pong cycle.")]
    public Vector3 scaleEnd = new Vector3(1.2f, 1.2f, 1.2f);

    [Header("Timing & Easing")]
    [Tooltip("How long it takes to transition from start to end state (color and scale) in seconds.")]
    public float duration = 1.0f;

    [Tooltip("Controls the easing of the animation. Time (X-axis 0 to 1) maps to interpolation factor (Y-axis 0 to 1).")]
    public AnimationCurve easingCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Timing Source")]
    [Tooltip("If true, animation continues smoothly even when Time.timeScale is 0 or paused.")]
    public bool useUnscaledTime = true;

    private float _timer = 0f;

    void Awake()
    {
        CacheComponents();
    }

    void OnEnable()
    {
        CacheComponents();
        _timer = 0f;
        ApplyState(0f);
    }

    void OnDisable()
    {
        ApplyState(0f);
    }

    private void CacheComponents()
    {
        if (textMeshProComponent == null)
        {
            textMeshProComponent = GetComponent<TextMeshProUGUI>();
        }
        if (textMeshProComponent == null)
        {
            textMeshProComponent = GetComponentInChildren<TextMeshProUGUI>();
        }
    }

    void Update()
    {
        if (textMeshProComponent == null) return;

        float d = (duration > 0.0001f) ? duration : 1.0f;
        float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        _timer += dt;

        // Ping-pong between 0 and 1
        float t = Mathf.PingPong(_timer / d, 1f);

        // Evaluate easing curve
        float curveValue = (easingCurve != null && easingCurve.length > 0)
            ? easingCurve.Evaluate(t)
            : Mathf.SmoothStep(0f, 1f, t);

        ApplyState(curveValue);
    }

    private void ApplyState(float t)
    {
        if (textMeshProComponent != null)
        {
            textMeshProComponent.color = Color.LerpUnclamped(colorStart, colorEnd, t);
        }
        transform.localScale = Vector3.LerpUnclamped(scaleStart, scaleEnd, t);
    }
}