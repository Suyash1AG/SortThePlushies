using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using TMPro;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEditor.Localization;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;

public class AutoLocalizeUI : EditorWindow
{
    [MenuItem("Tools/Auto-Assign Localization to Selected Panel")]
    public static void AutoAssign()
    {
        GameObject selected = Selection.activeGameObject;
        if (selected == null) return;

        string tableName = DetermineTableName(selected.name);
        if (string.IsNullOrEmpty(tableName)) return;

        var collection = LocalizationEditorSettings.GetStringTableCollection(tableName);
        if (collection == null)
        {
            Debug.LogError($"Could not find String Table Collection: {tableName}");
            return;
        }

        List<string> validKeys = collection.SharedData.Entries.Select(e => e.Key).ToList();
        int textCount = 0;

        foreach (TextMeshProUGUI tmp in selected.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (tmp.GetComponentInParent<TMP_Dropdown>() != null && tmp.gameObject.name != "Label")
                continue;

            string bestKey = GetBestMatch(tmp.gameObject.name, validKeys);
            if (bestKey == null) continue;

            LocalizeStringEvent locEvent = tmp.gameObject.GetComponent<LocalizeStringEvent>();
            if (locEvent == null) locEvent = tmp.gameObject.AddComponent<LocalizeStringEvent>();

            locEvent.StringReference.TableReference = tableName;
            locEvent.StringReference.TableEntryReference = bestKey;

            BindTextEvent(locEvent, tmp);
            EditorUtility.SetDirty(tmp.gameObject);
            textCount++;

            Debug.Log($"Mapped GameObject '{tmp.gameObject.name}' -> CSV Key '{bestKey}'");
        }

        Debug.Log($"SUCCESS: Processed {selected.name}. Assigned {textCount} elements via fuzzy matching.");
    }

    private static string DetermineTableName(string panelName)
    {
        if (panelName.Contains("Upgrade")) return "UpgradeMenuTable";
        if (panelName.Contains("Buff")) return "BuffMenuTable";
        if (panelName.Contains("Music")) return "MusicMenuTable";
        if (panelName.Contains("Settings") || panelName.Contains("Pause")) return "SettingsMenuTable";
        return null;
    }

    private static string GetBestMatch(string goName, List<string> keys)
    {
        // Strip common UI suffixes and normalize
        string normGo = goName.Replace(" ", "").Replace("_", "").Replace("Text", "").Replace("Button", "").Replace("TMP", "").ToLower();

        string bestMatch = null;
        int bestScore = int.MaxValue;

        foreach (var key in keys)
        {
            string normKey = key.Replace(" ", "").Replace("_", "").ToLower();
            if (normGo == normKey) return key; // Exact normalized match

            bool contains = normGo.Contains(normKey) || normKey.Contains(normGo);
            int distance = ComputeLevenshteinDistance(normGo, normKey);

            // Strongly favor strings that contain one another
            int score = contains ? distance - 20 : distance;

            if (score < bestScore)
            {
                bestScore = score;
                bestMatch = key;
            }
        }
        return bestMatch;
    }

    private static int ComputeLevenshteinDistance(string s, string t)
    {
        int n = s.Length, m = t.Length;
        int[,] d = new int[n + 1, m + 1];
        if (n == 0) return m;
        if (m == 0) return n;
        for (int i = 0; i <= n; d[i, 0] = i++) ;
        for (int j = 0; j <= m; d[0, j] = j++) ;
        for (int i = 1; i <= n; i++)
        {
            for (int j = 1; j <= m; j++)
            {
                int cost = (t[j - 1] == s[i - 1]) ? 0 : 1;
                d[i, j] = Mathf.Min(Mathf.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
            }
        }
        return d[n, m];
    }

    private static void BindTextEvent(LocalizeStringEvent locEvent, TextMeshProUGUI tmp)
    {
        while (locEvent.OnUpdateString.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(locEvent.OnUpdateString, 0);

        MethodInfo textSetter = typeof(TextMeshProUGUI).GetProperty("text").GetSetMethod();
        UnityAction<string> action = (UnityAction<string>)System.Delegate.CreateDelegate(typeof(UnityAction<string>), tmp, textSetter);
        UnityEventTools.AddPersistentListener(locEvent.OnUpdateString, action);
    }
}