using PeterHan.PLib.Core;
using PeterHan.PLib.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SweepTo
{
    public class StorageSelectControl
    {
        private static readonly RectOffset ELEMENT_MARGIN = new RectOffset(2, 2, 2, 2);
        private static readonly RectOffset TITLE_MARGIN = new RectOffset(5, 5, 3, 3);
        internal const int INDENT = 24;
        internal static readonly Vector2 PANEL_SIZE = new Vector2(260.0f, 320.0f);
        private static readonly RectOffset OUTER_MARGIN = new RectOffset(6, 10, 6, 14);
        internal static readonly Vector2 ROW_SIZE = new Vector2(24.0f, 24.0f);
        internal const int ROW_SPACING = 2;
        internal static string DIALOG_TITLE = "Select storage to sweep to";

        // Returns true if all storages are selected to sweep to
        public bool IsAllSelected
        {
            get { return PCheckBox.GetCheckState(allStorage) == PCheckBox.STATE_CHECKED; }
        }
        // Returns number of named storages. Defaults to 0 when constructed until the first call to Update()
        public int StorageCount
        {
            get { return storageNamesList.Count; }
        }

        // Root panel of the whole control
        public GameObject RootPanel { get; }
        // Select all storage checkbox
        private GameObject allStorage;
        // Child panel where storage names are added
        private GameObject childPanel;
        // List of available storage names
        public List<string> storageNamesList;

        public StorageSelectControl()
        {
            var panel = new PPanel("StorageSelectPanel")
            {
                Direction = PanelDirection.Vertical,
                Alignment = TextAnchor.UpperLeft,
                Spacing = ROW_SPACING,
                FlexSize = Vector2.right,
                BackColor = PUITuning.Colors.BackgroundLight
            }.AddChild(new PCheckBox("SelectAll")
            {
                Text = STRINGS.UI.UISIDESCREENS.TREEFILTERABLESIDESCREEN.ALLBUTTON,
                CheckSize = ROW_SIZE,
                InitialState = PCheckBox.STATE_CHECKED,
                OnChecked = OnCheck,
                TextStyle = PUITuning.Fonts.TextDarkStyle
            }.AddOnRealize(obj => allStorage = obj)).AddOnRealize(obj => childPanel = obj);

            // Scroll panel
            var scrollPanel = new PScrollPane("ScrollPanel")
            {
                Child = panel,
                ScrollHorizontal = false,
                ScrollVertical = true,
                AlwaysShowVertical = true,
                TrackSize = 8.0f,
                FlexSize = Vector2.one
            };

            // Title bar
            var title = new PLabel("Title")
            {
                TextAlignment = TextAnchor.MiddleCenter,
                Text = DIALOG_TITLE,
                FlexSize = Vector2.one,
                Margin = TITLE_MARGIN
            }.SetKleiPinkColor().AddOnRealize(obj =>
            {
                var img = obj.AddOrGet<Image>();
                img.sprite = PUITuning.Images.BoxBorder;
                img.type = Image.Type.Sliced;
                img.preserveAspect = true;
            });

            RootPanel = new PRelativePanel("Border")
            {
                BackImage = PUITuning.Images.BoxBorder,
                ImageMode = Image.Type.Sliced,
                DynamicSize = false,
                BackColor = PUITuning.Colors.BackgroundLight
            }.AddChild(scrollPanel).AddChild(title).SetMargin(scrollPanel, OUTER_MARGIN)
                .SetLeftEdge(title, fraction: 0.0f).SetRightEdge(title, fraction: 1.0f)
                .SetLeftEdge(scrollPanel, fraction: 0.0f).SetRightEdge(scrollPanel, fraction: 1.0f)
                .SetTopEdge(title, fraction: 1.0f).SetBottomEdge(scrollPanel, fraction: 0.0f)
                .SetTopEdge(scrollPanel, below: title).Build();
            RootPanel.SetMinUISize(PANEL_SIZE);
            RootPanel.AddComponent<Canvas>();
            RootPanel.AddComponent<TypeSelectScreen>();
            RootPanel.SetActive(false);
        }

        public void Update()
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
            storageNamesList = namesList;
        }

        private void OnCheck(GameObject source, int state)
        {
            SetSelected(state == PCheckBox.STATE_UNCHECKED);
        }

        public void SetSelected(bool selected)
        {
            if (selected)
            {
                PCheckBox.SetCheckState(CheckBox, PCheckBox.STATE_CHECKED);
            }
            else
            {

            }
        }

        private sealed class TypeSelectScreen : KScreen
        {
            public TypeSelectScreen()
            {
                activateOnSpawn = true;
                ConsumeMouseScroll = true;
            }
        }
    }
}
