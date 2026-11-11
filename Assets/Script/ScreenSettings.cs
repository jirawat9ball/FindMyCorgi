using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ScreenSettings : MonoBehaviour
{
    public enum ScreenResolution 
    { 
        Fullscreen, 
        Resolution3840x2160, 
        Resolution1920x1080,
        Resolution2560x1440,
        Resolution1280x720
    }

    [System.Serializable]
    public class ScreenResolutionOption
    {
        public string displayName;
        public int width;
        public int height;
        public bool isFullscreen;

        public ScreenResolutionOption(string name, int w, int h, bool full)
        {
            displayName = name;
            width = w;
            height = h;
            isFullscreen = full;
        }
    }

    public ScreenResolution resolution = ScreenResolution.Fullscreen;
    public TextMeshProUGUI text;
    public int customWidth = 1920;
    public int customHeight = 1080;
    public bool fullscreen = true;
    public int targetFrameRate = 60;
    public int index = 0;

    [Header("Resolution Options List")]
    public List<ScreenResolutionOption> options = new List<ScreenResolutionOption>();

    private void Awake()
    {
        InitOptions();
    }

    private void Start()
    {
        InitOptions();

        // โหลดค่าความละเอียดล่าสุดที่ผู้เล่นเคยตั้งไว้
        if (PlayerPrefs.HasKey("ScreenResolutionIndex"))
        {
            index = PlayerPrefs.GetInt("ScreenResolutionIndex", 0);
            if (index < 0 || index >= options.Count)
            {
                index = 0;
            }
        }

        ApplyScreenSettings();
        EnsureButtonHoverEffects();
    }

    public void InitOptions(bool force = false)
    {
        if (!force && options != null && options.Count >= 8) return;

        options = new List<ScreenResolutionOption>()
        {
            // Fullscreen modes
            new ScreenResolutionOption("FULLSCREEN 1080P", 1920, 1080, true),
            new ScreenResolutionOption("FULLSCREEN 2K", 2560, 1440, true),
            new ScreenResolutionOption("FULLSCREEN 4K", 3840, 2160, true),
            new ScreenResolutionOption("FULLSCREEN 720P", 1280, 720, true),

            // Windowed modes
            new ScreenResolutionOption("WINDOW 1080P", 1920, 1080, false),
            new ScreenResolutionOption("WINDOW 2K", 2560, 1440, false),
            new ScreenResolutionOption("WINDOW 4K", 3840, 2160, false),
            new ScreenResolutionOption("WINDOW 720P", 1280, 720, false),
        };
    }

    public void ApplyScreenSettings()
    {
        InitOptions();

        if (options.Count == 0) return;

        index = Mathf.Clamp(index, 0, options.Count - 1);
        ScreenResolutionOption current = options[index];

        customWidth = current.width;
        customHeight = current.height;
        fullscreen = current.isFullscreen;

        // ปรับความละเอียดตามโหมด Fullscreen หรือ Windowed
        FullScreenMode mode = current.isFullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        Screen.SetResolution(current.width, current.height, mode);

        if (text != null)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = 24;
            text.fontSizeMax = 65;
            text.text = current.displayName;
        }

        // อัพเดท Enum สำหรับ backwards compatibility
        if (current.width == 3840 && current.height == 2160)
            resolution = ScreenResolution.Resolution3840x2160;
        else if (current.width == 1920 && current.height == 1080)
            resolution = ScreenResolution.Resolution1920x1080;
        else if (current.width == 2560 && current.height == 1440)
            resolution = ScreenResolution.Resolution2560x1440;
        else if (current.width == 1280 && current.height == 720)
            resolution = ScreenResolution.Resolution1280x720;
        else
            resolution = ScreenResolution.Fullscreen;

        // บันทึกการตั้งค่าลง PlayerPrefs
        PlayerPrefs.SetInt("ScreenResolutionIndex", index);
        PlayerPrefs.Save();

        Debug.Log($"🖥️ [ScreenSettings] Applied: {current.displayName} ({current.width}x{current.height}, Fullscreen: {current.isFullscreen})");
    }

    /// <summary>
    /// เลื่อนเปลี่ยนโหมดหน้าจอ (ผูกกับปุ่มลูกศรซ้าย/ขวา ในหน้า UI Setting)
    /// </summary>
    public void SetScereen(int i)
    {
        InitOptions();

        index += i;
        if (index < 0)
        {
            index = options.Count - 1;
        }
        else if (index >= options.Count)
        {
            index = 0;
        }

        ApplyScreenSettings();
    }

    // เผื่อเรียกผ่านชื่อสะกดถูก SetScreen
    public void SetScreen(int i)
    {
        SetScereen(i);
    }

    public void SetResolution(int width, int height, bool fullScreen)
    {
        InitOptions();

        int matchIndex = -1;
        for (int i = 0; i < options.Count; i++)
        {
            if (options[i].width == width && options[i].height == height && options[i].isFullscreen == fullScreen)
            {
                matchIndex = i;
                break;
            }
        }

        if (matchIndex != -1)
        {
            index = matchIndex;
        }
        else
        {
            customWidth = width;
            customHeight = height;
            fullscreen = fullScreen;
            Screen.SetResolution(width, height, fullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            return;
        }

        ApplyScreenSettings();
    }

    public void SetTargetFrameRate(int frameRate)
    {
        Application.targetFrameRate = frameRate;
        targetFrameRate = frameRate;
    }

    public void ToggleFullscreen()
    {
        InitOptions();

        bool targetFullscreen = !fullscreen;
        // หา option ที่มีขนาด resolution เดียวกันแต่สลับโหมด fullscreen/window
        int matchIndex = -1;
        for (int i = 0; i < options.Count; i++)
        {
            if (options[i].width == customWidth &&
                options[i].height == customHeight &&
                options[i].isFullscreen == targetFullscreen)
            {
                matchIndex = i;
                break;
            }
        }

        if (matchIndex != -1)
        {
            index = matchIndex;
        }
        else
        {
            // ถ้าไม่เจอขนาดที่ตรงกัน ให้หาโหมด fullscreen/window ตัวแรก
            for (int i = 0; i < options.Count; i++)
            {
                if (options[i].isFullscreen == targetFullscreen)
                {
                    index = i;
                    break;
                }
            }
        }

        ApplyScreenSettings();
    }

    /// <summary>
    /// ตรวจสอบและใส่ UIButtonHoverScale ให้กับปุ่มทั้งหมดในหน้า Setting
    /// </summary>
    public void EnsureButtonHoverEffects()
    {
        // ค้นหาพาเนล Setting
        Transform settingPanel = null;
        var popUpManager = GetComponentInChildren<PanalPopUpManager>(true);
        if (popUpManager == null)
        {
            popUpManager = FindObjectOfType<PanalPopUpManager>(true);
        }

        if (popUpManager != null && popUpManager.Setting != null)
        {
            settingPanel = popUpManager.Setting.transform;
        }
        else
        {
            settingPanel = transform.Find("UIingame/PanalMenu/Setting");
        }

        if (settingPanel != null)
        {
            Button[] buttons = settingPanel.GetComponentsInChildren<Button>(true);
            foreach (var btn in buttons)
            {
                UIButtonHoverScale hover = btn.GetComponent<UIButtonHoverScale>();
                if (hover == null)
                {
                    hover = btn.gameObject.AddComponent<UIButtonHoverScale>();
                }
                hover.scaleMultiplier = 1.2f;
                hover.pressedScaleMultiplier = 0.85f;
            }
        }
    }
}
