using System.Collections.Generic;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Dropdown))]
public class DropdownLocalizer : MonoBehaviour
{
    public void UpdateDropdownOptions(IList<string> localizedStrings)
    {
        TMP_Dropdown dropdown = GetComponent<TMP_Dropdown>();
        dropdown.ClearOptions();
        dropdown.AddOptions(new List<string>(localizedStrings));
    }
}