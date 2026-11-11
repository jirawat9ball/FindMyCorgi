using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIButtonHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Hover Settings")]
    [Tooltip("ขนาดที่จะขยาย เช่น 1.2 คือใหญ่ขึ้น 20%")]
    public float scaleMultiplier = 1.2f;

    [Tooltip("ความเร็วในการขยายตัว")]
    public float scaleSpeed = 25f;

    [Header("Press Settings")]
    [Tooltip("เปิดใช้งานเอฟเฟกต์เมื่อคลิก/กด")]
    public bool enablePressEffect = true;

    [Tooltip("ขนาดเมื่อกดลงไป เช่น 0.85 คือบุ๋มลงไป")]
    public float pressedScaleMultiplier = 0.85f;

    private Vector3 originalScale = Vector3.one;
    private Coroutine scaleCoroutine;
    private bool isHovered = false;
    private bool isPressed = false;
    private Selectable selectable;
    private bool initialized = false;

    private void Awake()
    {
        InitializeScale();
    }

    private void Start()
    {
        InitializeScale();
    }

    private void InitializeScale()
    {
        if (!initialized)
        {
            originalScale = transform.localScale;
            if (originalScale.x <= 0.001f || originalScale.y <= 0.001f)
            {
                originalScale = Vector3.one;
            }
            selectable = GetComponent<Selectable>();
            initialized = true;
        }
    }

    private void OnEnable()
    {
        InitializeScale();
        transform.localScale = originalScale;
        isHovered = false;
        isPressed = false;
    }

    private void OnDisable()
    {
        if (scaleCoroutine != null)
        {
            StopCoroutine(scaleCoroutine);
            scaleCoroutine = null;
        }
        if (initialized)
        {
            transform.localScale = originalScale;
        }
        isHovered = false;
        isPressed = false;
    }

    private bool IsInteractable()
    {
        return selectable == null || selectable.interactable;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!IsInteractable()) return;

        isHovered = true;
        if (!isPressed)
        {
            AnimateToScale(originalScale * scaleMultiplier);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        if (!isPressed)
        {
            AnimateToScale(originalScale);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!IsInteractable() || !enablePressEffect) return;

        isPressed = true;
        AnimateToScale(originalScale * pressedScaleMultiplier);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        if (!IsInteractable())
        {
            AnimateToScale(originalScale);
            return;
        }

        if (isHovered)
        {
            AnimateToScale(originalScale * scaleMultiplier);
        }
        else
        {
            AnimateToScale(originalScale);
        }
    }

    private void AnimateToScale(Vector3 targetScale)
    {
        if (gameObject.activeInHierarchy)
        {
            if (scaleCoroutine != null) StopCoroutine(scaleCoroutine);
            scaleCoroutine = StartCoroutine(ScaleRoutine(targetScale));
        }
        else
        {
            transform.localScale = targetScale;
        }
    }

    private IEnumerator ScaleRoutine(Vector3 targetScale)
    {
        while (Vector3.Distance(transform.localScale, targetScale) > 0.005f)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * scaleSpeed);
            yield return null;
        }

        transform.localScale = targetScale;
        scaleCoroutine = null;
    }

    public void ResetScale()
    {
        if (scaleCoroutine != null) StopCoroutine(scaleCoroutine);
        if (initialized) transform.localScale = originalScale;
        isHovered = false;
        isPressed = false;
    }
}

