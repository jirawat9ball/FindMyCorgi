using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// 🌟 สร้าง Enum สำหรับระบุสถานะของหมา
public enum DogState
{
    Hidden,   // ซ่อนตัวอยู่ในกล่อง
    Visible,  // แสดงตัว รอผู้เล่นมาคลิกหา
    Hint,     // ส่องด้วยเรดาร์คำใบ้
    Found     // ถูกหาเจอแล้ว
}

public class Dog : Interaction
{
    [Header("Dog setUp")]
    public string id;
    public bool isSpecial;
    public bool realDog;


    [Header("State Settings")]
    [Tooltip("สถานะเริ่มต้นตอนเริ่มเกม")]
    public DogState startState = DogState.Visible;

    // ตัวแปรเก็บสถานะปัจจุบัน (ซ่อนไว้ไม่ให้รก Inspector)
    [HideInInspector]
    public DogState currentState;

    [Header("Sprite Settings (ภาพหมา)")]
    public Sprite spriteNotFound;
    public Sprite spriteFound;

    [Header("Click Animation Settings (อนิเมชันตอนคลิก)")]
    [Tooltip("เปิด/ปิด อนิเมชันขยายเด้งดึ๋งเวลาคลิก (false = สลับภาพทันที ไม่มีอนิเมชันขยาย)")]
    public bool enablePopAnimation = false;

    [Header("Highlight Color Settings (การตั้งค่าสีไฮไลท์)")]
    [Tooltip("สีไฮไลท์เฉพาะของหมาตัวนี้ (ถ้าเว้นเป็น Alpha 0 จะใช้สี FoundDogColor / FoundSpecialDogColor จาก SceneHandle ของแต่ละฉาก)")]
    public Color customFoundColor = Color.clear;

    [Header("Hint Effect Settings (เอฟเฟกต์คำใบ้ตอนใช้ Snack)")]
    [Tooltip("Sprite เฟรมเอฟเฟกต์ 8 รูป (ถ้าว่างจะโหลดจาก Resources/snack_effect อัตโนมัติ)")]
    public Sprite[] hintEffectSprites;

    [Tooltip("ความเร็วในการเล่นอนิเมชันเอฟเฟกต์ (Frame ต่อวินาที)")]
    public float hintAnimationFPS = 10f;

    [Tooltip("ปรับขนาดของเอฟเฟกต์")]
    public float hintEffectScale = 1.0f;

    [Tooltip("ยังเปลี่ยนสีหมาเป็นสีฟ้าอยู่หรือไม่ (false = สีหมาปกติ + มีเอฟเฟกต์ 8 เฟรมวนลูป)")]
    public bool tintDogOnHint = false;

    [Header("Obstacle Settings (สิ่งกีดขวาง)")]
    public Obstacle blockingObstacle;

    private Vector3 originalScale;
    private Collider2D dogCollider;
    private bool isPopping = false; // 🌟 ป้องกันคลิกย้ำๆ ทำให้อนิเมชันบวมค้าง
    private int originalSortingOrder; // 🌟 เก็บค่า Order in layer เดิมไว้
    private GameObject hintEffectObject;
    private SpriteRenderer hintEffectRenderer;
    private HintCircleEffect hintCircleEffect;
    private static Sprite[] defaultHintSprites;

    SceneHandle sceneHandle
    {
        get
        {
            if (Gamemanager.Instance != null && Gamemanager.Instance.currentZone != null && Gamemanager.Instance.currentZone.currentScene != null)
            {
                return Gamemanager.Instance.currentZone.currentScene;
            }
            return GetComponentInParent<SceneHandle>() ?? FindObjectOfType<SceneHandle>();
        }
    }

    public Color GetFoundColor()
    {
        if (customFoundColor.a > 0.001f)
        {
            return customFoundColor;
        }

        if (sceneHandle != null)
        {
            return isSpecial ? sceneHandle.FoundSpecialDogColor : sceneHandle.FoundDogColor;
        }

        return isSpecial ? new Color32(255, 0, 206, 255) : new Color32(214, 130, 112, 255);
    }

    protected override void Awake()
    {
        base.Awake();
        originalScale = transform.localScale;
        dogCollider = GetComponent<Collider2D>();
        transform.position = new Vector3(transform.position.x, transform.position.y, 0);
        blockingObstacle?.SetDog(this);

        if (spriteRenderer != null) originalSortingOrder = spriteRenderer.sortingOrder;
    }

    protected override void Start()
    {
        base.Start();

        // 🌟 ปล่อยให้ SceneHandle.SetupScene() เป็นคนจัดการเช็คสถานะจากไฟล์เซฟตอนที่กล้องแพนไปถึง
        // ตอนนี้เลยไม่ต้องทำอะไร ให้หมาอยู่เฉยๆ ไปก่อน
    }

    // ==========================================
    // 🌟 ระบบจัดการสถานะ (State Machine)
    // ==========================================
    public void ChangeState(DogState newState)
    {
        currentState = newState;

        switch (currentState)
        {
            case DogState.Hidden:
                // ปิดการมองเห็น และ ปิดการคลิก
                if (spriteRenderer != null) spriteRenderer.enabled = false;
                if (dogCollider != null) dogCollider.enabled = false;
                StopHintEffect();
                break;

            case DogState.Visible:
                // เปิดให้มองเห็นเป็นภาพ A และ เปิดให้คลิกได้
                if (spriteRenderer != null)
                {
                    spriteRenderer.enabled = true;
                    if (spriteNotFound != null) spriteRenderer.sprite = spriteNotFound;
                    spriteRenderer.color = Color.white; // สีปกติ
                    spriteRenderer.sortingOrder = originalSortingOrder; // คืนค่า Order ปกติ
                }
                if (dogCollider != null) dogCollider.enabled = true;
                StopHintEffect();
                break;

            case DogState.Hint:
                // แสดงภาพหมา (สีฟ้า) และเล่นเอฟเฟกต์ 8 เฟรมวนลูป
                if (spriteRenderer != null)
                {
                    spriteRenderer.enabled = true;
                    if (spriteFound != null) spriteRenderer.sprite = spriteFound;
                    Color hintColor = (sceneHandle != null) ? sceneHandle.HintDogColor : new Color32(93, 251, 168, 255);
                    spriteRenderer.color = tintDogOnHint ? hintColor : Color.white;
                    spriteRenderer.sortingOrder = originalSortingOrder; // คืนค่า Order ปกติ
                }
                if (dogCollider != null) dogCollider.enabled = true;
                StartHintEffect();
                break;

            case DogState.Found:
                StopHintEffect();
                // เปลี่ยนเป็นภาพ B และคง Collider ไว้เผื่อคลิกเด้งดึ๋งเล่น
                //เพิ่ม realDog
                if (realDog)
                {
                    // ปิด Collider ทันทีกันกดซ้ำ
                    if (dogCollider != null) dogCollider.enabled = false;

                    if (spriteRenderer != null)
                    {
                        spriteRenderer.enabled = true;
                        if (spriteFound != null) spriteRenderer.sprite = spriteFound;
                        spriteRenderer.color = GetFoundColor();
                        spriteRenderer.sortingOrder = 500; // 🌟 ดันเลเยอร์ให้ลอยเหนือฉาก
                        float fadeTime = 1.0f;

                        StartCoroutine(FadeOutAndHideRoutine(fadeTime));
                    }
                }
                else
                {
                    //เปลี่ยนเป็นภาพ B และคง Collider ไว้เผื่อคลิกเด้งดึ๋งเล่น
                    if (spriteRenderer != null)
                    {
                        spriteRenderer.enabled = true;
                        if (spriteFound != null) spriteRenderer.sprite = spriteFound;
                        spriteRenderer.color = GetFoundColor();
                        spriteRenderer.sortingOrder = 500; // 🌟 ดันเลเยอร์ให้ลอยเหนือฉาก
                    }
                    if (dogCollider != null) dogCollider.enabled = true;
                    // สั่งปลดล็อคสิ่งกีดขวาง (อันนี้ต้องทำทั้งคู่ เลยเอาไว้นอก if-else)
                    if (blockingObstacle != null) blockingObstacle.DoneState();
                }
                break;
        }
    }

    // ฟังก์ชันนี้เอาไว้ให้ปุ่ม หรือ ของกีดขวาง (ClickObject) สั่งเรียกใช้เพื่อเปิดเผยตัวหมา
    public void RevealDog()
    {
        if (currentState == DogState.Hidden)
        {
            ChangeState(DogState.Visible);
        }
    }

    protected override void OnMouseDown()
    {
        if (!Gamemanager.Instance.isStateGamePlay()) return;

        // ถ้าซ่อนอยู่ ให้ข้ามการคลิกไปเลย ไม่ให้ทำอะไรทั้งสิ้น
        if (currentState == DogState.Hidden) return;

        base.OnMouseDown();

        // 🌟 ทำอนิเมชันเด้งดึ๋งเฉพาะเมื่อเปิดใช้งาน (ค่าเริ่มต้น false = สลับรูปทันที ไม่มีอนิเมชันขยาย)
        if (enablePopAnimation)
        {
            if (!isPopping)
            {
                StopAllCoroutines();
                StartCoroutine(PopRoutine());
            }
        }
        else
        {
            transform.localScale = originalScale;
        }

        // ========================================================
        //  แยกระหว่าง "ด่านบอส" กับ "ด่านปกติ"
        // ========================================================
        BossMatchManager bossManager = FindObjectOfType<BossMatchManager>();

        if (bossManager != null)
        {
            // ---  โหมดด่านบอส (จับคู่มินิเกม) ---
            // ส่งตัวเองไปให้กรรมการเช็ค id จับคู่เลย ไม่ต้องเปลี่ยน State เอง
            bossManager.SelectDog(this);
        }
        else
        {
            // ---  โหมดด่านปกติ (หาของธรรมดา) ---
            if (currentState == DogState.Visible || currentState == DogState.Hint)
            {
                // เพิ่งหาเจอครั้งแรก
                if (realDog && SoundManager.Instance != null)
                {
                    SoundManager.Instance.PlayOnClickRealDogSound();
                }
                sceneHandle.AddFoundDog(this);
                ChangeState(DogState.Found); // เปลี่ยนสถานะเป็นหาเจอแล้ว
                onComplete?.Invoke();
            }
        }
    }

    public void OnReset()
    {
        StopHintEffect();
        ChangeState(startState);
        transform.localScale = originalScale;
    }

    private void OnDisable()
    {
        StopHintEffect();
    }

    private Sprite[] GetHintEffectSprites()
    {
        if (hintEffectSprites != null && hintEffectSprites.Length > 0 && hintEffectSprites[0] != null)
        {
            return hintEffectSprites;
        }

        if (defaultHintSprites == null || defaultHintSprites.Length == 0 || defaultHintSprites[0] == null)
        {
            defaultHintSprites = Resources.LoadAll<Sprite>("snack_effect");
            if (defaultHintSprites == null || defaultHintSprites.Length == 0)
            {
                // ลองโหลดเรียงตามชื่อทีละรูป 1-8
                List<Sprite> loaded = new List<Sprite>();
                for (int i = 1; i <= 8; i++)
                {
                    Sprite s = Resources.Load<Sprite>($"snack_effect/snack-effect_highlight_{i}");
                    if (s != null) loaded.Add(s);
                }
                if (loaded.Count > 0) defaultHintSprites = loaded.ToArray();
            }

            if (defaultHintSprites != null && defaultHintSprites.Length > 0)
            {
                System.Array.Sort(defaultHintSprites, (a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));
            }
        }

        return defaultHintSprites;
    }

    private void StartHintEffect()
    {
        Sprite[] sprites = GetHintEffectSprites();
        if (sprites == null || sprites.Length == 0)
        {
            Debug.LogWarning("⚠️ ไม่พบรูปเอฟเฟกต์ Snack ใน Resources/snack_effect");
            return;
        }

        if (hintEffectObject == null)
        {
            hintEffectObject = new GameObject("SnackHintEffect");
            hintEffectObject.transform.SetParent(transform, false);
            hintEffectRenderer = hintEffectObject.AddComponent<SpriteRenderer>();
            hintCircleEffect = hintEffectObject.AddComponent<HintCircleEffect>();
        }

        float dogSize = 1.5f;
        if (spriteRenderer != null)
        {
            Vector3 centerOffset = transform.InverseTransformPoint(spriteRenderer.bounds.center);
            hintEffectObject.transform.localPosition = new Vector3(centerOffset.x, centerOffset.y, 0f);
            hintEffectRenderer.sortingLayerID = spriteRenderer.sortingLayerID;

            int baseOrder = spriteRenderer.sortingOrder;
            if (blockingObstacle != null)
            {
                var obsRenderers = blockingObstacle.GetComponentsInChildren<SpriteRenderer>(true);
                foreach (var r in obsRenderers)
                {
                    if (r != null) baseOrder = Mathf.Max(baseOrder, r.sortingOrder);
                }
            }
            hintEffectRenderer.sortingOrder = baseOrder + 10;

            if (spriteRenderer.sprite != null)
            {
                dogSize = Mathf.Max(spriteRenderer.bounds.size.x, spriteRenderer.bounds.size.y);
            }
        }
        else
        {
            hintEffectObject.transform.localPosition = Vector3.zero;
        }

        // วงแหวนในภาพขนาด ~1.72 world units ให้ขยายกว้างกว่าตัวหมา 1.35 เท่าเป็นอย่างน้อย
        float targetEffectSize = Mathf.Max(dogSize * 1.35f, 2.2f) * hintEffectScale;
        float baseRingSize = 1.72f;
        float finalWorldScale = targetEffectSize / baseRingSize;
        float parentScale = transform.lossyScale.x != 0 ? Mathf.Abs(transform.lossyScale.x) : 1f;

        Color hintColor = (sceneHandle != null) ? sceneHandle.HintDogColor : new Color32(93, 251, 168, 255);
        if (hintEffectRenderer != null)
        {
            hintEffectRenderer.color = hintColor;
        }

        hintEffectObject.transform.localScale = Vector3.one * (finalWorldScale / parentScale);
        hintCircleEffect.Play(sprites, hintAnimationFPS);
    }

    private void StopHintEffect()
    {
        if (hintCircleEffect != null)
        {
            hintCircleEffect.Stop();
        }
    }

    public void OnHint()
    {
        // จะโชว์คำใบ้ได้ ก็ต่อเมื่อหมายังไม่ถูกหาเจอ
        if (currentState != DogState.Found)
        {
            ChangeState(DogState.Hint);

            // ส่งสัญญาณไฟคำใบ้ไปที่สิ่งกีดขวางด้วย (ถ้ามีสิ่งกีดขวางบังอยู่)
            if (blockingObstacle != null)
            {
                blockingObstacle.OnHint();
            }
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (Application.isPlaying) return;

        // Draw a small sphere at the pivot to verify Gizmos are enabled
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 0.1f);

        string spriteName = (spriteRenderer != null && spriteRenderer.sprite != null) ? spriteRenderer.sprite.name : "No Sprite";
        string labelText = $"Dog: {id}\n({spriteName})";

        // Use a simpler label first to ensure it displays
        UnityEditor.Handles.Label(transform.position + Vector3.up * 0.5f, labelText);
    }

    private void OnDrawGizmosSelected()
    {
        OnDrawGizmos();
    }

    private Sprite originalSpriteBeforeAlt;
    private bool isAltTesting = false;

    private void Update()
    {
        if (!Application.isPlaying) return;

        // เช็คว่ากดปุ่ม Alt ซ้ายหรือขวาค้างไว้หรือไม่
        bool isAltHeld = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);

        if (isAltHeld && !isAltTesting)
        {
            // จังหวะเริ่มกด Alt: บันทึกภาพปัจจุบันและสลับเป็นภาพ Found เพื่อเทสความตรง
            if (spriteRenderer != null && spriteFound != null)
            {
                originalSpriteBeforeAlt = spriteRenderer.sprite;
                spriteRenderer.sprite = spriteFound;
                spriteRenderer.color = GetFoundColor();
                isAltTesting = true;
            }
        }
        else if (!isAltHeld && isAltTesting)
        {
            // จังหวะปล่อย Alt: คืนค่าสถานะปัจจุบันกลับไป
            isAltTesting = false;
            ChangeState(currentState); 
        }
    }

    // --- ส่วนที่เพิ่มใหม่: ระบบดักฟังปุ่ม Alt ในหน้า Scene (ไม่ต้องกด Play) ---
    [UnityEditor.InitializeOnLoadMethod]
    private static void HookAltKeyInEditor()
    {
        UnityEditor.SceneView.duringSceneGui += (sceneView) =>
        {
            Event e = Event.current;
            if (e == null) return;

            // ถ้ามีการกด Alt ค้างไว้
            if (e.alt)
            {
                Dog[] allDogs = GameObject.FindObjectsOfType<Dog>();
                foreach (var dog in allDogs)
                {
                    if (dog.spriteRenderer != null && dog.spriteFound != null)
                    {
                        if (dog.spriteRenderer.sprite != dog.spriteFound)
                        {
                            dog.spriteRenderer.sprite = dog.spriteFound;
                            dog.spriteRenderer.color = dog.GetFoundColor();
                        }
                    }
                }
                sceneView.Repaint();
            }
            // ถ้าปล่อย Alt และไม่ได้รันเกม ให้คืนค่ากลับ
            else if (!Application.isPlaying && (e.type == EventType.MouseMove || e.type == EventType.KeyUp))
            {
                Dog[] allDogs = GameObject.FindObjectsOfType<Dog>();
                foreach (var dog in allDogs)
                {
                    if (dog.spriteRenderer != null)
                    {
                        Sprite target = (dog.startState == DogState.Found) ? dog.spriteFound : dog.spriteNotFound;
                        if (dog.spriteRenderer.sprite != target)
                        {
                            dog.spriteRenderer.sprite = target;
                            dog.spriteRenderer.color = (dog.startState == DogState.Found) ? dog.GetFoundColor() : Color.white;
                        }
                    }
                }
                sceneView.Repaint();
            }
        };
    }
#endif


    private System.Collections.IEnumerator PopRoutine()
    {
        isPopping = true; // 🌟 ล็อคไว้กันคลิกรัวๆ
        Vector3 popScale = originalScale * 1.3f;
        float popSpeed = 20f;

        while (Vector3.Distance(transform.localScale, popScale) > 0.01f)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, popScale, Time.deltaTime * popSpeed);
            yield return null;
        }

        while (Vector3.Distance(transform.localScale, originalScale) > 0.01f)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, originalScale, Time.deltaTime * popSpeed);
            yield return null;
        }

        transform.localScale = originalScale;
        isPopping = false; // 🌟 ปลดล็อค
    }

    private IEnumerator FadeOutAndHideRoutine(float duration)
    {
        if (spriteRenderer == null) yield break;
        Color startColor = spriteRenderer.color;
        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;
            float currentAlpha = Mathf.Lerp(startColor.a, 0f, time / duration);
            spriteRenderer.color = new Color(startColor.r, startColor.g, startColor.b, currentAlpha);
            yield return null;
        }

        spriteRenderer.color = new Color(startColor.r, startColor.g, startColor.b, 0f);
        spriteRenderer.enabled = false;

        if (blockingObstacle != null) blockingObstacle.DoneState();
    }
}