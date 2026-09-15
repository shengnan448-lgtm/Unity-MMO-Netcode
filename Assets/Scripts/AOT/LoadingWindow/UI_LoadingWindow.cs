using JKFrame;
using System;
using UnityEngine;
using UnityEngine.UI;

[UIWindowData(nameof(UI_LoadingWindow), false, nameof(UI_LoadingWindow), 4)]
public class UI_LoadingWindow : UI_WindowBase
{
    [SerializeField] private Text descriptionText;
    [SerializeField] private Slider loadingBarSlider;
    [SerializeField] private Text progressText;
    public void Set(string description)
    {
        // 防止窗口在场景切换/连接不稳定期间被销毁后仍被访问
        if (descriptionText != null) descriptionText.text = description;
    }
    public void UpdateProgress(float current, float max)
    {
        if (loadingBarSlider != null)
        {
            loadingBarSlider.maxValue = max;
            loadingBarSlider.value = current;
        }
        if (progressText != null)
        {
            progressText.text = $"{Math.Round(current, 2)} / {Math.Round(max, 2)}";
        }
    }
    public void UpdateDownloadProgress(float currentBytes, float maxBytes)
    {
        float currentMB = currentBytes / 1024f / 1024f;
        float maxMB = maxBytes / 1024f / 1024f;
        if (loadingBarSlider != null)
        {
            loadingBarSlider.maxValue = maxMB;
            loadingBarSlider.value = currentMB;
        }
        if (progressText != null)
        {
            progressText.text = $"{Math.Round(currentMB, 2)}MB / {Math.Round(maxMB, 2)}MB";
        }
    }
}

