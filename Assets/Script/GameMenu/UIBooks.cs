using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIBooks : MonoBehaviour
{
    [Header("Items")]
    public GameObject ItemsPanal;
    public Image TabImageItem;
    public Image ImageInfomation;
    public TextMeshProUGUI textInfomation;
    public TextMeshProUGUI textItemName;
    public SlotItem[] KeyItemslots;
    public SlotItem[] Gemslots;
    [Header("Travel")]
    public Image TabImageTravel;
    public GameObject TravelPanal;

    private SlotItem currentSelectedSlot;

    private void OnEnable()
    {
        SetUpSlots();
        ToggleTab(true);
    }

    private void OnDisable()
    {
        ClearSelection();
    }

    public void OnClickTap(int i)
    {
        bool isTabItem = (i == 0);
        ToggleTab(isTabItem);
        ItemsPanal.SetActive(isTabItem);
        TravelPanal.SetActive(!isTabItem);
        ClearSelection();
    }

    private void ToggleTab(bool isTabItem)
    {
        TabImageItem.color = isTabItem ? Color.white : Color.gray;
        TabImageTravel.color = !isTabItem ? Color.white : Color.gray;
    }

    private void SetUpSlots()
    {
        ClearSelection();

        List<KeyItem> AllItems = Gamemanager.Instance.Collectable;
        List<KeyItem> ListItems = new List<KeyItem>();
        List<KeyItem> Liststons = new List<KeyItem>();

        foreach (KeyItem item in AllItems) {
            if (item.isStone == true)
            {
                Liststons.Add(item);
            }
            else {
                ListItems.Add(item);
            }
        }

        // ล้างข้อมูลช่องเก่าทั้งหมดก่อนเผื่อมีการปิดเปิดกระเป๋า
        for (int i = 0; i < KeyItemslots.Length; i++) {
            if (KeyItemslots[i] != null) KeyItemslots[i].ClearSlot();
        }
        for (int i = 0; i < Gemslots.Length; i++) {
            if (Gemslots[i] != null) Gemslots[i].ClearSlot();
        }

        for (int i = 0; i < ListItems.Count; i++) {
            if (i < KeyItemslots.Length) KeyItemslots[i].SetUpSlot(ListItems[i], this);
        }
        for (int i = 0; i < Liststons.Count; i++)
        {
            if (i < Gemslots.Length) Gemslots[i].SetUpSlot(Liststons[i], this);
        }

        if (ImageInfomation != null && ImageInfomation.transform.parent != null)
        {
            ImageInfomation.transform.parent.gameObject.SetActive(true);
        }
        SetDetailViewsActive(false);
    }

    public void SetDetailViewsActive(bool active)
    {
        if (ImageInfomation != null) ImageInfomation.gameObject.SetActive(active);
        if (textInfomation != null) textInfomation.gameObject.SetActive(active);
        if (textItemName != null) textItemName.gameObject.SetActive(active);
    }

    public void SelectSlot(SlotItem slot)
    {
        if (currentSelectedSlot != null && currentSelectedSlot != slot)
        {
            currentSelectedSlot.SetSelected(false);
        }
        currentSelectedSlot = slot;
        if (currentSelectedSlot != null)
        {
            currentSelectedSlot.SetSelected(true);
        }
    }

    public void ClearSelection()
    {
        if (currentSelectedSlot != null)
        {
            currentSelectedSlot.SetSelected(false);
            currentSelectedSlot = null;
        }
        SetDetailViewsActive(false);
    }

    public void ShowInfomation(KeyItem keyItem, SlotItem slot = null) {
        if (slot != null)
        {
            SelectSlot(slot);
        }
        if (ImageInfomation != null && ImageInfomation.transform.parent != null)
        {
            ImageInfomation.transform.parent.gameObject.SetActive(true);
        }
        SetDetailViewsActive(true);
        ImageInfomation.sprite = keyItem.Image;
        textInfomation.text = keyItem.KeyInfomation;
        textItemName.text = keyItem.KeyName;
    }
}
