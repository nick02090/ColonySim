using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace Core.EntityPrefabs.Editor
{
    public static class EntityPrefabCatalogBuilder
    {
        /// <summary>
        /// What to do with one Addressables entry while scanning the label.
        /// </summary>
        private enum RowOutcome
        {
            Include,
            Ignore,
            Abort
        }

        [MenuItem("EntityPrefab/Rebuild Entity Prefab Catalog")]
        public static void Rebuild()
        {
            EntityPrefabCatalogAsset catalog = FindCatalogAsset();
            if (catalog == null)
            {
                Debug.LogError(
                    "No EntityPrefabCatalogAsset found. Create one via Assets/Create/EntityPrefab/Entity Prefab Catalog, " +
                    "then run the rebuild again.");
                return;
            }

            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                Debug.LogError(
                    "Addressables is not initialised yet. Open Window/Asset Management/Addressables/Groups once, " +
                    "then run the rebuild again.");
                return;
            }

            string label = catalog.EntitiesLabel;

            if (!TryCollectRows(settings, label, out List<EntityPrefabCatalogAsset.Entry> rows,
                    out StringBuilder warnings))
            {
                return;
            }

            ApplyRowsToCatalog(catalog, rows);

            if (!TryRegenerateKeys(catalog, label, rows))
            {
                return;
            }

            LogResult(label, rows, warnings);
        }

        #region Row Collection

        /// <summary>
        /// Scans every Addressables group for entries carrying <paramref name="label"/> and turns them into
        /// sorted catalog rows. Returns false (and leaves the catalog untouched) if a hard error was found;
        /// all hard errors are logged in one pass before returning.
        /// </summary>
        private static bool TryCollectRows(
            AddressableAssetSettings settings,
            string label,
            out List<EntityPrefabCatalogAsset.Entry> rows,
            out StringBuilder warnings)
        {
            rows = new List<EntityPrefabCatalogAsset.Entry>();
            warnings = new StringBuilder();
            HashSet<string> seenAddresses = new();
            Dictionary<string, string> identifierToAddress = new();
            bool aborted = false;

            foreach (AddressableAssetGroup group in settings.groups)
            {
                if (group == null)
                {
                    continue;
                }

                foreach (AddressableAssetEntry entry in group.entries)
                {
                    switch (EvaluateEntry(
                                entry, group, label, seenAddresses, identifierToAddress, warnings,
                                out EntityPrefabCatalogAsset.Entry row))
                    {
                        case RowOutcome.Include:
                            rows.Add(row);
                            break;
                        case RowOutcome.Abort:
                            aborted = true;
                            break;
                        case RowOutcome.Ignore:
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }
            }

            if (aborted)
            {
                return false;
            }

            rows = rows.OrderBy(r => r.key, StringComparer.Ordinal).ToList();
            return true;
        }

        /// <summary>
        /// Classifies one Addressables entry: builds a row for a labeled prefab, ignores anything that
        /// doesn't qualify, and returns <see cref="RowOutcome.Abort"/> (after logging) for a duplicate
        /// address or an identifier collision.
        /// </summary>
        private static RowOutcome EvaluateEntry(
            AddressableAssetEntry entry,
            AddressableAssetGroup group,
            string label,
            HashSet<string> seenAddresses,
            Dictionary<string, string> identifierToAddress,
            StringBuilder warnings,
            out EntityPrefabCatalogAsset.Entry row)
        {
            row = default;

            if (entry == null || entry.labels == null || !entry.labels.Contains(label))
            {
                return RowOutcome.Ignore;
            }

            if (AssetDatabase.GetMainAssetTypeAtPath(entry.AssetPath) != typeof(GameObject))
            {
                warnings.AppendLine(
                    $"  - '{entry.address}' is labelled '{label}' but is not a prefab; skipped.");
                return RowOutcome.Ignore;
            }

            if (!seenAddresses.Add(entry.address))
            {
                Debug.LogError(
                    $"Two Addressables entries share the address '{entry.address}' under label '{label}'. " +
                    "Addresses must be unique - the catalog was not changed.");
                return RowOutcome.Abort;
            }

            string identifier = ToIdentifier(entry.address);
            if (identifierToAddress.TryGetValue(identifier, out string otherAddress))
            {
                Debug.LogError(
                    $"Addresses '{otherAddress}' and '{entry.address}' both reduce to the C# identifier " +
                    $"'{identifier}'. Rename one - the catalog was not changed.");
                return RowOutcome.Abort;
            }

            identifierToAddress[identifier] = entry.address;
            row = new EntityPrefabCatalogAsset.Entry
            {
                key = entry.address,
                prefabGuid = entry.guid,
                group = group.Name
            };
            return RowOutcome.Include;
        }

        /// <summary>
        /// Writes the collected rows onto the catalog asset as an undoable, dirtying edit.
        /// </summary>
        private static void ApplyRowsToCatalog(
            EntityPrefabCatalogAsset catalog, List<EntityPrefabCatalogAsset.Entry> rows)
        {
            Undo.RecordObject(catalog, "Rebuild Entity Prefab Catalog");
            catalog.SetEntries(rows.ToArray());
            EditorUtility.SetDirty(catalog);
        }

        #endregion

        #region Generated PrefabKeys

        /// <summary>
        /// Regenerates <c>PrefabKeys</c> from the catalog's configured path/namespace and reimports it.
        /// Returns false (after logging) if either field is blank; the catalog rows stay updated either way.
        /// </summary>
        private static bool TryRegenerateKeys(
            EntityPrefabCatalogAsset catalog, string label, List<EntityPrefabCatalogAsset.Entry> rows)
        {
            string keysPath = catalog.GeneratedKeysPath;
            string keysNamespace = catalog.GeneratedKeysNamespace;
            if (string.IsNullOrWhiteSpace(keysPath) || string.IsNullOrWhiteSpace(keysNamespace))
            {
                Debug.LogError(
                    "EntityPrefabCatalogAsset is missing a generated-keys path or namespace - catalog rows were " +
                    "updated but PrefabKeys was not regenerated. Fill both fields on the asset and rebuild.");
                return false;
            }

            WriteGeneratedKeys(label, keysPath, keysNamespace, rows);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(keysPath);
            return true;
        }

        /// <summary>
        /// Writes a C# source file containing a static class with one constant per catalog row, where the
        /// constant name is a C#-safe identifier derived from the Addressable address and the
        /// constant value is the address itself. The file is written to <paramref name="path"/> in
        /// <paramref name="keysNamespace"/>. The file is overwritten if it already exists.
        /// </summary>
        private static void WriteGeneratedKeys(
            string label, string path, string keysNamespace, List<EntityPrefabCatalogAsset.Entry> rows)
        {
            StringBuilder sb = new();
            sb.AppendLine("// <auto-generated>");
            sb.AppendLine(
                "//     Generated by EntityPrefabCatalogBuilder (menu: EntityPrefab/Rebuild Entity Prefab Catalog).");
            sb.AppendLine("//     Do not edit by hand. Rerun the menu item after changing the");
            sb.AppendLine($"//     '{label}' Addressables label set.");
            sb.AppendLine("// </auto-generated>");
            sb.AppendLine();
            sb.AppendLine($"namespace {keysNamespace}");
            sb.AppendLine("{");
            sb.AppendLine(
                "    /// <summary>Compile-time constants for every prefab in the entity prefab catalog. Values are Addressable addresses.</summary>");
            sb.AppendLine("    public static class PrefabKeys");
            sb.AppendLine("    {");
            foreach (EntityPrefabCatalogAsset.Entry row in rows)
            {
                sb.AppendLine($"        public const string {ToIdentifier(row.key)} = \"{row.key}\";");
            }

            sb.AppendLine("    }");
            sb.AppendLine("}");

            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, sb.ToString());
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Logs the rebuild summary - one line per row - as a warning if anything was skipped, else info.
        /// </summary>
        private static void LogResult(
            string label, List<EntityPrefabCatalogAsset.Entry> rows, StringBuilder warnings)
        {
            StringBuilder summary = new();
            summary.AppendLine(
                $"Entity prefab catalog rebuilt: {rows.Count} entries from label '{label}'.");
            foreach (EntityPrefabCatalogAsset.Entry row in rows)
            {
                summary.AppendLine($"  {row.key} [{row.group}] ({row.prefabGuid})");
            }

            if (warnings.Length > 0)
            {
                summary.AppendLine("Warnings:");
                summary.Append(warnings);
                Debug.LogWarning(summary.ToString());
            }
            else
            {
                Debug.Log(summary.ToString());
            }
        }

        /// <summary>
        /// Reduces an Addressable address to a valid C# identifier for the generated constant name.
        /// </summary>
        private static string ToIdentifier(string address)
        {
            StringBuilder sb = new(address.Length);
            foreach (char c in address)
            {
                sb.Append(char.IsLetterOrDigit(c) ? c : '_');
            }

            if (sb.Length == 0 || char.IsDigit(sb[0]))
            {
                sb.Insert(0, '_');
            }

            return sb.ToString();
        }

        /// <summary>
        /// Finds the first <see cref="EntityPrefabCatalogAsset"/> in the project, or null if none exist.
        /// Logs a warning if more than one exists.
        /// </summary>
        private static EntityPrefabCatalogAsset FindCatalogAsset()
        {
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(EntityPrefabCatalogAsset));
            if (guids.Length == 0)
            {
                return null;
            }

            if (guids.Length > 1)
            {
                Debug.LogWarning(
                    $"{guids.Length} {nameof(EntityPrefabCatalogAsset)} assets exist; rebuilding the first one found. " +
                    "The project is expected to have exactly one.");
            }

            return AssetDatabase.LoadAssetAtPath<EntityPrefabCatalogAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        #endregion
    }
}