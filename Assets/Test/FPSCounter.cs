using UnityEngine;
using TMPro;

public class FPSCounter : MonoBehaviour
{
    [Header("UI Reference")]
    [SerializeField] private TMP_Text fpsText;

    [Header("Settings")]
    [SerializeField] private float updateInterval = 0.5f;

    private float timer;
    private int frameCount;
    private string[] cachedNumberStrings;

    private void Awake()
    {
        // Pre-allocate strings from 0 to 999 to ensure absolutely zero GC allocations during your build test
        cachedNumberStrings = new string[1000];
        for (int i = 0; i < 1000; i++)
        {
            cachedNumberStrings[i] = $"{i} FPS";
        }
    }

    private void Update()
    {
        // Use unscaledDeltaTime so the counter remains accurate even if you pause or use slow-motion
        timer += Time.unscaledDeltaTime;
        frameCount++;

        if (timer >= updateInterval)
        {
            int currentFps = Mathf.RoundToInt(frameCount / timer);

            if (fpsText != null)
            {
                // Clamp to prevent out-of-bounds errors if the frame rate spikes above 999
                currentFps = Mathf.Clamp(currentFps, 0, 999);
                fpsText.text = cachedNumberStrings[currentFps];
            }

            timer -= updateInterval;
            frameCount = 0;
        }
    }
}