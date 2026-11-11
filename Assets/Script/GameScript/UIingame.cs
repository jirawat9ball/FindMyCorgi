using UnityEngine;
using TMPro;
using UnityEngine.UI;
public class UIingame : MonoBehaviour
{
    public GameObject panalgame;
    public Image HideButton;
    public Sprite HideSprite;
    public Sprite Showprite;
    public SceneHandle sceneHandle;
    public TextMeshProUGUI NormalDogsTxt;
    public GameObject NormalClearedImg; // 🌟 รูปภาพติ๊กถูกของ Normal
    public TextMeshProUGUI SpecialDogTxt;
    public GameObject SpecialClearedImg; // 🌟 รูปภาพติ๊กถูกของ Special
    public TextMeshProUGUI announceText;
    public TextMeshProUGUI SnackTxt;
    [Tooltip("ใส่ปุ่ม Snack (ถ้าเว้นว่างจะค้นหาจาก SnackTxt อัตโนมัติ)")]
    public Button snackButton;

    [UnityEngine.Serialization.FormerlySerializedAs("panalPopUpManager")]
    public PanalPopUpManager panelPopUpManager;

    private void Start()
    {
        if (Gamemanager.Instance != null)
        {
            UpdateSnack(Gamemanager.Instance.Snack);
            if (Gamemanager.Instance.currentZone != null && Gamemanager.Instance.currentZone.currentScene != null)
            {
                SetSnackButtonInteractable(Gamemanager.Instance.currentZone.currentScene.HasUnfoundDogs());
            }
        }
    }

    private void OnEnable()
    {
        if (Gamemanager.Instance != null)
        {
            UpdateSnack(Gamemanager.Instance.Snack);
            if (Gamemanager.Instance.currentZone != null && Gamemanager.Instance.currentZone.currentScene != null)
            {
                SetSnackButtonInteractable(Gamemanager.Instance.currentZone.currentScene.HasUnfoundDogs());
            }
        }
    }

    public void ToggleGameUI()
    {
        panalgame.SetActive(!panalgame.activeSelf);
        HideButton.sprite = panalgame.activeSelf ? HideSprite : Showprite;

    }
    private GameObject cachedFindPanel;
    private GameObject cachedNormalPanel;
    private GameObject cachedSpecialPanel;

    public void UpdateLostDog(int normalCount, int specialCount, int normalTotal = 0, int specialTotal = 0)
    {
        if (NormalDogsTxt != null) NormalDogsTxt.text = normalCount.ToString();
        if (SpecialDogTxt != null) SpecialDogTxt.text = specialCount.ToString();

        // 🌟 ค้นหา Panel ย่อย (Normal/Special) และ Panel แม่ (Find Panal) อัตโนมัติ
        if (cachedFindPanel == null && NormalDogsTxt != null)
        {
            // ให้ถือว่า Parent ของ Text คือกรอบย่อยของแต่ละชนิด
            cachedNormalPanel = NormalDogsTxt.transform.parent.gameObject;
            
            if (SpecialDogTxt != null)
                cachedSpecialPanel = SpecialDogTxt.transform.parent.gameObject;

            Transform parent = NormalDogsTxt.transform.parent;
            while (parent != null)
            {
                if (parent.name == "Find Panal" || parent.name == "Find Panel")
                {
                    cachedFindPanel = parent.gameObject;
                    break;
                }
                parent = parent.parent;
            }
        }

        // 🌟 ซ่อน-แสดง แยกระหว่าง Normal กับ Special
        if (cachedNormalPanel != null)
        {
            // โชว์กรอบก็ต่อเมื่อด่านนี้มี Normal ให้หา (ถ้าไม่มีเลย จะปิดไปเลย)
            cachedNormalPanel.SetActive(normalTotal > 0);
            
            Image normalCollarImg = cachedNormalPanel.GetComponent<Image>();
            if (normalTotal > 0 && normalCount == 0)
            {
                // ถ้าหาเจอหมดแล้ว ซ่อนเลข โชว์รูปติ๊กถูก และย้อมปลอกคอด้านหลังให้ดำทึบ (Darken)
                if (NormalDogsTxt != null) NormalDogsTxt.gameObject.SetActive(false);
                if (NormalClearedImg != null) NormalClearedImg.SetActive(true);
                if (normalCollarImg != null) normalCollarImg.color = new Color(0.25f, 0.25f, 0.25f, 1f);
            }
            else
            {
                // ถ้ายังมีให้หา โชว์เลข ซ่อนรูปติ๊กถูก คืนสีปลอกคอสว่างปกติ
                if (NormalDogsTxt != null) NormalDogsTxt.gameObject.SetActive(true);
                if (NormalClearedImg != null) NormalClearedImg.SetActive(false);
                if (normalCollarImg != null) normalCollarImg.color = Color.white;
            }
        }
        
        if (cachedSpecialPanel != null)
        {
            cachedSpecialPanel.SetActive(specialTotal > 0);
            
            Image specialCollarImg = cachedSpecialPanel.GetComponent<Image>();
            if (specialTotal > 0 && specialCount == 0)
            {
                if (SpecialDogTxt != null) SpecialDogTxt.gameObject.SetActive(false);
                if (SpecialClearedImg != null) SpecialClearedImg.SetActive(true);
                if (specialCollarImg != null) specialCollarImg.color = new Color(0.25f, 0.25f, 0.25f, 1f);
            }
            else
            {
                if (SpecialDogTxt != null) SpecialDogTxt.gameObject.SetActive(true);
                if (SpecialClearedImg != null) SpecialClearedImg.SetActive(false);
                if (specialCollarImg != null) specialCollarImg.color = Color.white;
            }
        }

        // 🌟 ซ่อนกรอบใหญ่ทิ้ง ก็ต่อเมื่อไม่มีหมาให้หาเลยทั้ง 2 แบบในด่านนี้
        if (cachedFindPanel != null)
        {
            cachedFindPanel.SetActive(normalTotal > 0 || specialTotal > 0);
        }

        // 🌟 อัปเดตสถานะปุ่ม Snack: ถ้าหาครบหมดแล้ว ปิดไม่ให้กดใช้
        bool hasDogsToFind = (normalCount > 0 || specialCount > 0);
        SetSnackButtonInteractable(hasDogsToFind);
    }

    public void SetSnackButtonInteractable(bool interactable)
    {
        if (snackButton == null && SnackTxt != null)
        {
            snackButton = SnackTxt.GetComponentInParent<Button>();
        }

        if (snackButton != null)
        {
            snackButton.interactable = interactable;
        }

        if (SnackTxt != null)
        {
            SnackTxt.alpha = interactable ? 1f : 0.5f;
        }
    }

    public void UpdateSnack(int snackCount)
    {
        if (SnackTxt != null) SnackTxt.text = snackCount.ToString();
    }
    public void ShowannounceText(string t) {
        announceText.text = t;
    }

}