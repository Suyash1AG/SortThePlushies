using UnityEngine;
using UnityEditor;
using System.IO;
using System;
using System.Globalization;

public class ItemPipelineBuilder : Editor
{
    [MenuItem("Tools/Item Pipeline/Run Pipeline (Standard)")]
    public static void RunStandardPipeline()
    {
        ExecutePipeline(false);
    }

    [MenuItem("Tools/Item Pipeline/Run Pipeline (Alt Universe)")]
    public static void RunAltPipeline()
    {
        ExecutePipeline(true);
    }

    private static void ExecutePipeline(bool isAltUniverse)
    {
        UnityEngine.Object[] selectedObjects = Selection.GetFiltered(typeof(DefaultAsset), SelectionMode.Assets);
        if (selectedObjects.Length == 0)
        {
            Debug.LogWarning("Please select the main folder containing your 10 category subfolders.");
            return;
        }

        string mainFolderPath = AssetDatabase.GetAssetPath(selectedObjects[0]);
        string[] categoryFolders = AssetDatabase.GetSubFolders(mainFolderPath);
        TextInfo textInfo = new CultureInfo("en-US", false).TextInfo;

        int processedCount = 0;

        try
        {
            AssetDatabase.StartAssetEditing();

            foreach (string categoryFolder in categoryFolders)
            {
                string soFolderPath = categoryFolder + "/ScriptableObjects";
                if (!AssetDatabase.IsValidFolder(soFolderPath))
                {
                    AssetDatabase.CreateFolder(categoryFolder, "ScriptableObjects");
                }

                string[] prefabGUIDs = AssetDatabase.FindAssets("t:Prefab", new[] { categoryFolder });

                foreach (string guid in prefabGUIDs)
                {
                    string prefabPath = AssetDatabase.GUIDToAssetPath(guid);

                    if (Path.GetDirectoryName(prefabPath).Replace("\\", "/") != categoryFolder.Replace("\\", "/"))
                        continue;

                    string prefabName = Path.GetFileNameWithoutExtension(prefabPath);

                    // --- STRING FORMATTING FOR STANDARD VS ALT ---
                    string titleCaseName = textInfo.ToTitleCase(prefabName.Replace("_", " "));
                    string basePascalName = titleCaseName.Replace(" ", "");

                    string finalPascalName = isAltUniverse ? basePascalName + "Alt" : basePascalName;
                    string finalItemString = isAltUniverse ? titleCaseName + " Alt" : titleCaseName;

                    // --- STEP 1: CREATE OR LOAD SCRIPTABLE OBJECT ---
                    string soPath = $"{soFolderPath}/{finalPascalName}Data.asset";
                    ItemData itemDataSO = AssetDatabase.LoadAssetAtPath<ItemData>(soPath);

                    if (itemDataSO == null)
                    {
                        itemDataSO = ScriptableObject.CreateInstance<ItemData>();
                        itemDataSO.itemName = finalItemString;

                        if (Enum.TryParse(finalPascalName, out ItemType parsedEnum))
                        {
                            itemDataSO.itemType = parsedEnum;
                        }
                        else
                        {
                            Debug.LogWarning($"Enum missing: Add {finalPascalName} to your ItemType enum!");
                        }

                        AssetDatabase.CreateAsset(itemDataSO, soPath);
                    }

                    // --- STEP 2: SETUP PREFAB COMPONENTS & ASSIGN SO ---
                    GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);

                    InteractableItem interactableItem = prefabRoot.GetComponent<InteractableItem>();
                    if (interactableItem == null) interactableItem = prefabRoot.AddComponent<InteractableItem>();

                    SerializedObject serializedObject = new SerializedObject(interactableItem);

                    Rigidbody rb = prefabRoot.GetComponent<Rigidbody>();
                    Collider col = prefabRoot.GetComponent<Collider>();
                    MeshRenderer meshRenderer = prefabRoot.GetComponent<MeshRenderer>();

                    if (rb != null) serializedObject.FindProperty("rb").objectReferenceValue = rb;
                    if (col != null) serializedObject.FindProperty("col").objectReferenceValue = col;
                    if (meshRenderer != null) serializedObject.FindProperty("itemRenderer").objectReferenceValue = meshRenderer;

                    serializedObject.FindProperty("data").objectReferenceValue = itemDataSO;

                    serializedObject.ApplyModifiedProperties();
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                    PrefabUtility.UnloadPrefabContents(prefabRoot);

                    processedCount++;
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        string pipelineType = isAltUniverse ? "ALT UNIVERSE" : "STANDARD";
        Debug.Log($"[{pipelineType}] Pipeline Complete: Processed {processedCount} items.");
    }
}