using UnityEngine;
using UnityEngine.UI;

public class ScalePingPong : MonoBehaviour
{
    [Header("ตั้งค่าการย่อขยาย")]
    [Tooltip("ความเร็วในการเต้นของมือชี้หรือเอฟเฟกต์")]
    public float speed = 5f;
    
    [Tooltip("ขนาดที่จะขยายเพิ่มขึ้นไปจากเดิม")]
    public float scaleAmount = 0.2f;

    [Header("การกะพริบ (Blink / Pulse Settings)")]
    public bool enableBlink = true;
    public float blinkSpeed = 3.5f;
    [Range(0f, 1f)]
    public float minAlpha = 0.35f;
    [Range(0f, 1f)]
    public float maxAlpha = 1f;

    [Header("Timing Source")]
    public bool useUnscaledTime = true;

    private Vector3 baseScale;
    private Image _image;
    private SpriteRenderer _spriteRenderer;
    private Color _baseColor = Color.white;

    void Awake()
    {
        CacheComponents();
        if (transform.localScale != Vector3.zero)
        {
            baseScale = transform.localScale;
        }
    }

    void OnEnable()
    {
        CacheComponents();
        if (baseScale == Vector3.zero && transform.localScale != Vector3.zero)
        {
            baseScale = transform.localScale;
        }
    }

    private void CacheComponents()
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
        if (baseScale != Vector3.zero)
        {
            transform.localScale = baseScale;
        }
    }

    void Update()
    {
        float tTime = useUnscaledTime ? Time.unscaledTime : Time.time;

        // ขยายย่อ (Scale PingPong)
        if (baseScale == Vector3.zero && transform.localScale != Vector3.zero)
        {
            baseScale = transform.localScale;
        }
        if (baseScale != Vector3.zero)
        {
            float offset = Mathf.Sin(tTime * speed) * scaleAmount;
            transform.localScale = baseScale + new Vector3(offset, offset, offset);
        }

        // กะพริบ (Blink / Pulse Alpha)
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
