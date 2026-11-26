using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SlotItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public Image itemImage;
    public Image BG;
    public Button button;
    public bool setUp;
    public bool isSelected;
    KeyItem keyItem;
    UIBooks uIInventory;

    void Start() {
        if (button != null)
        {
            button.onClick.RemoveListener(OnClickSlot);
            button.onClick.AddListener(OnClickSlot);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        OnClickSlot();
    }

    public void OnClickSlot() {
        if (uIInventory != null && keyItem != null)
        {
            uIInventory.ShowInfomation(keyItem, this);
        }
    }

    public void SetUpSlot(KeyItem _keyItem, UIBooks _uIInventory) {
        setUp = true;
        isSelected = false;
        button.interactable = true;
        keyItem = _keyItem;
        itemImage.enabled = true;
        itemImage.sprite = keyItem.Image;
        uIInventory = _uIInventory;
        if (BG != null) BG.enabled = false;
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        if (BG != null)
        {
            BG.enabled = isSelected;
        }
    }

    public void ClearSlot() {
        setUp = false;
        isSelected = false;
        button.interactable = false;
        keyItem = null;
        itemImage.enabled = false;
        if (BG != null) BG.enabled = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (setUp && BG != null)
        { 
            BG.enabled = true; 
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (BG != null)
        {
            BG.enabled = isSelected;
        }
    }
}
