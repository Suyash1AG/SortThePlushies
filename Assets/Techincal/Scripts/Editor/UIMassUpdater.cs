#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

public class UIMassUpdater
{
    // This creates a new button at the very top of your Unity Editor window
    [MenuItem("Tools/Darken UI Selected Colors")]
    public static void UpdateUIColors()
    {
        // Set your desired dark color here (Red, Green, Blue, Alpha). 
        // 0.4f is a nice visible dark gray.
        Color darkSelectedColor = new Color(0.8f, 0.8f, 0.8f, 1f);

        // Find all UI elements in the current scene (including hidden/inactive ones)
        Selectable[] allUIElements = Object.FindObjectsOfType<Selectable>(true);

        int updatedCount = 0;

        foreach (Selectable uiElement in allUIElements)
        {
            // Grab the current color block, change the selected color, and apply it back
            ColorBlock cb = uiElement.colors;
            cb.selectedColor = darkSelectedColor;
            uiElement.colors = cb;

            // Tell Unity this object was modified so it knows to save it
            EditorUtility.SetDirty(uiElement.gameObject);
            updatedCount++;
        }

        Debug.Log($"Fixed {updatedCount} UI elements. Press Ctrl+S to save the scene!");
    }
}
#endif