#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TilePuzzle.Editor
{
    /// <summary>
    /// Applies the warm tabletop / restrained wooden-puzzle presentation to
    /// prefab originals without replacing instances or Inspector event wiring.
    /// </summary>
    public static class LightThemePrefabMigration
    {
        private const string MainMenuPrefab =
            "Assets/_project/Prefabs/Screens/MainMenuScreen.prefab";
        private const string TilePrefab =
            "Assets/_project/Prefabs/Components/Tile.prefab";

        private static readonly string[] PrefabPaths =
        {
            MainMenuPrefab,
            "Assets/_project/Prefabs/Screens/GameScreen.prefab",
            "Assets/_project/Prefabs/Overlays/PlayerEntryPanel.prefab",
            "Assets/_project/Prefabs/Overlays/RankingScreen.prefab",
            "Assets/_project/Prefabs/Popups/ResultPopup.prefab",
            "Assets/_project/Prefabs/Components/RankingRow.prefab",
            TilePrefab
        };

        [MenuItem("Tools/Tile Puzzle/UI/Apply Wood UI Theme")]
        private static void RunFromMenu()
        {
            RunFromCommandLine();
        }

        public static void RunFromCommandLine()
        {
            ApplyToKnownPrefabs();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "[LightThemePrefabMigration] PASS: warm tabletop puzzle UI applied.");
        }

        public static void ApplyToKnownPrefabs()
        {
            PuzzleUiTheme theme = LoadOrCreateThemeAsset();
            SuitFontImporter.ConnectIncludedFonts(
                theme, overwriteExisting: true);
            foreach (string prefabPath in PrefabPaths)
            {
                ApplyToPrefab(prefabPath, theme);
            }
        }

        internal static PuzzleUiTheme LoadOrCreateThemeAsset()
        {
            PuzzleUiTheme theme = AssetDatabase.LoadAssetAtPath<PuzzleUiTheme>(
                PuzzleUiTheme.DefaultAssetPath);
            if (theme != null)
            {
                return theme;
            }

            EnsureAssetFolder("Assets/_project/UI");
            EnsureAssetFolder("Assets/_project/UI/Theme");
            theme = ScriptableObject.CreateInstance<PuzzleUiTheme>();
            theme.name = "PuzzleUiTheme";
            theme.backgroundOption = PuzzleBackgroundOption.WarmWhite;
            theme.mainBackground = PuzzleUiTheme.DefaultMainBackground;
            theme.pureWhiteBackground = PuzzleUiTheme.DefaultPureWhite;
            theme.secondaryBackground =
                PuzzleUiTheme.DefaultSecondaryBackground;
            theme.surface = PuzzleUiTheme.DefaultSurface;
            theme.boardFrame = PuzzleUiTheme.DefaultBoardFrame;
            theme.boardRecess = PuzzleUiTheme.DefaultBoardRecess;
            theme.normalTile = PuzzleUiTheme.DefaultTile;
            theme.tileHighlight = PuzzleUiTheme.DefaultTileHighlight;
            theme.primaryText = PuzzleUiTheme.DefaultPrimaryText;
            theme.secondaryText = PuzzleUiTheme.DefaultSecondaryText;
            theme.primaryAccent = PuzzleUiTheme.DefaultAccent;
            theme.accentPressed = PuzzleUiTheme.DefaultAccentPressed;
            theme.reward = PuzzleUiTheme.DefaultReward;
            theme.jumpPositive = PuzzleUiTheme.DefaultJump;
            theme.jumpActive = PuzzleUiTheme.DefaultJumpActive;
            theme.warningBlocked = PuzzleUiTheme.DefaultWarning;
            theme.neutralBorder = PuzzleUiTheme.DefaultBorder;
            theme.disabled = PuzzleUiTheme.DefaultDisabled;
            theme.fogOverlay = PuzzleUiTheme.DefaultFog;
            theme.modalScrim = PuzzleUiTheme.DefaultModalScrim;
            AssetDatabase.CreateAsset(theme, PuzzleUiTheme.DefaultAssetPath);
            EditorUtility.SetDirty(theme);
            return theme;
        }

        private static void EnsureAssetFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int separator = path.LastIndexOf('/');
            string parent = path.Substring(0, separator);
            string name = path.Substring(separator + 1);
            EnsureAssetFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static void ApplyToPrefab(
            string prefabPath,
            PuzzleUiTheme theme)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                if (prefabPath == MainMenuPrefab)
                {
                    ConfigureStageCards(root, theme);
                }

                if (prefabPath == TilePrefab)
                {
                    ApplyTile(root, theme);
                }
                else
                {
                    ApplyImages(root, prefabPath, theme);
                    ApplyButtons(root, theme);
                    ApplyTexts(root, theme);
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ApplyImages(
            GameObject root,
            string prefabPath,
            PuzzleUiTheme theme)
        {
            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.GetComponent<Button>() != null
                    || image.GetComponentInParent<TileView>(true) != null
                    || image.gameObject.name.StartsWith(
                        "MiniCell", StringComparison.Ordinal))
                {
                    continue;
                }

                string objectName = image.gameObject.name;
                if (image.transform == root.transform)
                {
                    image.color = prefabPath.EndsWith(
                        "ResultPopup.prefab", StringComparison.Ordinal)
                        ? theme.modalScrim
                        : theme.ActiveBackground;
                }
                else if (objectName == "BackConfirmationPanel")
                {
                    image.color = theme.modalScrim;
                }
                else if (IsGiftGraphic(objectName))
                {
                    continue;
                }
                else if (objectName == "BoardPanel"
                         || objectName == "StageMiniBoard")
                {
                    image.color = theme.boardRecess;
                    ConfigureBoardFrame(image, theme);
                }
                else if (objectName == "DemoBoardArea")
                {
                    image.color = new Color(0f, 0f, 0f, 0f);
                }
                else if (objectName == "Header"
                         || objectName == "Background")
                {
                    image.color = theme.secondaryBackground;
                }
                else if (IsSurface(objectName))
                {
                    image.color = theme.surface;
                    ConfigureSurface(image, theme);
                }
                else if (image.GetComponentInParent<Scrollbar>(true) != null)
                {
                    image.color = objectName == "Handle"
                        ? theme.primaryAccent
                        : theme.secondaryBackground;
                }
                else if (objectName == "ScrollView"
                         || objectName == "Viewport"
                         || objectName == "Content")
                {
                    image.color = theme.secondaryBackground;
                }
                else if (image.color.a > 0.02f
                         && Luminance(image.color) < 0.42f)
                {
                    image.color = theme.surface;
                }
            }
        }

        private static void ApplyButtons(GameObject root, PuzzleUiTheme theme)
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.GetComponentInParent<TileView>(true) != null) continue;

                string objectName = button.gameObject.name;
                bool primary = IsPrimaryButton(objectName);
                bool ability = IsAbilityButton(objectName);
                bool stageCard = objectName == "Stage3Button"
                                 || objectName == "Stage4Button"
                                 || objectName == "Stage5Button";
                if (button.image != null)
                {
                    button.image.color = primary
                        ? theme.primaryAccent
                        : theme.surface;
                }

                Outline outline = button.GetComponent<Outline>()
                                  ?? button.gameObject.AddComponent<Outline>();
                outline.enabled = true;
                outline.effectColor = ability
                    ? theme.jumpPositive
                    : primary ? theme.accentPressed : theme.neutralBorder;
                outline.effectDistance = stageCard
                    ? new Vector2(2f, -2f)
                    : new Vector2(1f, -1f);
                outline.useGraphicAlpha = false;

                Shadow shadow = GetOrAddPlainShadow(button.gameObject);
                shadow.effectColor = new Color(0.23f, 0.17f, 0.12f, 0.13f);
                shadow.effectDistance = stageCard
                    ? new Vector2(0f, -3f)
                    : new Vector2(0f, -2f);
                shadow.useGraphicAlpha = true;

                ColorBlock colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = primary
                    ? new Color(1f, 1f, 1f, 0.92f)
                    : theme.secondaryBackground;
                colors.pressedColor = primary
                    ? new Color(0.78f, 0.84f, 0.76f, 1f)
                    : new Color(0.88f, 0.85f, 0.79f, 1f);
                colors.selectedColor = colors.highlightedColor;
                colors.disabledColor = new Color(
                    theme.disabled.r, theme.disabled.g, theme.disabled.b, 0.64f);
                colors.colorMultiplier = 1f;
                colors.fadeDuration = 0.08f;
                button.colors = colors;
            }
        }

        private static void ApplyTexts(GameObject root, PuzzleUiTheme theme)
        {
            foreach (Text text in root.GetComponentsInChildren<Text>(true))
            {
                if (text.GetComponentInParent<TileView>(true) != null) continue;

                Button parentButton = text.GetComponentInParent<Button>(true);
                if (parentButton != null)
                {
                    if (text.gameObject.name == "StageCardCaption")
                    {
                        text.color = theme.secondaryText;
                        text.font = theme.ResolveSecondary(text.font);
                        text.fontStyle = FontStyle.Normal;
                        continue;
                    }
                    bool primary = IsPrimaryButton(parentButton.gameObject.name);
                    text.color = primary ? Color.white : theme.primaryText;
                    text.font = theme.ResolveButton(text.font);
                    text.fontStyle = FontStyle.Normal;
                    continue;
                }

                string objectName = text.gameObject.name;
                bool title = objectName.IndexOf(
                    "Title", StringComparison.OrdinalIgnoreCase) >= 0;
                bool secondary = IsSecondaryText(objectName);
                text.color = secondary
                    ? theme.secondaryText
                    : theme.primaryText;
                text.font = title
                    ? theme.ResolveTitle(text.font)
                    : secondary
                        ? theme.ResolveSecondary(text.font)
                        : theme.ResolveBody(text.font);
                text.fontStyle = FontStyle.Normal;
            }
        }

        private static void ApplyTile(GameObject root, PuzzleUiTheme theme)
        {
            TileView tile = root.GetComponent<TileView>();
            Image background = root.GetComponent<Image>();
            Button button = root.GetComponent<Button>();
            Text number = root.transform.Find("NumberText")?.GetComponent<Text>();
            Transform gift = root.transform.Find("RewardGiftBackground");
            if (tile == null || background == null || button == null || number == null)
            {
                throw new InvalidOperationException(
                    "Tile prefab does not match the expected hierarchy.");
            }

            background.color = theme.normalTile;
            number.color = theme.primaryText;
            number.font = theme.ResolveTileNumber(number.font);
            number.fontStyle = FontStyle.Normal;
            number.resizeTextForBestFit = true;
            number.resizeTextMinSize = 10;
            number.resizeTextMaxSize = theme.tileNumberMax3x3;

            Outline outline = root.GetComponent<Outline>()
                              ?? root.AddComponent<Outline>();
            outline.effectColor = theme.neutralBorder;
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = false;

            Outline[] outlines = root.GetComponents<Outline>();
            Outline undoLockOutline = outlines.Length > 1
                ? outlines[1]
                : root.AddComponent<Outline>();
            undoLockOutline.enabled = false;
            undoLockOutline.effectColor = theme.warningBlocked;
            undoLockOutline.effectDistance = new Vector2(7f, -7f);
            undoLockOutline.useGraphicAlpha = false;

            Shadow shadow = GetOrAddPlainShadow(root);
            shadow.effectColor = new Color(0.25f, 0.16f, 0.09f, 0.22f);
            shadow.effectDistance = theme.tileShadow3x3;
            shadow.useGraphicAlpha = true;

            Image highlight = EnsureImageChild(
                root.transform, "TileHighlight");
            RectTransform highlightRect = highlight.rectTransform;
            highlightRect.anchorMin = new Vector2(0.06f, 0.88f);
            highlightRect.anchorMax = new Vector2(0.94f, 0.96f);
            highlightRect.offsetMin = Vector2.zero;
            highlightRect.offsetMax = Vector2.zero;
            highlight.color = theme.tileHighlight;
            highlight.raycastTarget = false;

            Image fog = EnsureImageChild(root.transform, "FogOverlay");
            Stretch(fog.rectTransform);
            fog.color = theme.fogOverlay;
            fog.raycastTarget = false;
            fog.gameObject.SetActive(false);

            Text marker = EnsureTextChild(
                root.transform, number, "StateMarkerText");
            RectTransform markerRect = marker.rectTransform;
            markerRect.anchorMin = new Vector2(0.58f, 0.6f);
            markerRect.anchorMax = new Vector2(0.94f, 0.94f);
            markerRect.offsetMin = Vector2.zero;
            markerRect.offsetMax = Vector2.zero;
            marker.alignment = TextAnchor.UpperRight;
            marker.fontSize = 28;
            marker.resizeTextForBestFit = true;
            marker.resizeTextMinSize = 8;
            marker.resizeTextMaxSize = 28;
            marker.font = theme.ResolveButton(marker.font);
            marker.fontStyle = FontStyle.Normal;
            marker.raycastTarget = false;
            marker.gameObject.SetActive(false);

            Text undoMarker = EnsureTextChild(
                root.transform, number, "UndoLockMarkerText");
            RectTransform undoMarkerRect = undoMarker.rectTransform;
            undoMarkerRect.anchorMin = new Vector2(0.06f, 0.6f);
            undoMarkerRect.anchorMax = new Vector2(0.42f, 0.94f);
            undoMarkerRect.offsetMin = Vector2.zero;
            undoMarkerRect.offsetMax = Vector2.zero;
            undoMarker.alignment = TextAnchor.UpperLeft;
            undoMarker.fontSize = 28;
            undoMarker.resizeTextForBestFit = true;
            undoMarker.resizeTextMinSize = 8;
            undoMarker.resizeTextMaxSize = 28;
            undoMarker.font = theme.ResolveButton(undoMarker.font);
            undoMarker.fontStyle = FontStyle.Normal;
            undoMarker.color = theme.warningBlocked;
            undoMarker.raycastTarget = false;
            undoMarker.gameObject.SetActive(false);

            highlight.transform.SetAsFirstSibling();
            if (gift != null)
            {
                foreach (Image giftImage in
                         gift.GetComponentsInChildren<Image>(true))
                {
                    Color reward = theme.reward;
                    reward.a = giftImage.gameObject.name == "GiftRibbon"
                        ? 0.55f : 0.32f;
                    giftImage.color = reward;
                    giftImage.raycastTarget = false;
                }
                fog.transform.SetSiblingIndex(gift.GetSiblingIndex() + 1);
            }
            number.transform.SetAsLastSibling();
            marker.transform.SetAsLastSibling();
            undoMarker.transform.SetAsLastSibling();

            SetReference(tile, "tileHighlightImage", highlight);
            SetReference(tile, "fogOverlay", fog);
            SetReference(tile, "stateOutline", outline);
            SetReference(tile, "undoLockOutline", undoLockOutline);
            SetReference(tile, "tileShadow", shadow);
            SetReference(tile, "stateMarkerText", marker);
            SetReference(tile, "undoLockMarkerText", undoMarker);

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.98f, 0.94f, 1f);
            colors.pressedColor = new Color(0.9f, 0.84f, 0.74f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = Color.white;
            colors.fadeDuration = 0.06f;
            button.colors = colors;
        }

        private static void ConfigureStageCards(
            GameObject root,
            PuzzleUiTheme theme)
        {
            Transform panel = FindNamed(root.transform, "StageSelectionPanel");
            if (panel is RectTransform panelRect)
            {
                ConfigureRect(panelRect, new Vector2(0f, 360f),
                    new Vector2(820f, 300f));
            }

            ConfigureStageCard(root.transform, "Stage3Button", 3,
                new Vector2(-255f, 0f), "입문", theme);
            ConfigureStageCard(root.transform, "Stage4Button", 4,
                Vector2.zero, "도전", theme);
            ConfigureStageCard(root.transform, "Stage5Button", 5,
                new Vector2(255f, 0f), "숙련", theme);
        }

        private static void ConfigureStageCard(
            Transform root,
            string buttonName,
            int gridSize,
            Vector2 position,
            string subtitle,
            PuzzleUiTheme theme)
        {
            Transform found = FindNamed(root, buttonName);
            Button button = found != null ? found.GetComponent<Button>() : null;
            if (button == null) return;

            RectTransform buttonRect = button.GetComponent<RectTransform>();
            ConfigureRect(buttonRect, position, new Vector2(230f, 280f));
            Text label = button.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                ConfigureRect(label.rectTransform,
                    new Vector2(0f, 108f), new Vector2(205f, 45f));
                label.text = $"{gridSize}×{gridSize}";
                label.fontSize = 29;
                label.font = theme.ResolveTitle(label.font);
                label.fontStyle = FontStyle.Normal;
            }

            Image miniBoard = EnsureImageChild(
                button.transform, "StageMiniBoard");
            ConfigureRect(miniBoard.rectTransform,
                new Vector2(0f, 4f), new Vector2(158f, 158f));
            miniBoard.color = theme.boardRecess;
            miniBoard.raycastTarget = false;
            ConfigureBoardFrame(miniBoard, theme);

            GridLayoutGroup grid = miniBoard.GetComponent<GridLayoutGroup>()
                                   ?? miniBoard.gameObject.AddComponent<GridLayoutGroup>();
            const float spacing = 3f;
            const int padding = 7;
            float cell = (158f - (padding * 2f)
                                 - (spacing * (gridSize - 1))) / gridSize;
            grid.padding = new RectOffset(padding, padding, padding, padding);
            grid.spacing = new Vector2(spacing, spacing);
            grid.cellSize = new Vector2(cell, cell);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = gridSize;
            grid.childAlignment = TextAnchor.MiddleCenter;

            int required = gridSize * gridSize;
            for (int index = 0; index < required; index++)
            {
                Image cellImage = EnsureImageChild(
                    miniBoard.transform, $"MiniCell{index + 1:00}");
                cellImage.color = index == required - 1
                    ? new Color(theme.boardRecess.r,
                        theme.boardRecess.g,
                        theme.boardRecess.b,
                        0.42f)
                    : theme.normalTile;
                cellImage.raycastTarget = false;
            }
            for (int index = miniBoard.transform.childCount - 1;
                 index >= required;
                 index--)
            {
                Transform child = miniBoard.transform.GetChild(index);
                if (child.name.StartsWith("MiniCell", StringComparison.Ordinal))
                {
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }

            Text caption = EnsureTextChild(
                button.transform, label, "StageCardCaption");
            ConfigureRect(caption.rectTransform,
                new Vector2(0f, -110f), new Vector2(205f, 38f));
            caption.text = subtitle;
            caption.fontSize = 20;
            caption.fontStyle = FontStyle.Normal;
            caption.alignment = TextAnchor.MiddleCenter;
            caption.color = theme.secondaryText;
            caption.raycastTarget = false;
        }

        private static Image EnsureImageChild(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                return existing.GetComponent<Image>()
                       ?? existing.gameObject.AddComponent<Image>();
            }
            GameObject child = new GameObject(
                name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            child.layer = parent.gameObject.layer;
            child.transform.SetParent(parent, false);
            return child.GetComponent<Image>();
        }

        private static Text EnsureTextChild(
            Transform parent,
            Text template,
            string name)
        {
            Transform existing = parent.Find(name);
            Text text;
            if (existing != null)
            {
                text = existing.GetComponent<Text>()
                       ?? existing.gameObject.AddComponent<Text>();
            }
            else
            {
                GameObject child = new GameObject(
                    name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                child.layer = parent.gameObject.layer;
                child.transform.SetParent(parent, false);
                text = child.GetComponent<Text>();
            }
            if (template != null)
            {
                text.font = template.font;
                text.material = template.material;
            }
            return text;
        }

        private static void ConfigureBoardFrame(
            Image image,
            PuzzleUiTheme theme)
        {
            Outline outline = image.GetComponent<Outline>()
                              ?? image.gameObject.AddComponent<Outline>();
            outline.effectColor = theme.boardFrame;
            outline.effectDistance = image.gameObject.name == "StageMiniBoard"
                ? new Vector2(4f, -4f)
                : new Vector2(8f, -8f);
            outline.useGraphicAlpha = false;
            Shadow shadow = GetOrAddPlainShadow(image.gameObject);
            shadow.effectColor = new Color(0.2f, 0.13f, 0.08f, 0.2f);
            shadow.effectDistance = image.gameObject.name == "StageMiniBoard"
                ? new Vector2(0f, -3f)
                : new Vector2(0f, -6f);
            shadow.useGraphicAlpha = true;
        }

        private static void ConfigureSurface(
            Image image,
            PuzzleUiTheme theme)
        {
            Outline outline = image.GetComponent<Outline>()
                              ?? image.gameObject.AddComponent<Outline>();
            outline.effectColor = theme.neutralBorder;
            outline.effectDistance = new Vector2(1f, -1f);
            outline.useGraphicAlpha = false;
        }

        private static Shadow GetOrAddPlainShadow(GameObject target)
        {
            foreach (Shadow shadow in target.GetComponents<Shadow>())
            {
                if (shadow.GetType() == typeof(Shadow)) return shadow;
            }
            return target.AddComponent<Shadow>();
        }

        private static Transform FindNamed(Transform parent, string name)
        {
            foreach (Transform child in
                     parent.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name) return child;
            }
            return null;
        }

        private static void ConfigureRect(
            RectTransform rect,
            Vector2 position,
            Vector2 size)
        {
            if (rect == null) return;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetReference(
            UnityEngine.Object target,
            string propertyName,
            UnityEngine.Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException(
                    $"{target.name} is missing serialized field {propertyName}.");
            }
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool IsGiftGraphic(string name)
        {
            return name.StartsWith("Gift", StringComparison.Ordinal)
                   || name == "RewardGiftBackground";
        }

        private static bool IsSurface(string name)
        {
            return name == "Dialog"
                   || name == "Panel"
                   || name == "GameSetupPanel"
                   || name == "StartPerkOverlay"
                   || name == "HardRuleGuidePanel"
                   || name == "RuleListPage"
                   || name == "RuleDetailPage";
        }

        private static bool IsPrimaryButton(string name)
        {
            return name == "StartButton"
                   || name == "SetupConfirmButton"
                   || name == "HardSetupConfirmButton"
                   || name == "LoginButton"
                   || name == "AcknowledgeButton"
                   || name == "NextStageButton"
                   || name == "SpecialConfirmButton";
        }

        private static bool IsAbilityButton(string name)
        {
            return name == "ExchangeButton"
                   || name == "JumpButton"
                   || name == "TutorialExchangeActionButton"
                   || name == "TutorialJumpActionButton";
        }

        private static bool IsSecondaryText(string name)
        {
            return name.IndexOf("Description", StringComparison.OrdinalIgnoreCase) >= 0
                   || name.IndexOf("Body", StringComparison.OrdinalIgnoreCase) >= 0
                   || name.IndexOf("Status", StringComparison.OrdinalIgnoreCase) >= 0
                   || name.IndexOf("Guide", StringComparison.OrdinalIgnoreCase) >= 0
                   || name.IndexOf("Summary", StringComparison.OrdinalIgnoreCase) >= 0
                   || name.IndexOf("Notice", StringComparison.OrdinalIgnoreCase) >= 0
                   || name.IndexOf("Message", StringComparison.OrdinalIgnoreCase) >= 0
                   || name.IndexOf("Caption", StringComparison.OrdinalIgnoreCase) >= 0
                   || name.IndexOf("PlayerId", StringComparison.OrdinalIgnoreCase) >= 0
                   || name.IndexOf("Time", StringComparison.OrdinalIgnoreCase) >= 0
                   || name.IndexOf("MoveCount", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static float Luminance(Color color)
        {
            return color.r * 0.2126f + color.g * 0.7152f + color.b * 0.0722f;
        }
    }
}
#endif
