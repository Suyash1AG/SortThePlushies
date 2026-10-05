using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;

public class ShelfTypeAssigner : EditorWindow
{
    [SerializeField] private Transform shelvesParent;

    [MenuItem("Tools/Shelf Type Assigner")]
    public static void ShowWindow()
    {
        GetWindow<ShelfTypeAssigner>("Shelf Assigner");
    }

    private void OnGUI()
    {
        GUILayout.Label("Assign ItemTypes to Shelves", EditorStyles.boldLabel);
        GUILayout.Space(10);

        shelvesParent = (Transform)EditorGUILayout.ObjectField("Shelves Parent", shelvesParent, typeof(Transform), true);

        GUILayout.Space(20);

        GUI.backgroundColor = new Color(0.4f, 0.8f, 0.4f);
        if (GUILayout.Button("Assign Item Types", GUILayout.Height(40)))
        {
            AssignTypes();
        }
        GUI.backgroundColor = Color.white;
    }

    private void AssignTypes()
    {
        if (shelvesParent == null)
        {
            Debug.LogWarning("Please assign the parent object that contains all 100 shelves.");
            return;
        }

        // 1. Get all child shelves
        ShelfManager[] unsortedShelves = shelvesParent.GetComponentsInChildren<ShelfManager>(true);

        if (unsortedShelves.Length != 100)
        {
            Debug.LogWarning($"Found {unsortedShelves.Length} shelves instead of 100. Make sure the parent only contains the shelves.");
        }

        // 2. Sort them alphanumerically based on their name "Shelf", "Shelf (1)", etc.
        List<ShelfManager> sortedShelves = unsortedShelves.OrderBy(s => GetShelfIndex(s.name)).ToList();

        int processedCount = 0;

        // Pause asset editing/undo tracking for mass operations
        Undo.RecordObjects(sortedShelves.ToArray(), "Assign Shelf Types");

        for (int i = 0; i < sortedShelves.Count; i++)
        {
            ShelfManager shelf = sortedShelves[i];

            // Calculate which block of 10 items this shelf belongs to.
            // i / 5 ensures shelves 0-4 get block 0, 5-9 get block 1, etc.
            int groupIndex = i / 5;

            // +1 because 0 is "None". Block 0 starts at 1, Block 1 starts at 11, etc.
            int startItemIndex = (groupIndex * 10) + 1;

            SerializedObject so = new SerializedObject(shelf);
            SerializedProperty acceptedTypesProp = so.FindProperty("acceptedTypes");

            if (acceptedTypesProp == null)
            {
                Debug.LogError($"Could not find 'acceptedTypes' array on {shelf.name}. Check variable name.");
                continue;
            }

            // Clear the existing array
            acceptedTypesProp.ClearArray();

            // Assign the 10 specific items for this group
            for (int j = 0; j < 10; j++)
            {
                acceptedTypesProp.InsertArrayElementAtIndex(j);
                // Assigning via intValue perfectly maps to the Enum's underlying integer sequence
                acceptedTypesProp.GetArrayElementAtIndex(j).intValue = startItemIndex + j;
            }

            so.ApplyModifiedProperties();
            processedCount++;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"<color=green>Success!</color> Assigned enum ranges to {processedCount} shelves.");
    }

    // Helper to extract the integer from strings like "Shelf" or "Shelf (12)"
    private int GetShelfIndex(string shelfName)
    {
        if (shelfName.Trim() == "Shelf") return 0;

        string numberString = shelfName.Replace("Shelf (", "").Replace(")", "").Trim();
        if (int.TryParse(numberString, out int index))
        {
            return index;
        }

        return 999; // Fallback so misnamed shelves get pushed to the end
    }
}