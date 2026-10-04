using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System;

public class SceneSetupTool : EditorWindow
{
    [Header("Scatter Settings")]
    [SerializeField] private List<GameObject> prefabsToSpawn = new List<GameObject>();
    [SerializeField] private List<BoxCollider> spawnVolumes = new List<BoxCollider>();

    private int quantityPerPrefab = 10;
    private int physicsSettleSteps = 300;

    [Header("Automation Options")]
    private bool autoGenerateUUIDs = true;

    [MenuItem("Tools/Scene Setup Tool")]
    public static void ShowWindow()
    {
        GetWindow<SceneSetupTool>("Scene Setup");
    }

    private void OnGUI()
    {
        GUILayout.Label("Scatter Settings", EditorStyles.boldLabel);

        quantityPerPrefab = EditorGUILayout.IntField("Quantity Per Prefab", quantityPerPrefab);
        physicsSettleSteps = EditorGUILayout.IntField("Settle Time (Steps)", physicsSettleSteps);

        GUILayout.Space(10);

        ScriptableObject target = this;
        SerializedObject so = new SerializedObject(target);

        // Render Arrays
        EditorGUILayout.PropertyField(so.FindProperty("prefabsToSpawn"), true);
        EditorGUILayout.PropertyField(so.FindProperty("spawnVolumes"), true);
        so.ApplyModifiedProperties();

        GUILayout.Space(10);

        GUILayout.Label("Automation", EditorStyles.boldLabel);
        autoGenerateUUIDs = EditorGUILayout.Toggle("Auto-Assign UUIDs", autoGenerateUUIDs);

        GUILayout.Space(20);

        GUI.backgroundColor = new Color(0.4f, 0.8f, 0.4f);
        if (GUILayout.Button("1. Scatter & Settle Items", GUILayout.Height(40)))
        {
            ScatterItems();
        }

        GUI.backgroundColor = new Color(0.4f, 0.6f, 0.9f);
        if (GUILayout.Button("2. Generate Missing UUIDs Only", GUILayout.Height(30)))
        {
            GenerateUUIDs();
        }

        GUI.backgroundColor = Color.white;
    }

    private void ScatterItems()
    {
        if (prefabsToSpawn.Count == 0 || spawnVolumes.Count == 0)
        {
            Debug.LogWarning("Please assign at least one prefab and one BoxCollider volume.");
            return;
        }

        List<GameObject> newlySpawnedItems = new List<GameObject>();

        // 1. Spawn the items randomly in the air
        foreach (GameObject prefab in prefabsToSpawn)
        {
            if (prefab == null) continue;

            for (int i = 0; i < quantityPerPrefab; i++)
            {
                BoxCollider randomVolume = spawnVolumes[UnityEngine.Random.Range(0, spawnVolumes.Count)];
                if (randomVolume == null) continue;

                Vector3 spawnPos = GetRandomPointInBox(randomVolume);
                Quaternion randomRot = UnityEngine.Random.rotation;

                GameObject spawned = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                spawned.transform.position = spawnPos;
                spawned.transform.rotation = randomRot;

                if (spawned.TryGetComponent(out Rigidbody rb))
                {
                    rb.isKinematic = false;
                }

                newlySpawnedItems.Add(spawned);
            }
        }

        // 2. Fast-forward the physics engine
        SimulationMode originalMode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;

        for (int i = 0; i < physicsSettleSteps; i++)
        {
            Physics.Simulate(Time.fixedDeltaTime);
        }

        Physics.simulationMode = originalMode;

        // 3. Lock them down
        foreach (GameObject item in newlySpawnedItems)
        {
            if (item.TryGetComponent(out Rigidbody rb))
            {
                rb.isKinematic = true;
            }
        }

        Debug.Log($"Successfully scattered and settled {newlySpawnedItems.Count} unparented items!");

        // 4. Optionally run the UUID generator right after dropping them
        if (autoGenerateUUIDs)
        {
            GenerateUUIDs();
        }
        else
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }
    }

    private void GenerateUUIDs()
    {
        int itemsUpdated = 0;
        int shelvesUpdated = 0;

        // Find and process all Items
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

        // Find and process all Shelves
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
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"<color=green>UUID Generation Complete!</color> Assigned {itemsUpdated} new Items and {shelvesUpdated} new Shelves.");
        }
        else
        {
            Debug.Log("All items and shelves already have UUIDs. Nothing to update.");
        }
    }

    private Vector3 GetRandomPointInBox(BoxCollider box)
    {
        Vector3 extents = box.size / 2f;
        Vector3 point = new Vector3(
            UnityEngine.Random.Range(-extents.x, extents.x),
            UnityEngine.Random.Range(-extents.y, extents.y),
            UnityEngine.Random.Range(-extents.z, extents.z)
        );
        return box.transform.TransformPoint(point + box.center);
    }
}