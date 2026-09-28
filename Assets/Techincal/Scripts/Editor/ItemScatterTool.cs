using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

public class ItemScatterTool : EditorWindow
{
    [SerializeField] private List<GameObject> prefabsToSpawn = new List<GameObject>();
    [SerializeField] private List<BoxCollider> spawnVolumes = new List<BoxCollider>();

    private int quantityPerPrefab = 10;
    private int physicsSettleSteps = 300;

    [MenuItem("Tools/Item Scatter Tool")]
    public static void ShowWindow()
    {
        GetWindow<ItemScatterTool>("Scatter Tool");
    }

    private void OnGUI()
    {
        GUILayout.Label("Spawn Settings", EditorStyles.boldLabel);

        quantityPerPrefab = EditorGUILayout.IntField("Quantity Per Prefab", quantityPerPrefab);
        physicsSettleSteps = EditorGUILayout.IntField("Settle Time (Steps)", physicsSettleSteps);

        GUILayout.Space(10);

        ScriptableObject target = this;
        SerializedObject so = new SerializedObject(target);

        // Prefabs Array
        SerializedProperty prefabsProp = so.FindProperty("prefabsToSpawn");
        EditorGUILayout.PropertyField(prefabsProp, true);

        // Volumes Array
        SerializedProperty volumesProp = so.FindProperty("spawnVolumes");
        EditorGUILayout.PropertyField(volumesProp, true);

        so.ApplyModifiedProperties();

        GUILayout.Space(20);

        GUI.backgroundColor = new Color(0.4f, 0.8f, 0.4f);
        if (GUILayout.Button("Scatter & Settle Items", GUILayout.Height(40)))
        {
            ScatterItems();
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
                BoxCollider randomVolume = spawnVolumes[Random.Range(0, spawnVolumes.Count)];
                if (randomVolume == null) continue;

                Vector3 spawnPos = GetRandomPointInBox(randomVolume);
                Quaternion randomRot = Random.rotation;

                GameObject spawned = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                spawned.transform.position = spawnPos;
                spawned.transform.rotation = randomRot;

                // Ensure physics are active for the drop
                if (spawned.TryGetComponent(out Rigidbody rb))
                {
                    rb.isKinematic = false;
                }

                newlySpawnedItems.Add(spawned);
            }
        }

        // 2. Fast-forward the physics engine in the Editor to let them fall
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

        // 4. Save changes to the scene
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"Successfully scattered and settled {newlySpawnedItems.Count} unparented items!");
    }

    private Vector3 GetRandomPointInBox(BoxCollider box)
    {
        Vector3 extents = box.size / 2f;
        Vector3 point = new Vector3(
            Random.Range(-extents.x, extents.x),
            Random.Range(-extents.y, extents.y),
            Random.Range(-extents.z, extents.z)
        );
        return box.transform.TransformPoint(point + box.center);
    }
}