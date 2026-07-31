#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TilePuzzle.Editor
{
    /// <summary>Builds the shared back-navigation labels and game exit confirmation.</summary>
    public static class BackNavigationUiMigration
    {
        private const string MainMenuPrefab =
            "Assets/_project/Prefabs/Screens/MainMenuScreen.prefab";
        private const string GameScreenPrefab =
            "Assets/_project/Prefabs/Screens/GameScreen.prefab";
        private const string RankingPrefab =
            "Assets/_project/Prefabs/Overlays/RankingScreen.prefab";
        private const string ResultPrefab =
            "Assets/_project/Prefabs/Popups/ResultPopup.prefab";

        public static void RunFromCommandLine()
        {
            BuildMainMenuLabels();
            BuildGameBackConfirmation();
            SetBackLabel(RankingPrefab, "BackButton");
            SetBackLabel(ResultPrefab, "MainMenuButton");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BackNavigationUiMigration] PASS: unified back UI was created.");
        }

        private static void BuildMainMenuLabels()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(MainMenuPrefab);
            try
            {
                SetButtonLabel(FindNamed<Button>(root.transform, "ReturnToLoginButton"),
                    "돌아가기");
                SetButtonLabel(FindNamed<Button>(root.transform, "SetupBackButton"),
                    "돌아가기");
                PrefabUtility.SaveAsPrefabAsset(root, MainMenuPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void BuildGameBackConfirmation()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(GameScreenPrefab);
            try
            {
                GameScreenController controller = root.GetComponent<GameScreenController>();
                Button buttonTemplate = FindNamed<Button>(root.transform, "ContextActionButton")
                                        ?? FindNamed<Button>(root.transform, "HintButton");
                Text textTemplate = FindNamed<Text>(root.transform, "GuideText");
                Button backButton = FindNamed<Button>(root.transform, "MainMenuButton");
                if (controller == null || buttonTemplate == null
                    || textTemplate == null || backButton == null)
                {
                    throw new InvalidOperationException(
                        "GameScreen prefab does not match the expected hierarchy.");
                }

                SetButtonLabel(backButton, "돌아가기");

                Transform overlay = EnsurePanel(
                    root.transform, "BackConfirmationPanel",
                    new Color(0f, 0f, 0f, 0.78f));
                Stretch(overlay as RectTransform);

                Transform dialog = EnsurePanel(
                    overlay, "Dialog", PuzzleUiTheme.DefaultSurface);
                ConfigureRect(dialog as RectTransform, Vector2.zero,
                    new Vector2(820f, 520f));

                Text title = EnsureTextClone(
                    textTemplate, dialog, "TitleText",
                    new Vector2(0f, 150f), new Vector2(720f, 80f),
                    "게임에서 나갈까요?", 36);
                title.fontStyle = FontStyle.Normal;
                EnsureTextClone(
                    textTemplate, dialog, "MessageText",
                    new Vector2(0f, 50f), new Vector2(700f, 100f),
                    "현재 게임 진행 상황은 저장되지 않습니다.\n게임 설정 화면으로 돌아갑니다.", 24);
                Button confirm = EnsureButtonClone(
                    buttonTemplate, dialog, "BackConfirmButton",
                    new Vector2(-190f, -135f), new Vector2(330f, 90f),
                    "돌아가기");
                Button cancel = EnsureButtonClone(
                    buttonTemplate, dialog, "BackCancelButton",
                    new Vector2(190f, -135f), new Vector2(330f, 90f),
                    "계속하기");

                SetReference(controller, "backConfirmationPanel", overlay.gameObject);
                SetReference(controller, "backConfirmButton", confirm);
                SetReference(controller, "backCancelButton", cancel);
                overlay.gameObject.SetActive(false);
                overlay.SetAsLastSibling();
                PrefabUtility.SaveAsPrefabAsset(root, GameScreenPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SetBackLabel(string prefabPath, string buttonName)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Button button = FindNamed<Button>(root.transform, buttonName);
                if (button == null)
                {
                    throw new InvalidOperationException(
                        $"{prefabPath} is missing {buttonName}.");
                }
                SetButtonLabel(button, "돌아가기");
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Transform EnsurePanel(Transform parent, string name, Color color)
        {
            Transform panel = parent.Find(name);
            if (panel == null)
            {
                var created = new GameObject(name, typeof(RectTransform), typeof(Image));
                created.layer = 5;
                created.transform.SetParent(parent, false);
                panel = created.transform;
            }

            Image image = panel.GetComponent<Image>() ?? panel.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            return panel;
        }

        private static Text EnsureTextClone(
            Text template,
            Transform parent,
            string name,
            Vector2 position,
            Vector2 size,
            string value,
            int fontSize)
        {
            Transform existing = parent.Find(name);
            GameObject instance = existing != null
                ? existing.gameObject
                : UnityEngine.Object.Instantiate(template.gameObject, parent, false);
            instance.name = name;
            Text text = instance.GetComponent<Text>();
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            ConfigureRect(text.rectTransform, position, size);
            instance.SetActive(true);
            return text;
        }

        private static Button EnsureButtonClone(
            Button template,
            Transform parent,
            string name,
            Vector2 position,
            Vector2 size,
            string label)
        {
            Transform existing = parent.Find(name);
            GameObject instance = existing != null
                ? existing.gameObject
                : UnityEngine.Object.Instantiate(template.gameObject, parent, false);
            instance.name = name;
            Button button = instance.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.interactable = true;
            ConfigureRect(button.GetComponent<RectTransform>(), position, size);
            SetButtonLabel(button, label);
            instance.SetActive(true);
            return button;
        }

        private static void SetButtonLabel(Button button, string label)
        {
            if (button == null)
            {
                return;
            }

            Text text = button.GetComponentInChildren<Text>(true);
            if (text != null)
            {
                text.text = label;
                text.fontSize = Mathf.Min(text.fontSize, 28);
            }
        }

        private static void ConfigureRect(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private static void SetReference(
            UnityEngine.Object target,
            string field,
            UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                throw new MissingFieldException(target.GetType().Name, field);
            }
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T FindNamed<T>(Transform root, string name) where T : Component
        {
            T[] components = root.GetComponentsInChildren<T>(true);
            for (int index = 0; index < components.Length; index++)
            {
                if (components[index].gameObject.name == name)
                {
                    return components[index];
                }
            }
            return null;
        }
    }
}
#endif
