#if UNITY_EDITOR
using HillDrive.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HillDrive.Editor
{
    public static class Phase1HomeAndCustomizeBuilder
    {
        [MenuItem("HillDrive/UI/Build Phase 1 Home & Customize UI")]
        public static void BuildInMainMenu()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);
            var mmCtrl = Object.FindAnyObjectByType<MainMenuController>();
            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (mmCtrl == null || canvas == null)
            {
                Debug.LogError("[Phase1UI] MainMenuController or Canvas not found!");
                return;
            }

            // 1. Remove Graphic Mobile button from SettingsDrawer
            var qualityBtn = GameObject.Find("QualityBtn");
            if (qualityBtn != null) Object.DestroyImmediate(qualityBtn);

            // 2. Ensure Right Menu has exact 5 buttons: Start Game, Select Map, Settings, Customize, Quit
            var startBtn = GameObject.Find("StartBtn")?.GetComponent<RectTransform>();
            var routesBtn = GameObject.Find("RoutesBtn")?.GetComponent<RectTransform>();
            var settingsBtn = GameObject.Find("SettingsBtn")?.GetComponent<RectTransform>();
            var quitBtn = GameObject.Find("QuitBtn")?.GetComponent<RectTransform>();
            Transform menuParent = startBtn != null ? startBtn.parent : canvas.transform;

            var existingCustBtn = GameObject.Find("CustomizeBtn");
            if (existingCustBtn != null) Object.DestroyImmediate(existingCustBtn);

            Button customizeBtnComp = null;
            if (settingsBtn != null)
            {
                var custGo = Object.Instantiate(settingsBtn.gameObject, menuParent);
                custGo.name = "CustomizeBtn";
                var custImg = custGo.GetComponent<Image>();
                if (custImg != null) custImg.color = new Color(0.16f, 0.44f, 0.68f, 0.96f);
                var tmp = custGo.GetComponentInChildren<TextMeshProUGUI>(true);
                if (tmp != null) tmp.text = "CUSTOMIZE";
                customizeBtnComp = custGo.GetComponent<Button>();

                // Cleanly space all 5 buttons vertically on the right side
                RectTransform[] ordered = { startBtn, routesBtn, settingsBtn, custGo.GetComponent<RectTransform>(), quitBtn };
                float startY = 175f;
                float stepY = 86f;
                for (int i = 0; i < ordered.Length; i++)
                {
                    if (ordered[i] == null) continue;
                    Vector2 ap = ordered[i].anchoredPosition;
                    ordered[i].anchoredPosition = new Vector2(ap.x, startY - i * stepY);
                    ordered[i].sizeDelta = new Vector2(ordered[i].sizeDelta.x, 72f);
                }
            }

            // 3. Build CustomizePanel (Right-side mobile-friendly panel, inactive by default)
            var oldCustPanel = GameObject.Find("CustomizePanel");
            if (oldCustPanel != null) Object.DestroyImmediate(oldCustPanel);

            var custPanel = new GameObject("CustomizePanel", typeof(RectTransform), typeof(Image), typeof(VehicleCustomizeUI));
            custPanel.transform.SetParent(canvas.transform, false);
            var cpRt = custPanel.GetComponent<RectTransform>();
            cpRt.anchorMin = new Vector2(1f, 0.5f);
            cpRt.anchorMax = new Vector2(1f, 0.5f);
            cpRt.pivot = new Vector2(1f, 0.5f);
            cpRt.anchoredPosition = new Vector2(-24f, 0f);
            cpRt.sizeDelta = new Vector2(560f, 640f);
            custPanel.GetComponent<Image>().color = new Color(0.06f, 0.08f, 0.12f, 0.95f);

            // Header
            var headerTmp = CreateTmp(custPanel.transform, "HeaderTitle", "VEHICLE CUSTOMIZATION", 26, new Color(0.98f, 0.82f, 0.24f),
                new Vector2(0f, 285f), new Vector2(520f, 44f));

            // Scrollable Category Tabs Row
            var catScroll = CreateScrollArea(custPanel.transform, "CategoryScroll", new Vector2(0f, 222f), new Vector2(520f, 56f), true);
            var hlg = catScroll.content.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            catScroll.content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Category Sub-header
            var catHeaderTmp = CreateTmp(custPanel.transform, "CategoryHeader", "BODY COLOR", 20, Color.white,
                new Vector2(0f, 168f), new Vector2(520f, 34f));

            // Scrollable Options Grid
            var optScroll = CreateScrollArea(custPanel.transform, "OptionsScroll", new Vector2(0f, -15f), new Vector2(520f, 300f), false);
            var glg = optScroll.content.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(158f, 64f);
            glg.spacing = new Vector2(10f, 10f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            optScroll.content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Text Input Group (for Number Plate & Rear Window Text)
            var txtGroup = new GameObject("TextInputGroup", typeof(RectTransform));
            txtGroup.transform.SetParent(custPanel.transform, false);
            var tgRt = txtGroup.GetComponent<RectTransform>();
            tgRt.anchoredPosition = new Vector2(0f, 10f);
            tgRt.sizeDelta = new Vector2(480f, 160f);
            var txtLbl = CreateTmp(txtGroup.transform, "InputLabel", "ENTER TEXT", 20, Color.white, new Vector2(0f, 45f), new Vector2(460f, 36f));

            var inputGo = new GameObject("InputField", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            inputGo.transform.SetParent(txtGroup.transform, false);
            var inRt = inputGo.GetComponent<RectTransform>();
            inRt.anchoredPosition = new Vector2(0f, -15f);
            inRt.sizeDelta = new Vector2(440f, 64f);
            inputGo.GetComponent<Image>().color = new Color(0.14f, 0.18f, 0.24f, 1f);

            var textArea = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            textArea.transform.SetParent(inputGo.transform, false);
            var taRt = textArea.GetComponent<RectTransform>();
            taRt.anchorMin = Vector2.zero;
            taRt.anchorMax = Vector2.one;
            taRt.offsetMin = new Vector2(12f, 6f);
            taRt.offsetMax = new Vector2(-12f, -6f);

            var inText = CreateTmp(textArea.transform, "Text", "", 26, Color.white, Vector2.zero, Vector2.zero);
            inText.rectTransform.anchorMin = Vector2.zero;
            inText.rectTransform.anchorMax = Vector2.one;
            inText.rectTransform.offsetMin = Vector2.zero;
            inText.rectTransform.offsetMax = Vector2.zero;

            var tmpInput = inputGo.GetComponent<TMP_InputField>();
            tmpInput.textViewport = taRt;
            tmpInput.textComponent = inText;
            txtGroup.SetActive(false);

            // Bottom Action Buttons: APPLY, RESET, BACK
            var applyBtn = CreateButton(custPanel.transform, "ApplyBtn", "APPLY", new Vector2(-165f, -265f), new Vector2(150f, 60f), new Color(0.16f, 0.58f, 0.30f, 1f));
            var resetBtn = CreateButton(custPanel.transform, "ResetBtn", "RESET", new Vector2(0f, -265f), new Vector2(150f, 60f), new Color(0.68f, 0.42f, 0.12f, 1f));
            var backBtn = CreateButton(custPanel.transform, "BackBtn", "BACK", new Vector2(165f, -265f), new Vector2(150f, 60f), new Color(0.45f, 0.20f, 0.20f, 1f));

            // Wire VehicleCustomizeUI
            var custUi = custPanel.GetComponent<VehicleCustomizeUI>();
            var soUi = new SerializedObject(custUi);
            soUi.FindProperty("categoryTabContainer").objectReferenceValue = catScroll.content;
            soUi.FindProperty("optionsContainer").objectReferenceValue = optScroll.content;
            soUi.FindProperty("textInputGroup").objectReferenceValue = txtGroup;
            soUi.FindProperty("textInputField").objectReferenceValue = tmpInput;
            soUi.FindProperty("textInputLabel").objectReferenceValue = txtLbl;
            soUi.FindProperty("categoryHeaderLabel").objectReferenceValue = catHeaderTmp;
            soUi.FindProperty("applyButton").objectReferenceValue = applyBtn;
            soUi.FindProperty("resetButton").objectReferenceValue = resetBtn;
            soUi.FindProperty("backButton").objectReferenceValue = backBtn;
            soUi.ApplyModifiedPropertiesWithoutUndo();

            custPanel.SetActive(false);

            // Wire MainMenuController
            var soMm = new SerializedObject(mmCtrl);
            if (customizeBtnComp != null) soMm.FindProperty("customizeButton").objectReferenceValue = customizeBtnComp;
            if (menuParent != null && menuParent != canvas.transform)
                soMm.FindProperty("rightMenuPanel").objectReferenceValue = menuParent.gameObject;
            soMm.FindProperty("customizePanel").objectReferenceValue = custUi;
            soMm.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Phase1UI] Built 5-button Main Menu, removed QualityBtn, and wired CustomizePanel!");
        }

        private static TextMeshProUGUI CreateTmp(Transform parent, string name, string text, int size, Color col, Vector2 pos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = col;
            return tmp;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 sizeDelta, Color bg)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            go.GetComponent<Image>().color = bg;
            var tmp = CreateTmp(go.transform, "Text", label, 22, Color.white, Vector2.zero, Vector2.zero);
            tmp.rectTransform.anchorMin = Vector2.zero;
            tmp.rectTransform.anchorMax = Vector2.one;
            return go.GetComponent<Button>();
        }

        private static ScrollRect CreateScrollArea(Transform parent, string name, Vector2 pos, Vector2 sizeDelta, bool horizontal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            go.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.03f);
            go.GetComponent<Mask>().showMaskGraphic = true;

            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(go.transform, false);
            var cRt = content.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(horizontal ? 0f : 1f, 1f);
            cRt.pivot = new Vector2(0f, 1f);
            cRt.anchoredPosition = Vector2.zero;
            cRt.sizeDelta = new Vector2(sizeDelta.x, sizeDelta.y);

            var sr = go.GetComponent<ScrollRect>();
            sr.content = cRt;
            sr.horizontal = horizontal;
            sr.vertical = !horizontal;
            return sr;
        }
    }
}
#endif
