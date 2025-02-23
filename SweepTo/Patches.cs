using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using KMod;
using PeterHan.PLib.Core;
using PeterHan.PLib.UI;

namespace SweepTo
{
    public class SweepToPatches : UserMod2
    {
        public static string selectedStorageName = "";
        private static List<string> storageNamesList = new List<string>();

        private static GameObject dropdownContainer;
        private static GameObject dropdownContent;
        private static PButton dropdownButton;

        private static void CreateDropdownUI()
        {
            // Create container for all UI
            dropdownContainer = new PPanel("DropdownContainer")
            {
                Direction = PanelDirection.Vertical,
                Alignment = TextAnchor.UpperCenter,
                Spacing = 5,
                FlexSize = Vector2.right
            }.Build();

            Debug.Log(dropdownContainer.gameObject.transform.position);

            // Create button to display selected storage name and to toggle list of names
            // Keep as PButton to allow text change
            dropdownButton = new PButton("DropdownButton")
            {
                Text = GetDisplayText(selectedStorageName),
                OnClick = ToggleDropdownContent
            }.SetKleiBlueStyle();
            
            // Add game object to container
            dropdownButton.AddTo(dropdownContainer);

            // Create scroll pane to list all storage names
            dropdownContent = new PScrollPane("ScrollPane")
            {
                ScrollVertical = true,
            }.AddTo(dropdownContainer);

            // Start as inactive
            dropdownContent.SetActive(false);
            dropdownContainer.SetActive(false);
        }

        private static void ToggleDropdownContent(GameObject _)
        {
            dropdownContent.SetActive(!dropdownContent.activeSelf);
        }

        private static void RefreshContent()
        {
            // Remove previous list
            foreach (Transform child in dropdownContent.transform)
            {
                GameObject.Destroy(child.gameObject);
            }

            // Add empty button for all storages
            CreateOptionButton("");

            // Add button for each name in list
            foreach (var name in storageNamesList)
            {
                if (!string.IsNullOrEmpty(name))
                {
                    CreateOptionButton(name);
                }
            }
        }

        private static void CreateOptionButton(string storageName)
        {
            new PButton(storageName)
            {
                Text = GetDisplayText(storageName),
                OnClick = (go) => SelectOption(storageName)
            }.SetKleiBlueStyle()
            .AddTo(dropdownContent)
            .gameObject.AddComponent<LayoutElement>()
            .minHeight = 25;
        }

        private static void SelectOption(string name)
        {
            selectedStorageName = name;
            dropdownButton.Text = GetDisplayText(name);
            dropdownContent.SetActive(false);
        }

        private static string GetDisplayText(string name)
        {
            return string.IsNullOrEmpty(name) ? "All" :
                name.Length > 25 ? name.Substring(0, 22) + "..." : name;
        }

        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);
            PUtil.InitLibrary();
        }

        [HarmonyPatch(typeof(ClearTool), "OnPrefabInit")]
        public class ClearTool_OnPrefabInit_Patch
        {
            public static void Postfix()
            {
                CreateDropdownUI();
            }
        }

        [HarmonyPatch(typeof(ClearTool), "OnActivateTool")]
        public class ClearTool_OnActivateTool_Patch
        {
            public static void Prefix()
            {
                storageNamesList.Clear();
                var storageLockers = GameObject.FindObjectsOfType<StorageLocker>();
                HashSet<string> storageNames = new HashSet<string>();

                foreach (var storage in storageLockers)
                {
                    string name = storage.GetProperName();
                    // When there is no name, GetProperName returns this: <link="STORAGELOCKER">Storage Bin</link> or <link="STORAGELOCKERSMART">Smart Storage Bin</link>
                    // Only add for player given names
                    if (!string.IsNullOrEmpty(name) &&
                        !name.Contains("<link=\"STORAGELOCKER\">Storage Bin</link>") &&
                        !name.Contains("<link=\"STORAGELOCKERSMART\">Smart Storage Bin</link>"))
                    {
                        storageNames.Add(name);
                    }
                }

                List<string> namesList = storageNames.OrderBy(name => name).ToList();
                SweepToPatches.storageNamesList = namesList;
            }

            public static void Postfix()
            {
                Debug.Log("Creating UI");

                dropdownContainer.SetActive(true);
                RefreshContent();
            }
        }

        [HarmonyPatch(typeof(ClearTool), "OnDeactivateTool")]
        public static class ClearTool_OnDeactivateTool_Patch
        {
            public static void Postfix()
            {
                dropdownContainer.SetActive(false);
            }
        }
    }
}