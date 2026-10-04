using UnityEngine;
using UnityEditor;

public class InteractableItemSetup : Editor
{
    // Creates a new menu item at the top of the Unity Editor
    [MenuItem("Tools/Setup Interactable Items in Selected Folder")]
    public static void SetupPrefabsInFolder()
    {
        // 1. Get the currently selected folder in the Project window
        Object[] selectedObjects = Selection.GetFiltered(typeof(DefaultAsset), SelectionMode.Assets);

        if (selectedObjects.Length == 0)
        {
            Debug.LogWarning("Please select a folder in the Project window first.");
            return;
        }

        string folderPath = AssetDatabase.GetAssetPath(selectedObjects[0]);

        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            Debug.LogWarning("The selected item is not a valid folder.");
            return;
        }

        // 2. Find all prefab GUIDs within that folder and its subfolders
        string[] prefabGUIDs = AssetDatabase.FindAssets("t:Prefab", new[] { folderPath });
        int processedCount = 0;

        foreach (string guid in prefabGUIDs)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);

            // 3. Load the prefab contents into memory (does not instantiate in the scene)
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(assetPath);
            if (prefabRoot == null) continue;

            // 4. Add the component if it doesn't exist
            InteractableItem interactableItem = prefabRoot.GetComponent<InteractableItem>();
            if (interactableItem == null)
            {
                interactableItem = prefabRoot.AddComponent<InteractableItem>();
            }

            // 5. Use SerializedObject to modify private [SerializeField] fields safely
            SerializedObject serializedObject = new SerializedObject(interactableItem);

            // 6. Find the required components on the prefab root
            Rigidbody rb = prefabRoot.GetComponent<Rigidbody>();
            Collider col = prefabRoot.GetComponent<Collider>();
            MeshRenderer meshRenderer = prefabRoot.GetComponent<MeshRenderer>();

            // Note: If your mesh renderer is on a child object, change the line above to:
            // MeshRenderer meshRenderer = prefabRoot.GetComponentInChildren<MeshRenderer>();

            // 7. Assign the references if the components were found
            if (rb != null) serializedObject.FindProperty("rb").objectReferenceValue = rb;
            if (col != null) serializedObject.FindProperty("col").objectReferenceValue = col;
            if (meshRenderer != null) serializedObject.FindProperty("itemRenderer").objectReferenceValue = meshRenderer;

            // 8. Apply the changes to the SerializedObject
            serializedObject.ApplyModifiedProperties();

            // 9. Save the modified prefab back to the disk and unload it from memory
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, assetPath);
            PrefabUtility.UnloadPrefabContents(prefabRoot);

            processedCount++;
        }

        Debug.Log($"Successfully attached and assigned components to {processedCount} prefabs in '{folderPath}'.");
    }
}