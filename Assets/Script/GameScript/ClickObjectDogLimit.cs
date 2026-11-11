using UnityEngine;

public class ClickObjectDogLimit : ClickObject
{
    [Header("Dog Limit Lock")]
    [Tooltip("จำนวนหมาที่ต้องหาให้เจอในฉากก่อนจึงจะคลิกได้")]
    public int requiredDogsLimit = 40;

    [Header("Dog Limit UI")]
    [Tooltip("ใส่ TextMeshPro สำหรับแสดงจำนวนหมาที่เหลือ (เช่น 40) ณ จุดเกต")]
    public TMPro.TextMeshPro dogLimitTxt;

    [Tooltip("ใส่ GameObject รูปภาพพื้นหลัง (BG) ของตัวเลขเพื่อเปิด/ปิดพร้อมกัน")]
    public GameObject dogLimitBG;

    [Header("Sorting Settings")]
    [Tooltip("Sorting Order ขั้นต่ำของ DogLimit BG และ Text เพื่อไม่ให้ถูกฟิล์มสีของฉาก (Scene Gradient Film ที่มี SortingOrder = 4) ย้อมทับ")]
    public int minSortingOrder = 199;

    private void Update()
    {
        UpdateDogLimitUI();
    }

    protected override void Start()
    {
        base.Start();

        // 🌟 ตั้งค่า Sorting Layer และ Sorting Order ให้ DogLimit BG และ Text
        // ให้อยู่ด้านหน้าของสิ่งกีดขวาง และอยู่เหนือแผ่นฟิล์ม Scene Gradient Film (ซึ่งอยู่ที่ sortingOrder = 4)
        // เพื่อป้องกันไม่ให้ฟิล์มสี Multiply ของฉากมาย้อมสีขอบสีขาวให้กลายเป็นสีหม่น
        int bgOrder = minSortingOrder;
        if (dogLimitBG != null)
        {
            SpriteRenderer bgRenderer = dogLimitBG.GetComponent<SpriteRenderer>();
            if (bgRenderer != null)
            {
                if (spriteRenderer != null)
                {
                    bgRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
                }
                if (bgRenderer.sortingOrder < minSortingOrder)
                {
                    bgRenderer.sortingOrder = minSortingOrder;
                }
                bgOrder = bgRenderer.sortingOrder;
            }
        }

        if (dogLimitTxt != null)
        {
            MeshRenderer meshRenderer = dogLimitTxt.GetComponent<MeshRenderer>();
            UnityEngine.Rendering.SortingGroup sortingGroup = dogLimitTxt.GetComponent<UnityEngine.Rendering.SortingGroup>();

            int textOrder = Mathf.Max(bgOrder + 1, minSortingOrder + 1);

            if (sortingGroup != null)
            {
                if (spriteRenderer != null) sortingGroup.sortingLayerID = spriteRenderer.sortingLayerID;
                if (sortingGroup.sortingOrder <= bgOrder) sortingGroup.sortingOrder = textOrder;
            }

            if (meshRenderer != null)
            {
                if (spriteRenderer != null) meshRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
                if (meshRenderer.sortingOrder <= bgOrder) meshRenderer.sortingOrder = textOrder;
            }
        }
    }

    private void UpdateDogLimitUI()
    {
        bool showUI = false;
        int remaining = 0;

        // 🌟 เช็คว่ายังไม่เคลียร์ และซีนปัจจุบันมีข้อมูลหมาที่ต้องการ
        if (currentState != ObstacleState.Done && gameObject.activeInHierarchy && requiredDogsLimit > 0)
        {
            if (Gamemanager.Instance != null && Gamemanager.Instance.currentZone != null)
            {
                SceneHandle currentScene = Gamemanager.Instance.currentZone.currentScene;
                if (currentScene != null)
                {
                    int currentFound = currentScene.foundDogs.Count;
                    remaining = requiredDogsLimit - currentFound;
                    if (remaining > 0)
                    {
                        showUI = true;
                    }
                }
            }
        }

        // 🌟 จัดการเปิด/ปิด Text
        if (dogLimitTxt != null)
        {
            if (showUI)
            {
                dogLimitTxt.text = remaining.ToString();
                dogLimitTxt.gameObject.SetActive(true);
            }
            else
            {
                dogLimitTxt.gameObject.SetActive(false);
            }
        }

        // 🌟 จัดการเปิด/ปิด BG
        if (dogLimitBG != null)
        {
            dogLimitBG.SetActive(showUI);
        }
    }

    protected override void OnMouseDown()
    {
        if (!Gamemanager.Instance.isStateGamePlay())
        {
            return;
        }

        // 🌟 1. เช็คจำนวน Corgi ในฉาก
        if (requiredDogsLimit > 0)
        {
            SceneHandle currentScene = Gamemanager.Instance.currentZone.currentScene;
            if (currentScene != null && currentScene.foundDogs.Count < requiredDogsLimit)
            {
                onFail?.Invoke();
                // 🌟 หากหา Corgi ในฉากยังไม่ครบกำหนด แสดงกล่องข้อความโต้ตอบ
                UIManager.Instance.ShowDialog("dialog_need_more_dogs");
                return;
            }
        }

        // 🌟 2. ถ้าผ่านเงื่อนไข Corgi ครบแล้ว ให้ทำคำสั่งไขกุญแจ/คลิก ของตัวแม่ปกติ
        base.OnMouseDown();
    }
}
