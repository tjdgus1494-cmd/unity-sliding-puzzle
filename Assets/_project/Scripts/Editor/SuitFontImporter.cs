#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TilePuzzle.Editor
{
    /// <summary>
    /// Imports only the official, static SUIT TTF release and connects each
    /// weight to its explicit PuzzleUiTheme role. Nothing runs on editor load.
    /// </summary>
    public static class SuitFontImporter
    {
        public const string SuitRoot =
            "Assets/_project/UI/Fonts/SUIT";
        public const string OfficialVersion = "2.0.5";
        public const string OfficialDownloadUrl =
            "https://github.com/sun-typeface/SUIT/releases/download/v2.0.5/SUIT-ttf.zip";
        public const string ExpectedZipSha256 =
            "9E2AC954CB59F0E6CBA0CB811B70877EEDDE9A9364BE4CD17181E93878CF133D";

        public const string ExtraBoldPath =
            SuitRoot + "/SUIT-ExtraBold.ttf";
        public const string BoldPath =
            SuitRoot + "/SUIT-Bold.ttf";
        public const string SemiBoldPath =
            SuitRoot + "/SUIT-SemiBold.ttf";
        public const string MediumPath =
            SuitRoot + "/SUIT-Medium.ttf";
        public const string RegularPath =
            SuitRoot + "/SUIT-Regular.ttf";

        private static readonly string[] RequiredFiles =
        {
            "SUIT-Regular.ttf",
            "SUIT-Medium.ttf",
            "SUIT-SemiBold.ttf",
            "SUIT-Bold.ttf",
            "SUIT-ExtraBold.ttf"
        };

        [MenuItem("Tools/Tile Puzzle/UI/Download and Import SUIT")]
        private static void DownloadAndImportFromMenu()
        {
            try
            {
                DownloadOfficialRelease();
                AssetDatabase.Refresh(
                    ImportAssetOptions.ForceSynchronousImport);
                ConnectIncludedFontsToTheme(overwriteExisting: true);
                Debug.Log(
                    "[SuitFontImporter] PASS: official SUIT 2.0.5 static TTFs "
                    + "were imported and connected by weight.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                throw;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("Tools/Tile Puzzle/UI/Connect Included SUIT Fonts")]
        private static void ConnectIncludedFontsFromMenu()
        {
            AssetDatabase.Refresh(
                ImportAssetOptions.ForceSynchronousImport);
            ConnectIncludedFontsToTheme(overwriteExisting: true);
            Debug.Log(
                "[SuitFontImporter] PASS: included SUIT fonts were connected.");
        }

        public static void ConnectIncludedFontsFromCommandLine()
        {
            AssetDatabase.Refresh(
                ImportAssetOptions.ForceSynchronousImport);
            ConnectIncludedFontsToTheme(overwriteExisting: true);
            AssetDatabase.SaveAssets();
            Debug.Log(
                "[SuitFontImporter] PASS: required SUIT font assets are imported.");
        }

        public static void ConnectIncludedFontsToTheme(
            bool overwriteExisting)
        {
            PuzzleUiTheme theme =
                LightThemePrefabMigration.LoadOrCreateThemeAsset();
            ConnectIncludedFonts(theme, overwriteExisting);
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
        }

        internal static void ConnectIncludedFonts(
            PuzzleUiTheme theme,
            bool overwriteExisting)
        {
            if (theme == null)
            {
                throw new ArgumentNullException(nameof(theme));
            }

            Font title = LoadRequiredFont(ExtraBoldPath);
            Font tile = LoadRequiredFont(BoldPath);
            Font button = LoadRequiredFont(SemiBoldPath);
            Font body = LoadRequiredFont(MediumPath);
            Font secondary = LoadRequiredFont(RegularPath);

            if (overwriteExisting || theme.titleFont == null)
            {
                theme.titleFont = title;
            }
            if (overwriteExisting || theme.tileNumberFont == null)
            {
                theme.tileNumberFont = tile;
            }
            if (overwriteExisting || theme.buttonFont == null)
            {
                theme.buttonFont = button;
            }
            if (overwriteExisting || theme.bodyFont == null)
            {
                theme.bodyFont = body;
            }
            if (overwriteExisting || theme.secondaryFont == null)
            {
                theme.secondaryFont = secondary;
            }

            EditorUtility.SetDirty(theme);
        }

        internal static Font LoadRequiredFont(string assetPath)
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>(assetPath);
            if (font == null)
            {
                throw new InvalidOperationException(
                    $"Required SUIT font was not imported: {assetPath}");
            }

            return font;
        }

        internal static bool HasExactThemeMapping(
            PuzzleUiTheme theme,
            out string reason)
        {
            if (theme == null)
            {
                reason = "PuzzleUiTheme asset is missing.";
                return false;
            }

            var expected = new Dictionary<Font, string>
            {
                { theme.titleFont, ExtraBoldPath },
                { theme.tileNumberFont, BoldPath },
                { theme.buttonFont, SemiBoldPath },
                { theme.bodyFont, MediumPath },
                { theme.secondaryFont, RegularPath }
            };

            foreach (KeyValuePair<Font, string> pair in expected)
            {
                if (pair.Key == null)
                {
                    reason = $"Theme font is null; expected {pair.Value}.";
                    return false;
                }

                string actual = AssetDatabase.GetAssetPath(pair.Key);
                if (!string.Equals(
                        actual, pair.Value, StringComparison.Ordinal))
                {
                    reason =
                        $"Theme font mismatch: expected {pair.Value}, got {actual}.";
                    return false;
                }
            }

            reason = string.Empty;
            return true;
        }

        private static void DownloadOfficialRelease()
        {
            string temporaryRoot = Path.Combine(
                Path.GetTempPath(),
                "tile-puzzle-suit-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temporaryRoot);

            try
            {
                EditorUtility.DisplayProgressBar(
                    "SUIT font", "Downloading the official release...", 0.1f);
                byte[] archiveBytes;
                using (var client = new HttpClient())
                {
                    archiveBytes = client.GetByteArrayAsync(
                        OfficialDownloadUrl).GetAwaiter().GetResult();
                }

                string digest = ComputeSha256(archiveBytes);
                if (!string.Equals(
                        digest,
                        ExpectedZipSha256,
                        StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException(
                        "The downloaded SUIT archive did not match the "
                        + $"verified SHA-256. Expected {ExpectedZipSha256}, "
                        + $"got {digest}.");
                }

                string zipPath = Path.Combine(
                    temporaryRoot, "SUIT-ttf.zip");
                File.WriteAllBytes(zipPath, archiveBytes);

                string projectRoot =
                    Directory.GetParent(Application.dataPath)?.FullName
                    ?? throw new InvalidOperationException(
                        "Could not resolve the Unity project root.");
                string targetDirectory = Path.Combine(
                    projectRoot,
                    SuitRoot.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(targetDirectory);

                EditorUtility.DisplayProgressBar(
                    "SUIT font", "Extracting required static TTFs...", 0.55f);
                using (ZipArchive archive = ZipFile.OpenRead(zipPath))
                {
                    foreach (string fileName in RequiredFiles)
                    {
                        ZipArchiveEntry entry =
                            FindRootEntry(archive, fileName);
                        ExtractEntry(
                            entry,
                            Path.Combine(targetDirectory, fileName));
                    }

                    ZipArchiveEntry license =
                        FindRootEntry(archive, "LICENSE");
                    ExtractEntry(
                        license,
                        Path.Combine(targetDirectory, "LICENSE.txt"));
                }

                string sourceReadme = BuildSourceReadme(digest);
                File.WriteAllText(
                    Path.Combine(targetDirectory, "README_SOURCE.md"),
                    sourceReadme,
                    new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            }
            finally
            {
                if (Directory.Exists(temporaryRoot))
                {
                    Directory.Delete(temporaryRoot, recursive: true);
                }
            }
        }

        private static ZipArchiveEntry FindRootEntry(
            ZipArchive archive,
            string fileName)
        {
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                if (string.Equals(
                        entry.FullName,
                        fileName,
                        StringComparison.Ordinal))
                {
                    return entry;
                }
            }

            throw new InvalidDataException(
                $"Official SUIT archive is missing {fileName}.");
        }

        private static void ExtractEntry(
            ZipArchiveEntry entry,
            string destination)
        {
            using Stream input = entry.Open();
            using FileStream output = File.Create(destination);
            input.CopyTo(output);
        }

        private static string ComputeSha256(byte[] bytes)
        {
            using SHA256 sha = SHA256.Create();
            byte[] digest = sha.ComputeHash(bytes);
            return BitConverter.ToString(digest).Replace("-", string.Empty);
        }

        private static string BuildSourceReadme(string digest)
        {
            return
                "# SUIT font source\n\n"
                + "- Font: SUIT\n"
                + $"- Version: {OfficialVersion}\n"
                + "- Source repository: https://github.com/sun-typeface/SUIT\n"
                + "- Release: https://github.com/sun-typeface/SUIT/releases/tag/v2.0.5\n"
                + $"- Downloaded asset: {OfficialDownloadUrl}\n"
                + "- License: SIL Open Font License 1.1\n"
                + "- Included weights: Regular, Medium, SemiBold, Bold, ExtraBold\n"
                + $"- Downloaded date: {DateTime.UtcNow:yyyy-MM-dd}\n"
                + $"- Downloaded ZIP SHA-256: `{digest}`\n\n"
                + "The original static TTF files are included without "
                + "modification or renaming.\n"
                + "See `LICENSE.txt` in this directory for the complete "
                + "license text.\n";
        }
    }
}
#endif
