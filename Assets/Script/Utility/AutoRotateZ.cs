using UnityEngine;
using UnityEngine.UI;

public class AutoRotateZ : MonoBehaviour
{
    public float rotationSpeed = 30f; // Degrees per second
    public bool invertRotation;

    [Header("Blink / Pulse Settings")]
    public bool enableBlink = true;
    public float blinkSpeed = 3.5f;
    [Range(0f, 1f)]
    public float minAlpha = 0.35f;
    [Range(0f, 1f)]
    public float maxAlpha = 1f;

    [Header("Timing Source")]
    public bool useUnscaledTime = true;

    private Image _image;
    private SpriteRenderer _spriteRenderer;
    private Color _baseColor = Color.white;

    void Awake()
    {
        CacheColor();
    }

    void OnEnable()
    {
        CacheColor();
    }

    private void CacheColor()
    {
        if (_image == null && TryGetComponent(out _image))
        {
            _baseColor = _image.color;
        }
        else if (_spriteRenderer == null && TryGetComponent(out _spriteRenderer))
        {
            _baseColor = _spriteRenderer.color;
        }
    }

    void OnDisable()
    {
        if (_image != null)
        {
            _image.color = _baseColor;
        }
        else if (_spriteRenderer != null)
        {
            _spriteRenderer.color = _baseColor;
        }
    }

    void Update()
    {
        float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        float tTime = useUnscaledTime ? Time.unscaledTime : Time.time;

        // Rotate the object around the Z-axis.
        float invert = invertRotation ? -1f : 1f;
        transform.Rotate(0f, 0f, rotationSpeed * dt * invert);

        // Blink / Pulse Alpha
        if (enableBlink)
        {
            float t = (Mathf.Sin(tTime * blinkSpeed) + 1f) * 0.5f; // 0..1
            float alpha = Mathf.Lerp(minAlpha, maxAlpha, t);

            if (_image != null)
            {
                Color c = _baseColor;
                c.a = _baseColor.a * alpha;
                _image.color = c;
            }
            else if (_spriteRenderer != null)
            {
                Color c = _baseColor;
                c.a = _baseColor.a * alpha;
                _spriteRenderer.color = c;
            }
        }
    }
}