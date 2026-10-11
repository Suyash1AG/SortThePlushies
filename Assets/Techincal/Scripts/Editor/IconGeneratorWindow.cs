using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

public class IconGeneratorWindow : EditorWindow
{
    private List<GameObject> objectsToCapture = new List<GameObject>();
    private Vector2Int resolution = new Vector2Int(512, 512);
    private string saveFolder = "Assets/Icons";

    private Vector3 objectRotation = new Vector3(15f, -45f, 0f);
    private Color backgroundColor = new Color(0f, 0f, 0f, 0f);

    private Vector2 scrollPos;
    private const int ISOLATION_LAYER = 31; // Use an empty layer to prevent URP skybox/lighting interference

    [MenuItem("Tools/Sort the Plushies/Icon Generator")]
    public static void ShowWindow()
    {
        GetWindow<IconGeneratorWindow>("Icon Generator");
    }

    private void OnGUI()
    {
        GUILayout.Label("Transparent Icon Generator (URP Fix)", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        resolution = EditorGUILayout.Vector2IntField("Resolution", resolution);
        saveFolder = EditorGUILayout.TextField("Save Folder", saveFolder);
        objectRotation = EditorGUILayout.Vector3Field("Object Rotation", objectRotation);

        EditorGUILayout.Space();
        GUILayout.Label("Prefabs / Meshes to Capture:", EditorStyles.boldLabel);

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos, GUILayout.Height(150));

        int newCount = Mathf.Max(0, EditorGUILayout.IntField("List Size", objectsToCapture.Count));
        while (newCount < objectsToCapture.Count) objectsToCapture.RemoveAt(objectsToCapture.Count - 1);
        while (newCount > objectsToCapture.Count) objectsToCapture.Add(null);

        for (int i = 0; i < objectsToCapture.Count; i++)
        {
            objectsToCapture[i] = (GameObject)EditorGUILayout.ObjectField($"Item {i}", objectsToCapture[i], typeof(GameObject), false);
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space();

        GUI.backgroundColor = Color.green;
        if (GUILayout.Button("Generate Icons", GUILayout.Height(40)))
        {
            GenerateIcons();
        }
        GUI.backgroundColor = Color.white;
    }

    private void GenerateIcons()
    {
        if (objectsToCapture.Count == 0) return;

        if (!Directory.Exists(saveFolder))
        {
            Directory.CreateDirectory(saveFolder);
        }

        // 1. Camera Setup
        GameObject camObject = new GameObject("TempIconCamera");
        Camera cam = camObject.AddComponent<Camera>();

        cam.cameraType = CameraType.Game; // URP FIX: Preview cameras often drop the alpha channel
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = backgroundColor;
        cam.orthographic = true;
        cam.cullingMask = 1 << ISOLATION_LAYER; // Only see the isolated layer

        Vector3 spawnPosition = new Vector3(0, 9999f, 0);

        // 2. Lighting Setup
        GameObject lightObject = new GameObject("TempIconLight");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        lightObject.transform.SetParent(camObject.transform);
        lightObject.transform.localRotation = Quaternion.Euler(30f, 30f, 0f);
        lightObject.layer = ISOLATION_LAYER;

        RenderTexture rt = new RenderTexture(resolution.x, resolution.y, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 8;

        int generatedCount = 0;

        foreach (GameObject obj in objectsToCapture)
        {
            if (obj == null) continue;

            // 3. Spawn and Isolate
            GameObject tempObj = Instantiate(obj, spawnPosition, Quaternion.Euler(objectRotation));
            SetLayerRecursively(tempObj, ISOLATION_LAYER);

            // BOUNDS FIX: Force SkinnedMeshRenderers to calculate bounds instantly
            foreach (var smr in tempObj.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.updateWhenOffscreen = true;
            }
            Physics.SyncTransforms();

            Bounds bounds = CalculateBounds(tempObj);

            // Fallback if bounds are still 0 (prevents the camera from zooming to an infinite size)
            if (bounds.size.magnitude < 0.01f)
            {
                bounds = new Bounds(tempObj.transform.position, Vector3.one);
            }

            // 4. Frame the Camera perfectly
            cam.transform.position = bounds.center - Vector3.forward * 10f;
            cam.transform.LookAt(bounds.center);
            cam.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.y) * 1.2f; // 20% padding

            // 5. Render
            cam.targetTexture = rt;
            cam.Render();

            // 6. Extract Alpha pixels safely
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(resolution.x, resolution.y, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, resolution.x, resolution.y), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            byte[] bytes = tex.EncodeToPNG();
            string filename = $"{obj.name}_Icon.png";
            string fullPath = Path.Combine(saveFolder, filename);
            File.WriteAllBytes(fullPath, bytes);

            DestroyImmediate(tempObj);
            DestroyImmediate(tex);

            generatedCount++;
        }

        cam.targetTexture = null;
        DestroyImmediate(rt);
        DestroyImmediate(camObject);

        AssetDatabase.Refresh();
        Debug.Log($"Successfully generated {generatedCount} icons in {saveFolder}");
    }

    private Bounds CalculateBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers)
        {
            bounds.Encapsulate(r.bounds);
        }
        return bounds;
    }

    private void SetLayerRecursively(GameObject go, int layerNumber)
    {
        go.layer = layerNumber;
        foreach (Transform child in go.transform)
        {
            SetLayerRecursively(child.gameObject, layerNumber);
        }
    }
}