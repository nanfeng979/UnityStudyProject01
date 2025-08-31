using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CameraModeSwitcher : MonoBehaviour
{
    [Header("UI组件")]
    public TMP_Dropdown modeDropdown;
    public Slider lerpSpeedSlider;
    public Slider smoothingSpeedSlider;
    public Slider deadZoneSizeXSlider;
    public Slider deadZoneSizeYSlider;
    public TextMeshProUGUI lerpSpeedText;
    public TextMeshProUGUI smoothingSpeedText;
    public TextMeshProUGUI deadZoneSizeXText;
    public TextMeshProUGUI deadZoneSizeYText;

    [Header("摄像头引用")]
    public Camera2DFollow camera2DFollow;

    private void Start()
    {
        if (camera2DFollow == null)
        {
            camera2DFollow = FindObjectOfType<Camera2DFollow>();
        }

        InitializeUI();
        UpdateUIValues();
    }

    private void InitializeUI()
    {
        // 初始化下拉菜单
        if (modeDropdown != null)
        {
            modeDropdown.ClearOptions();
            modeDropdown.AddOptions(new System.Collections.Generic.List<string>
            {
                "无跟踪",
                "简单跟踪",
                "Lerp平滑跟踪",
                "Smoothing平滑跟踪", 
                "死区跟踪"
            });
            modeDropdown.value = (int)camera2DFollow.followMode;
            modeDropdown.onValueChanged.AddListener(OnModeChanged);
        }

        // 初始化滑块和文本
        SetupSlider(lerpSpeedSlider, lerpSpeedText, 0.1f, 10f, camera2DFollow.lerpSpeed, OnLerpSpeedChanged);
        SetupSlider(smoothingSpeedSlider, smoothingSpeedText, 0.1f, 10f, camera2DFollow.smoothingSpeed, OnSmoothingSpeedChanged);
        SetupSlider(deadZoneSizeXSlider, deadZoneSizeXText, 1f, 10f, camera2DFollow.deadZoneSize.x, OnDeadZoneSizeXChanged);
        SetupSlider(deadZoneSizeYSlider, deadZoneSizeYText, 1f, 10f, camera2DFollow.deadZoneSize.y, OnDeadZoneSizeYChanged);
    }

    private void SetupSlider(Slider slider, TextMeshProUGUI text, float min, float max, float value, UnityEngine.Events.UnityAction<float> callback)
    {
        if (slider != null && text != null)
        {
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
            slider.onValueChanged.AddListener(callback);
            UpdateSliderText(text, value);
        }
    }

    private void UpdateSliderText(TextMeshProUGUI text, float value)
    {
        if (text != null)
        {
            text.text = value.ToString("F1");
        }
    }

    private void UpdateUIValues()
    {
        // 根据当前模式启用/禁用相关UI
        if (lerpSpeedSlider != null) lerpSpeedSlider.interactable = camera2DFollow.followMode == Camera2DFollow.FollowMode.Lerp;
        if (smoothingSpeedSlider != null) smoothingSpeedSlider.interactable = camera2DFollow.followMode == Camera2DFollow.FollowMode.Smoothing;
        if (deadZoneSizeXSlider != null) deadZoneSizeXSlider.interactable = camera2DFollow.followMode == Camera2DFollow.FollowMode.DeadZone;
        if (deadZoneSizeYSlider != null) deadZoneSizeYSlider.interactable = camera2DFollow.followMode == Camera2DFollow.FollowMode.DeadZone;
    }

    // UI事件处理
    private void OnModeChanged(int modeIndex)
    {
        camera2DFollow.SetFollowMode((Camera2DFollow.FollowMode)modeIndex);
        UpdateUIValues();
    }

    private void OnLerpSpeedChanged(float value)
    {
        camera2DFollow.lerpSpeed = value;
        UpdateSliderText(lerpSpeedText, value);
    }

    private void OnSmoothingSpeedChanged(float value)
    {
        camera2DFollow.smoothingSpeed = value;
        UpdateSliderText(smoothingSpeedText, value);
    }

    private void OnDeadZoneSizeXChanged(float value)
    {
        Vector2 size = camera2DFollow.deadZoneSize;
        size.x = value;
        camera2DFollow.deadZoneSize = size;
        UpdateSliderText(deadZoneSizeXText, value);
    }

    private void OnDeadZoneSizeYChanged(float value)
    {
        Vector2 size = camera2DFollow.deadZoneSize;
        size.y = value;
        camera2DFollow.deadZoneSize = size;
        UpdateSliderText(deadZoneSizeYText, value);
    }

    // 键盘快捷键切换模式
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha0))
        {
            SetCameraMode(Camera2DFollow.FollowMode.None);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            SetCameraMode(Camera2DFollow.FollowMode.Simple);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            SetCameraMode(Camera2DFollow.FollowMode.Lerp);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            SetCameraMode(Camera2DFollow.FollowMode.Smoothing);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            SetCameraMode(Camera2DFollow.FollowMode.DeadZone);
        }
    }

    private void SetCameraMode(Camera2DFollow.FollowMode mode)
    {
        camera2DFollow.SetFollowMode(mode);
        if (modeDropdown != null)
        {
            modeDropdown.value = (int)mode;
        }
        UpdateUIValues();
    }
}