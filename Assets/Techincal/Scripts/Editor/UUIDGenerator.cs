using UnityEngine;
using UnityEditor;
using System;

public class UUIDGenerator : MonoBehaviour
{
    [MenuItem("Tools/Generate UUIDs for Scene")]
    public static void GenerateUUIDs()
    {
        int itemsUpdated = 0;
        int shelvesUpdated = 0;

        InteractableItem[] allItems = FindObjectsByType<InteractableItem>(FindObjectsInactive.Include);
        foreach (InteractableItem item in allItems)
        {
            SerializedObject serializedObject = new SerializedObject(item);
            SerializedProperty idProperty = serializedObject.FindProperty("uniqueID");

            if (string.IsNullOrEmpty(idProperty.stringValue))
            {
                idProperty.stringValue = Guid.NewGuid().ToString();
                serializedObject.ApplyModifiedProperties();
                itemsUpdated++;
            }
        }

        ShelfRow[] allRows = FindObjectsByType<ShelfRow>(FindObjectsInactive.Include);
        foreach (ShelfRow row in allRows)
        {
            SerializedObject serializedObject = new SerializedObject(row);
            SerializedProperty idProperty = serializedObject.FindProperty("uniqueID");

            if (string.IsNullOrEmpty(idProperty.stringValue))
            {
                idProperty.stringValue = Guid.NewGuid().ToString();
                serializedObject.ApplyModifiedProperties();
                shelvesUpdated++;
            }
        }

        if (itemsUpdated > 0 || shelvesUpdated > 0)
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
            Debug.Log($"<color=green>UUID Generation Complete!</color> Assigned {itemsUpdated} new Items and {shelvesUpdated} new Shelves.");
        }
        else
        {
            Debug.Log("All items and shelves already have UUIDs. Nothing to update.");
        }
    }
}