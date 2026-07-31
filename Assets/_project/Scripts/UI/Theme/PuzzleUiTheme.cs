using UnityEngine;
using UnityEngine.UI;

namespace TilePuzzle
{
    public enum PuzzleBackgroundOption
    {
        WarmWhite,
        PureWhite
    }

    /// <summary>
    /// Shared visual tokens for the warm tabletop puzzle presentation.
    /// SUIT weights are stored by role; runtime resolvers keep a defensive
    /// fallback, while editor validation requires every slot to be connected.
    /// </summary>
    [CreateAssetMenu(
        fileName = "PuzzleUiTheme",
        menuName = "Tile Puzzle/UI/Puzzle UI Theme")]
    public sealed class PuzzleUiTheme : ScriptableObject
    {
        public const string DefaultAssetPath =
            "Assets/_project/UI/Theme/PuzzleUiTheme.asset";

        public static readonly Color32 DefaultMainBackground =
            new Color32(244, 241, 233, 255);
        public static readonly Color32 DefaultPureWhite =
            new Color32(255, 255, 255, 255);
        public static readonly Color32 DefaultSecondaryBackground =
            new Color32(236, 231, 221, 255);
        public static readonly Color32 DefaultSurface =
            new Color32(255, 253, 248, 255);
        public static readonly Color32 DefaultSelectedSurface =
            new Color32(232, 239, 228, 255);
        public static readonly Color32 DefaultBoardFrame =
            new Color32(185, 139, 96, 255);
        public static readonly Color32 DefaultBoardRecess =
            new Color32(216, 194, 166, 255);
        public static readonly Color32 DefaultTile =
            new Color32(235, 207, 168, 255);
        public static readonly Color32 DefaultTileHighlight =
            new Color32(245, 227, 198, 150);
        public static readonly Color32 DefaultPrimaryText =
            new Color32(58, 47, 40, 255);
        public static readonly Color32 DefaultSecondaryText =
            new Color32(115, 106, 98, 255);
        public static readonly Color32 DefaultAccent =
            new Color32(95, 115, 87, 255);
        public static readonly Color32 DefaultAccentPressed =
            new Color32(72, 89, 66, 255);
        public static readonly Color32 DefaultReward =
            new Color32(225, 184, 77, 255);
        public static readonly Color32 DefaultJump =
            new Color32(78, 148, 139, 255);
        public static readonly Color32 DefaultJumpActive =
            new Color32(63, 127, 118, 255);
        public static readonly Color32 DefaultWarning =
            new Color32(185, 94, 82, 255);
        public static readonly Color32 DefaultBorder =
            new Color32(217, 201, 176, 255);
        public static readonly Color32 DefaultDisabled =
            new Color32(199, 194, 184, 255);
        public static readonly Color32 DefaultFog =
            new Color32(58, 47, 40, 168);
        public static readonly Color32 DefaultModalScrim =
            new Color32(58, 47, 40, 166);

        [Header("Background")]
        public PuzzleBackgroundOption backgroundOption =
            PuzzleBackgroundOption.WarmWhite;

        [Header("SUIT static font slots")]
        public Font titleFont;
        public Font tileNumberFont;
        public Font buttonFont;
        public Font bodyFont;
        public Font secondaryFont;

        [Header("Palette")]
        public Color mainBackground = DefaultMainBackground;
        public Color pureWhiteBackground = DefaultPureWhite;
        public Color secondaryBackground = DefaultSecondaryBackground;
        public Color surface = DefaultSurface;
        public Color boardFrame = DefaultBoardFrame;
        public Color boardRecess = DefaultBoardRecess;
        public Color normalTile = DefaultTile;
        public Color tileHighlight = DefaultTileHighlight;
        public Color primaryText = DefaultPrimaryText;
        public Color secondaryText = DefaultSecondaryText;
        public Color primaryAccent = DefaultAccent;
        public Color accentPressed = DefaultAccentPressed;
        public Color reward = DefaultReward;
        public Color jumpPositive = DefaultJump;
        public Color jumpActive = DefaultJumpActive;
        public Color warningBlocked = DefaultWarning;
        public Color neutralBorder = DefaultBorder;
        public Color disabled = DefaultDisabled;
        public Color fogOverlay = DefaultFog;
        public Color modalScrim = DefaultModalScrim;

        [Header("Responsive tile effects")]
        [Range(0.9f, 1f)] public float pressedScale = 0.975f;
        public Vector2 tileShadow3x3 = new Vector2(0f, -4f);
        public Vector2 tileShadow4x4 = new Vector2(0f, -3f);
        public Vector2 tileShadow5x5 = new Vector2(0f, -2f);
        public int tileNumberMax3x3 = 72;
        public int tileNumberMax4x4 = 58;
        public int tileNumberMax5x5 = 44;

        public Color ActiveBackground =>
            backgroundOption == PuzzleBackgroundOption.PureWhite
                ? pureWhiteBackground
                : mainBackground;

        public Font ResolveTitle(Font fallback) =>
            titleFont != null ? titleFont : ResolveBody(fallback);

        public Font ResolveTileNumber(Font fallback) =>
            tileNumberFont != null ? tileNumberFont : ResolveTitle(fallback);

        public Font ResolveButton(Font fallback) =>
            buttonFont != null ? buttonFont : ResolveBody(fallback);

        public Font ResolveBody(Font fallback) =>
            bodyFont != null ? bodyFont : fallback;

        public Font ResolveSecondary(Font fallback) =>
            secondaryFont != null ? secondaryFont : ResolveBody(fallback);

        public static void ApplySegmentSelection(Button button, bool selected)
        {
            if (button == null) return;
            if (button.image != null)
            {
                button.image.color = selected
                    ? DefaultSelectedSurface
                    : DefaultSecondaryBackground;
            }

            Outline outline = button.GetComponent<Outline>();
            if (outline != null)
            {
                outline.enabled = true;
                outline.effectColor = selected
                    ? DefaultAccent
                    : DefaultBorder;
                outline.effectDistance = selected
                    ? new Vector2(4f, -4f)
                    : new Vector2(2f, -2f);
                outline.useGraphicAlpha = false;
            }

            Text label = button.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.color = selected
                    ? DefaultAccent
                    : DefaultPrimaryText;
                label.fontStyle = FontStyle.Normal;
            }
        }

        public static void ApplyJumpActionState(Button button, bool active)
        {
            if (button == null) return;
            if (button.image != null)
            {
                button.image.color = active
                    ? DefaultJumpActive
                    : DefaultSecondaryBackground;
            }

            Outline outline = button.GetComponent<Outline>();
            if (outline != null)
            {
                outline.enabled = true;
                outline.effectColor = active
                    ? DefaultJump
                    : DefaultJumpActive;
                outline.effectDistance = active
                    ? new Vector2(4f, -4f)
                    : new Vector2(2f, -2f);
                outline.useGraphicAlpha = false;
            }

            Text label = button.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.color = active
                    ? DefaultSurface
                    : DefaultJumpActive;
                label.fontStyle = FontStyle.Normal;
            }
        }
    }
}
