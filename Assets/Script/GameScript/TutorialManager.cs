using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class TutorialManager : MonoBehaviour
{
    private GameObject darkOverlay;
    [Header("ปุ่มเป้าหมาย (กำหนดจาก Inspector หรือค้นหาเอง)")]
    public GameObject bagBtn;
    public GameObject htpBtn;
    [Header("ตั้งค่า Effect (รูปภาพแอนิเมชัน)")]
    public Sprite[] tutorialEffectSprites;
    public float effectFrameDuration = 0.05f;
    [Range(0.5f, 4f)]
    public float effectScaleMultiplier = 1.35f; // ขนาดของ Effect เทียบกับปุ่ม

    private static TutorialManager instance;

    // ── บันทึก hierarchy เดิมของ bagBtn ──────────────────────────────
    private Transform originalBagParent;
    private int originalBagIndex;

    // ── บันทึก hierarchy และตำแหน่งเดิมของ htpBtn ───────────────────
    private Transform originalHtpParent;
    private int originalHtpIndex;
    private Vector2 originalHtpPos;

    private string currentSortingLayer = "Default";
    private Coroutine activeEffectCoroutine;
    private RectTransform currentEffectRect;
    private RectTransform currentTargetRect;

    private static Sprite[] cachedSprites;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }

        CheckAndLoadSprites();
    }

    private void Start()
    {
        CheckAndLoadSprites();
    }

    public void CheckAndLoadSprites()
    {
        if (tutorialEffectSprites != null && tutorialEffectSprites.Length > 0 && tutorialEffectSprites[0] != null)
        {
            cachedSprites = tutorialEffectSprites;
        }
        else if (cachedSprites != null && cachedSprites.Length > 0 && cachedSprites[0] != null)
        {
            tutorialEffectSprites = cachedSprites;
        }
        else
        {
            // Fallback load จาก Resources หากสร้าง component ขึ้นมาใหม่หลัง Reset Progress
            Sprite[] loaded = new Sprite[4];
            bool hasAny = false;
            for (int i = 1; i <= 4; i++)
            {
                loaded[i - 1] = Resources.Load<Sprite>($"tutorial_effect/click effect_found_{i}");
                if (loaded[i - 1] != null) hasAny = true;
            }
            if (hasAny)
            {
                tutorialEffectSprites = loaded;
                cachedSprites = loaded;
            }
        }
    }

    private void LateUpdate()
    {
        // ช่วยให้อัปเดตขนาดของเอฟเฟกต์ได้แบบ Real-time ทันทีเมื่อผู้เล่นหรือ Dev ปรับค่า effectScaleMultiplier ใน Inspector
        if (currentEffectRect != null && currentTargetRect != null)
        {
            UpdateEffectSize(currentEffectRect, currentTargetRect);
        }
    }

    private void UpdateEffectSize(RectTransform effectRect, RectTransform targetRect)
    {
        if (effectRect == null || targetRect == null) return;
        float baseSize = Mathf.Max(targetRect.rect.width, targetRect.rect.height);
        float mult = Mathf.Max(0.1f, effectScaleMultiplier);
        float effectDimension = baseSize * mult;
        
        if (Mathf.Abs(effectRect.sizeDelta.x - effectDimension) > 0.01f || Mathf.Abs(effectRect.sizeDelta.y - effectDimension) > 0.01f)
        {
            effectRect.sizeDelta = new Vector2(effectDimension, effectDimension);
        }
        effectRect.anchoredPosition = Vector2.zero;
        effectRect.localScale = Vector3.one;
    }

    // ── รัน Tutorial อัตโนมัติเมื่อโหลด scene Tibet / Jordan ─────────
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) =>
        {
            string sceneName = scene.name.ToLower();
            if (sceneName.Contains("tibet") || sceneName.Contains("jordan"))
            {
                // ลองหาตัวที่มีอยู่ใน Scene (ที่คุณตั้งค่าไว้ใน Inspector)
                if (instance == null)
                {
                    instance = Object.FindObjectOfType<TutorialManager>();
                }
                
                // ถ้ายังไม่มี ค่อยสร้างใหม่
                if (instance == null)
                {
                    GameObject go = new GameObject("TutorialManager");
                    instance = go.AddComponent<TutorialManager>();
                }
                
                // ถ้ามีรันอยู่แล้ว ให้หยุดก่อน
                instance.StopAllCoroutines();
                instance.StartCoroutine(instance.TutorialFlow());
            }
        };
    }

    // ── ค้นหา Button ที่ Active อยู่ใน scene ────────────────────────
    private GameObject FindButtonByName(string keyword)
    {
        Button[] allButtons = Resources.FindObjectsOfTypeAll<Button>();
        foreach (Button btn in allButtons)
        {
            if (btn.gameObject.scene.name == null) continue; // ข้าม Prefab ที่ยังไม่ได้ instantiate
            if (btn.gameObject.name.ToLower().Contains(keyword)) return btn.gameObject;
        }
        return null;
    }

    // ── ค้นหา Object ที่ Inactive ก็ได้ ─────────────────────────────
    private GameObject FindInactiveObjectByName(string keyword)
    {
        Transform[] allTransforms = Resources.FindObjectsOfTypeAll<Transform>();
        foreach (Transform t in allTransforms)
        {
            if (t.gameObject.scene.name == null) continue;
            if (t.name.ToLower().Contains(keyword)) return t.gameObject;
        }
        return null;
    }

    // ── สร้าง Dark Overlay Canvas ────────────────────────────────────
    private void CreateOverlay(GameObject referenceBtn)
    {
        darkOverlay = new GameObject("Tutorial_DarkOverlay");

        Canvas rootCanvas = referenceBtn.GetComponentInParent<Canvas>();
        if (rootCanvas != null)
        {
            darkOverlay.transform.SetParent(rootCanvas.rootCanvas.transform, false);
            currentSortingLayer = rootCanvas.rootCanvas.sortingLayerName;
        }

        Canvas darkCanvas = darkOverlay.AddComponent<Canvas>();
        darkCanvas.overrideSorting = true;
        darkCanvas.sortingLayerName = currentSortingLayer;
        darkCanvas.sortingOrder = 1000;

        darkOverlay.AddComponent<GraphicRaycaster>();

        Image darkImage = darkOverlay.AddComponent<Image>();
        darkImage.color = new Color(0, 0, 0, 0.95f);

        RectTransform rect = darkOverlay.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;

        darkOverlay.SetActive(false);
    }

    // ── Tutorial Flow หลัก ───────────────────────────────────────────
    private IEnumerator TutorialFlow()
    {
        // โหลด Sprites สำรองทันทีเพื่อความชัวร์ (กรณีเพิ่ง Reset Progress)
        CheckAndLoadSprites();

        // รอให้ UI เริ่มต้นสักนิดก่อนหาปุ่ม
        yield return new WaitForSeconds(0.1f);

        // ตรวจสอบให้แน่ใจว่าหน้าต่างหนังสือและ How to play ปิดสนิทอยู่ตอนเริ่มฉาก
        if (Gamemanager.Instance != null && Gamemanager.Instance.uiIngame != null && Gamemanager.Instance.uiIngame.panelPopUpManager != null)
        {
            var popups = Gamemanager.Instance.uiIngame.panelPopUpManager;
            if (popups.Inventory != null && popups.Inventory.gameObject.activeSelf) popups.Inventory.gameObject.SetActive(false);
            if (popups.Howtoplay != null && popups.Howtoplay.gameObject.activeSelf) popups.Howtoplay.gameObject.SetActive(false);
        }

        // หาปุ่ม Inventory และ HTP
        bagBtn = FindButtonByName("inventory");
        htpBtn = FindButtonByName("how to") ?? FindButtonByName("htpbtn");

        // 🌟 ปิด Effect ที่อาจจะถูกเปิดค้างไว้ใน Editor ตั้งแต่แรกให้หมดก่อน
        if (bagBtn != null)
        {
            Transform bagFx = bagBtn.transform.Find("TutorialEffect");
            if (bagFx != null) bagFx.gameObject.SetActive(false);
        }
        if (htpBtn != null)
        {
            Transform htpFx = htpBtn.transform.Find("TutorialEffect");
            if (htpFx != null) htpFx.gameObject.SetActive(false);

            if (htpBtn.transform.parent != null)
            {
                Transform parentFx = htpBtn.transform.parent.Find("TutorialEffect");
                if (parentFx != null) parentFx.gameObject.SetActive(false);
            }
        }

        // ข้ามถ้าทำ tutorial ไปแล้ว (ไม่ออกคำสั่งทำลาย Component เพื่อให้กด Reset แล้วเล่นใหม่ได้)
        if (Gamemanager.Instance != null && Gamemanager.Instance.currentSaveData != null)
        {
            if (Gamemanager.Instance.currentSaveData.hasCompletedTutorial)
            {
                yield break;
            }
        }

        yield return new WaitForSeconds(1.4f); // รอให้ UI โหลดครบตามเวลาเดิม

        // หา hand pointer objects (อาจ inactive อยู่)
        GameObject invHand = FindInactiveObjectByName("inv_hand");
        GameObject htpHand = FindInactiveObjectByName("htp_hand");

        // ซ่อน hand ทั้งคู่ก่อนเริ่ม เผื่อมี state เก่าค้างใน scene
        if (invHand != null) invHand.SetActive(false);
        if (htpHand != null) htpHand.SetActive(false);

        if (bagBtn == null)
        {
            Debug.LogWarning("[TutorialManager] หาปุ่มกระเป๋าไม่เจอ ยกเลิกการสอน");
            yield break;
        }

        // สร้าง Dark Overlay
        CreateOverlay(bagBtn);
        darkOverlay.SetActive(true);

        // ================= STEP 1: กดปุ่มกระเป๋า =================

        // ยกปุ่มกระเป๋าของจริงให้ทะลุจอดำขึ้นมา
        yield return StartCoroutine(ElevateUI(bagBtn));

        // แสดง hand pointer ชี้ปุ่มกระเป๋าตามทิศทางและจังหวะจิ้ม
        Vector2 invHandStartPos = Vector2.zero;
        Vector3 invHandStartScale = Vector3.one;
        Coroutine invHandPointCoroutine = null;
        if (invHand != null) 
        {
            invHand.SetActive(true);
            invHandStartPos = invHand.GetComponent<RectTransform>().anchoredPosition;
            invHandStartScale = invHand.transform.localScale;
            invHandPointCoroutine = StartCoroutine(HandPointAnimation(invHand, invHandStartPos, bagBtn.transform.position));
        }

        // รอจนกว่า Inventory จะเปิดขึ้นมา
        while (Gamemanager.Instance.uiIngame.panelPopUpManager.Inventory == null ||
               !Gamemanager.Instance.uiIngame.panelPopUpManager.Inventory.gameObject.activeSelf)
        {
            yield return null;
        }

        // ซ่อน hand และคืนปุ่มกระเป๋ากลับไปเหมือนเดิม
        if (invHand != null) 
        {
            if (invHandPointCoroutine != null) StopCoroutine(invHandPointCoroutine);
            invHand.GetComponent<RectTransform>().anchoredPosition = invHandStartPos;
            invHand.transform.localScale = invHandStartScale;
            ScalePingPong spp = invHand.GetComponent<ScalePingPong>();
            if (spp != null) spp.enabled = true;
            invHand.SetActive(false);
        }
        RestoreUI(bagBtn);

        // ================= STEP 2: กดปุ่ม How to play =================

        // รอให้แอนิเมชันเปิดหน้าหนังสือ (ScaleUpOnStart ใช้เวลา 0.7s) เล่นจบและนิ่งสนิทก่อน
        yield return new WaitForSeconds(0.75f);

        htpBtn = FindButtonByName("how to") ?? FindButtonByName("htpbtn");
        if (htpBtn == null)
        {
            Debug.LogWarning("[TutorialManager] หาปุ่ม How to play ไม่เจอ");
            yield break;
        }

        // ยกปุ่ม HTP ของจริงให้ทะลุจอดำขึ้นมา
        yield return StartCoroutine(ElevateUI(htpBtn));

        // แสดง hand pointer ชี้ปุ่ม HTP แบบนุ่มนวล
        Vector2 htpHandStartPos = Vector2.zero;
        Vector3 htpHandStartScale = Vector3.one;
        Coroutine htpHandPointCoroutine = null;
        if (htpHand != null) 
        {
            htpHandStartPos = htpHand.GetComponent<RectTransform>().anchoredPosition;
            htpHandStartScale = htpHand.transform.localScale;
            yield return StartCoroutine(SmoothShowHand(htpHand));
            htpHandPointCoroutine = StartCoroutine(HandPointAnimation(htpHand, htpHandStartPos, htpBtn.transform.position));
        }

        // รอจนกว่าหน้าต่าง How to play จะเปิดขึ้นมา
        while (Gamemanager.Instance.uiIngame.panelPopUpManager.Howtoplay == null ||
               !Gamemanager.Instance.uiIngame.panelPopUpManager.Howtoplay.gameObject.activeSelf)
        {
            yield return null;
        }

        // ซ่อน hand และคืนปุ่ม HTP กลับไปเหมือนเดิม
        if (htpHand != null) 
        {
            if (htpHandPointCoroutine != null) StopCoroutine(htpHandPointCoroutine);
            htpHand.GetComponent<RectTransform>().anchoredPosition = htpHandStartPos;
            htpHand.transform.localScale = htpHandStartScale;
            ScalePingPong spp = htpHand.GetComponent<ScalePingPong>();
            if (spp != null) spp.enabled = true;
            StartCoroutine(SmoothHideHand(htpHand)); // ไม่ต้อง yield return
        }
        RestoreUI(htpBtn);

        // ================= STEP 3: อ่านและปิด How to play =================

        // 🌟 จอดำของ Tutorial จะ FadeOut ค่อยๆ จางหายไปพร้อมกับจอดำของ HTP ที่กำลัง FadeIn พอดี
        // ป้องกันไม่ให้สีดำมันซ้อนกันจนเข้มเกินไป
        Image darkImage = darkOverlay.GetComponent<Image>();
        if (darkImage != null)
        {
            darkImage.raycastTarget = false; // 🌟 ปิดการบล็อกคลิก เพื่อให้กดปุ่มปิด How to play ได้
            StartCoroutine(darkImage.FadeOut(0.25f)); // ใช้เวลา 0.25s เท่ากับที่ HTP เฟดเข้า
        }

        // รอจนกว่าผู้เล่นจะกดปิด How to play ด้วยตัวเอง
        while (Gamemanager.Instance.uiIngame.panelPopUpManager.Howtoplay != null &&
               Gamemanager.Instance.uiIngame.panelPopUpManager.Howtoplay.gameObject.activeSelf)
        {
            yield return null;
        }

        // ปิดจอดำทิ้งไปเลย
        darkOverlay.SetActive(false);

        // ================= จบการสอน =================

        // บันทึกว่าทำ tutorial เสร็จแล้ว
        if (Gamemanager.Instance != null && Gamemanager.Instance.currentSaveData != null)
        {
            Gamemanager.Instance.currentSaveData.hasCompletedTutorial = true;
            Gamemanager.Instance.AutoSaveProgress();
        }

        if (darkOverlay != null)
        {
            Destroy(darkOverlay);
        }

        // เก็บ Component บน Gamemanager ไว้ ห้าม Destroy เพื่อให้เมื่อ Reset Progress ใน Option แล้วกลับมาเล่นใหม่ได้ปกติ
        yield break;
    }

    // ── ยกปุ่มให้ทะลุจอดำ (ย้าย Parent ชั่วคราว) ────────────────────
    // หลังย้ายแล้ว localPosition จะเปลี่ยน จึงต้อง update ตำแหน่ง hover ด้วย
    private IEnumerator ElevateUI(GameObject target)
    {
        if (target == null || darkOverlay == null) yield break;

        // 🌟 ถ้านี่คือปุ่ม How to play และถูกคลุมด้วย Empty Object (Mask) 
        // เราจะทำการยกตัวคลุม (Parent) ขึ้นมาแทน เพื่อให้ Mask ยังทำงานอยู่
        GameObject objectToElevate = target;
        if (target.name.ToLower().Contains("how to") || target.name.ToLower().Contains("htp"))
        {
            // เช็คว่า Parent ของปุ่ม ไม่ใช่ Book/Canvas โดยตรง (เช่นชื่อมีคำว่า Mask หรือเป็น Empty Object ที่เพิ่งสร้าง)
            // คุณสามารถตั้งชื่อ Empty object ว่า "HTPMask" ได้
            if (target.transform.parent != null)
            {
                objectToElevate = target.transform.parent.gameObject;
            }
        }

        // 1. จำ hierarchy เดิมไว้
        if (target.name.ToLower().Contains("inventory"))
        {
            originalBagParent = objectToElevate.transform.parent;
            originalBagIndex = objectToElevate.transform.GetSiblingIndex();
        }
        else if (target.name.ToLower().Contains("how to") || target.name.ToLower().Contains("htp"))
        {
            originalHtpParent = objectToElevate.transform.parent;
            originalHtpIndex = objectToElevate.transform.GetSiblingIndex();

            RectTransform rect = objectToElevate.GetComponent<RectTransform>();
            if (rect != null)
            {
                originalHtpPos = rect.anchoredPosition;
            }
        }

        // 2. จำตำแหน่ง World เดิม และย้าย Object มาเป็นลูกของ darkOverlay (รักษาสเกลและพิกัดบนจอให้อยู่ตำแหน่งเดิมเป๊ะ ไม่กระตุกหรือขยับ)
        Vector3 worldPos = objectToElevate.transform.position;
        objectToElevate.transform.SetParent(darkOverlay.transform, true);
        objectToElevate.transform.position = worldPos;

        // 3. วาดทับจอดำ
        objectToElevate.transform.SetAsLastSibling();

        // 4. รอ 1 frame
        yield return null;

        // 5. Update originalPosition ของ hover
        ButtonHoverEffect hover = target.GetComponent<ButtonHoverEffect>();
        if (hover != null)
        {
            hover.UpdateOriginalPosition();
        }

        // 🌟 เอฟเฟกต์เด้งป๊อปอัพ (Ultrasmooth Pop) - เล่นเฉพาะปุ่มกระเป๋าเท่านั้น (ปุ่ม HTP ให้อยู่นิ่งกับที่ ไม่เด้งขึ้นมา)
        bool isHtp = target.name.ToLower().Contains("how to") || target.name.ToLower().Contains("htp");
        if (!isHtp)
        {
            StartCoroutine(PopScaleEffect(objectToElevate.transform, objectToElevate.transform.localScale));
        }
        else
        {
            objectToElevate.transform.localScale = Vector3.one;
        }

        // 🌟 เริ่มเล่น Effect (Frame-by-frame) วนซ้ำ
        // โดยจะหา Object ลูกที่ชื่อ "TutorialEffect" ที่คุณสร้างรอไว้ใน Editor
        Transform effectChild = objectToElevate.transform.Find("TutorialEffect");
        if (effectChild != null && tutorialEffectSprites != null && tutorialEffectSprites.Length > 0)
        {
            effectChild.gameObject.SetActive(true);
            
            // 🌟 จัดตำแหน่งและขนาดให้สมส่วน (Square) ตามขนาดปุ่ม เพื่อป้องกันภาพเบลอ ยืด หรือบี้ออกข้าง
            RectTransform effectRect = effectChild.GetComponent<RectTransform>();
            RectTransform targetRect = objectToElevate.GetComponent<RectTransform>();
            if (effectRect != null && targetRect != null)
            {
                currentEffectRect = effectRect;
                currentTargetRect = targetRect;
                UpdateEffectSize(effectRect, targetRect);
                effectRect.SetAsLastSibling();
            }

            Image effectImg = effectChild.GetComponent<Image>();
            if (effectImg == null)
            {
                effectImg = effectChild.gameObject.AddComponent<Image>();
                effectImg.raycastTarget = false;
            }
            effectImg.preserveAspect = true;

            if (activeEffectCoroutine != null) StopCoroutine(activeEffectCoroutine);
            activeEffectCoroutine = StartCoroutine(SpriteAnimationEffect(effectImg));
        }

        Debug.Log($"[TutorialManager] ยก {objectToElevate.name} ขึ้นบนจอดำสำเร็จ!");
    }

    // ── คืนปุ่มกลับ hierarchy เดิม ───────────────────────────────────
    private void RestoreUI(GameObject target)
    {
        currentEffectRect = null;
        currentTargetRect = null;
        if (target == null) return;

        // หา Parent หลักที่ถูกยกขึ้นมา (ถ้ามีการครอบ Mask)
        GameObject objectToRestore = target;
        if (target.transform.parent != null && target.transform.parent.gameObject != darkOverlay)
        {
            objectToRestore = target.transform.parent.gameObject;
        }

        // 🌟 หยุด Effect ภาพแอนิเมชัน และปิด GameObject
        if (activeEffectCoroutine != null)
        {
            StopCoroutine(activeEffectCoroutine);
            activeEffectCoroutine = null;
        }
        
        Transform effectChild = objectToRestore.transform.Find("TutorialEffect");
        if (effectChild != null)
        {
            effectChild.gameObject.SetActive(false);
        }

        // คืนกลับ parent เดิม
        if (target.name.ToLower().Contains("inventory") && originalBagParent != null)
        {
            target.transform.SetParent(originalBagParent, true);
            target.transform.SetSiblingIndex(originalBagIndex);
        }
        else if ((target.name.ToLower().Contains("how to") || target.name.ToLower().Contains("htp")) && originalHtpParent != null)
        {
            objectToRestore.transform.SetParent(originalHtpParent, true);
            objectToRestore.transform.SetSiblingIndex(originalHtpIndex);

            // คืนตำแหน่ง anchoredPosition เดิมของ HTP (และ Mask ถ้ามี)
            RectTransform rect = objectToRestore.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchoredPosition = originalHtpPos;
            }
        }

        // Update originalPosition ของ hover effect ให้ตรงกับตำแหน่งหลัง restore
        ButtonHoverEffect hover = target.GetComponent<ButtonHoverEffect>();
        if (hover != null)
        {
            hover.UpdateOriginalPosition();
        }
    }

    // ── ฟังก์ชันเสริมความ Ultrasmooth ───────────────────────────────────
    private IEnumerator FadeCanvasGroup(CanvasGroup cg, float startAlpha, float targetAlpha, float duration)
    {
        if (cg == null) yield break;
        float time = 0;
        while (time < duration)
        {
            time += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, time / duration);
            cg.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
            yield return null;
        }
        cg.alpha = targetAlpha;
    }

    private IEnumerator SmoothShowHand(GameObject hand)
    {
        if (hand == null) yield break;
        hand.SetActive(true);
        CanvasGroup cg = hand.GetComponent<CanvasGroup>();
        if (cg == null) cg = hand.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        yield return StartCoroutine(FadeCanvasGroup(cg, 0f, 1f, 0.3f));
    }

    private IEnumerator SmoothHideHand(GameObject hand)
    {
        if (hand == null) yield break;
        CanvasGroup cg = hand.GetComponent<CanvasGroup>();
        if (cg == null) cg = hand.AddComponent<CanvasGroup>();
        yield return StartCoroutine(FadeCanvasGroup(cg, cg.alpha, 0f, 0.3f));
        hand.SetActive(false);
    }

    private IEnumerator HandPointAnimation(GameObject handObj, Vector2 startPos, Vector3 targetWorldPos)
    {
        RectTransform rect = handObj.GetComponent<RectTransform>();
        if (rect == null) yield break;

        // คำนวณทิศทางการชี้จากตำแหน่งมือไปยังตำแหน่งของปุ่มเป้าหมาย
        Vector2 handScreenPos = RectTransformUtility.WorldToScreenPoint(null, rect.position);
        Vector2 targetScreenPos = RectTransformUtility.WorldToScreenPoint(null, targetWorldPos);
        Vector2 pointDir = (targetScreenPos - handScreenPos).normalized;
        if (pointDir == Vector2.zero) pointDir = new Vector2(-1f, -1f).normalized;

        // ปิด ScalePingPong ชั่วคราวเพื่อป้องกันไม่ให้ความถี่การย่อขยายตีกับจังหวะการชี้
        ScalePingPong spp = handObj.GetComponent<ScalePingPong>();
        if (spp != null) spp.enabled = false;

        float cycleDuration = 0.85f; // ความยาว 1 รอบจังหวะชี้ (ประมาณ 0.85 วินาที)
        float tapDistance = 26f;     // ระยะการจิ้มชี้เข้าหาปุ่ม
        Vector3 baseScale = handObj.transform.localScale;

        while (true)
        {
            float elapsed = 0f;
            while (elapsed < cycleDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / cycleDuration);
                float moveProgress = 0f;
                float scaleBounce = 0f;

                // แบ่งเป็น 3 จังหวะ:
                // 1) 0% - 25%: พุ่งจิ้มเข้าหาปุ่มเป้าหมายอย่างฉับไว (Ease-out Poke)
                // 2) 25% - 50%: เด้งสปริงตัวกลับมาที่เดิม (Ease-in-out Recoil)
                // 3) 50% - 100%: ลอยพักจังหวะรอการจิ้มรอบใหม่ (Rest / Pause)
                if (t < 0.25f)
                {
                    float subT = t / 0.25f;
                    moveProgress = Mathf.Sin(subT * Mathf.PI * 0.5f);
                    scaleBounce = Mathf.Sin(subT * Mathf.PI * 0.5f) * 0.08f;
                }
                else if (t < 0.50f)
                {
                    float subT = (t - 0.25f) / 0.25f;
                    moveProgress = 1f - Mathf.SmoothStep(0f, 1f, subT);
                    scaleBounce = (1f - subT) * 0.08f;
                }
                else
                {
                    moveProgress = 0f;
                    scaleBounce = 0f;
                }

                rect.anchoredPosition = startPos + pointDir * (moveProgress * tapDistance);
                handObj.transform.localScale = baseScale + new Vector3(scaleBounce, scaleBounce, 0f);
                yield return null;
            }
        }
    }

    private IEnumerator PopScaleEffect(Transform target, Vector3 originalScale)
    {
        if (target == null) yield break;
        float duration = 0.2f;
        float time = 0;
        Vector3 targetScale = originalScale * 1.15f;
        
        // Scale up
        while (time < duration)
        {
            if (target == null) yield break;
            time += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, time / duration);
            target.localScale = Vector3.Lerp(originalScale, targetScale, t);
            yield return null;
        }
        
        time = 0;
        duration = 0.15f;
        // Scale back to original
        while (time < duration)
        {
            if (target == null) yield break;
            time += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, time / duration);
            target.localScale = Vector3.Lerp(targetScale, originalScale, t);
            yield return null;
        }
        if (target != null) target.localScale = originalScale;
    }

    // 🌟 Effect สลับรูปภาพไปเรื่อยๆ
    private IEnumerator SpriteAnimationEffect(Image effectImage)
    {
        int index = 0;
        while (true)
        {
            if (tutorialEffectSprites != null && tutorialEffectSprites.Length > 0)
            {
                Sprite currentSprite = tutorialEffectSprites[index];
                if (currentSprite != null)
                {
                    effectImage.sprite = currentSprite;
                    effectImage.color = Color.white; // แสดงสีปกติเมื่อมีรูป
                }
                else
                {
                    effectImage.color = new Color(1, 1, 1, 0); // ซ่อนกล่องสี่เหลี่ยมขาวถ้ายังไม่ได้ใส่รูป
                }
                
                index = (index + 1) % tutorialEffectSprites.Length;
            }
            yield return new WaitForSeconds(effectFrameDuration);
        }
    }
}
