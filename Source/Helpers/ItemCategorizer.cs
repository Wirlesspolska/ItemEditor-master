#region Licence
/**
* Copyright © 2014-2019 OTTools <https://github.com/ottools/ItemEditor/>
*
* This program is free software; you can redistribute it and/or modify
* it under the terms of the GNU General Public License as published by
* the Free Software Foundation; either version 2 of the License, or
* (at your option) any later version.
*/
#endregion

using OTLib.Server.Items;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ItemEditor.Helpers
{
    /// <summary>
    /// Pure (mostly) helper that turns a collection of <see cref="ServerItem"/> into a
    /// hierarchical, sortable list of categories driven by items.xml attributes plus the
    /// OTB <see cref="ServerItemType"/> fallback.
    ///
    /// Categorization rules (in priority order, an item may belong to multiple categories):
    ///   1. Special: <c>__all__</c>            -> every loaded item (no filter).
    ///   2. weaponType=&lt;value&gt;           -> "Weapons / {value}".
    ///   3. slotType=&lt;value&gt;             -> "Equipment / {value}".
    ///   4. type=&lt;value&gt; (xml level)     -> "Type / {value}".
    ///   5. OTB ServerItemType (Ground/etc.)   -> "OTB / {value}".
    ///   6. <c>stackorder:&lt;value&gt;</c>    -> "Stack Order / Border|Bottom|Top".
    ///   7. <c>attr:&lt;name&gt;</c>           -> "Attributes / Unpassable|Movable|… (boolean flags)".
    ///   8. Special: <c>__others__</c>         -> items not matching ANY of the promoted xml
    ///                                            category keys above (weaponType/slotType/type).
    ///                                            This is broader than "no xml attributes at all":
    ///                                            an item with only weight/article still ends up here.
    ///
    /// The helper is intentionally side-effect free so it can be re-run cheaply whenever
    /// the underlying item collection changes (e.g. after items.xml is reloaded).
    /// </summary>
    public sealed class ItemCategorizer
    {
        // Keys we always promote to dedicated groups when present in items.xml.
        // Other keys are exposed as ad-hoc filters via the search box (e.g. typing "key:bed").
        private static readonly string[] PromotedKeys =
        {
            "weaponType",
            "slotType",
            "type"
        };

        // Friendly singular -> plural / display overrides.
        // Anything not listed falls through to a deterministic English pluralization heuristic.
        private static readonly Dictionary<string, string> DisplayOverrides =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "sword",       "Swords" },
                { "axe",         "Axes" },
                { "club",        "Clubs" },
                { "wand",        "Wands" },
                { "distance",    "Distance Weapons" },
                { "shield",      "Shields" },
                { "ammunition",  "Ammunition" },
                { "ammo",        "Ammunition" },
                { "head",        "Helmets" },
                { "body",        "Armors" },
                { "armor",       "Armors" },
                { "legs",        "Legs" },
                { "feet",        "Boots" },
                { "ring",        "Rings" },
                { "necklace",    "Amulets" },
                { "two-handed",  "Two-Handed" },
                { "backpack",    "Backpacks" },
                { "container",   "Containers" },
                { "key",         "Keys" },
                { "rune",        "Runes" },
                { "magicfield",  "Magic Fields" },
                { "depot",       "Depot" },
                { "trashholder", "Trash Holders" },
                { "teleport",    "Teleports" },
                { "mailbox",     "Mailboxes" },
                { "bed",         "Beds" }
            };

        /// <summary>
        /// Boolean Item flags exposed as one-click filters in the "Attributes" group.
        /// Order matches the layout of the right-hand checkbox panel so the dropdown
        /// reads top-to-bottom the same way the editor does. The selector function is
        /// kept as a plain delegate (rather than reflection) so the hot path stays
        /// branch-predictable and trivially testable.
        /// </summary>
        private static readonly (string Id, string Label, Func<Item, bool> Selector)[] AttributeFlags =
        {
            ("unpassable",      "Unpassable",      i => i.Unpassable),
            ("movable",         "Movable",         i => i.Movable),
            ("blockmissiles",   "Block Missiles",  i => i.BlockMissiles),
            ("blockpathfinder", "Block Pathfinder",i => i.BlockPathfinder),
            ("pickupable",      "Pickupable",      i => i.Pickupable),
            ("stackable",       "Stackable",       i => i.Stackable),
            ("forceuse",        "Force Use",       i => i.ForceUse),
            ("multiuse",        "Multi Use",       i => i.MultiUse),
            ("rotatable",       "Rotatable",       i => i.Rotatable),
            ("hangable",        "Hangable",        i => i.Hangable),
            ("hooksouth",       "Hook South",      i => i.HookSouth),
            ("hookeast",        "Hook East",       i => i.HookEast),
            ("haselevation",    "Has Elevation",   i => i.HasElevation),
            ("ignorelook",      "Ignore Look",     i => i.IgnoreLook),
            ("readable",        "Readable",        i => i.Readable),
            ("fullground",      "Full Ground",     i => i.FullGround)
        };

        public const string AllItemsId = "__all__";

        /// <summary>
        /// Backwards-compatible alias for <see cref="OthersId"/>. Keeps any existing callers
        /// that referenced "__uncategorized__" working. Prefer <see cref="OthersId"/> in new code.
        /// </summary>
        public const string UncategorizedId = "__others__";

        public const string OthersId = "__others__";

        /// <summary>
        /// Stable identifier + human label for a single entry in the dropdown.
        /// </summary>
        public sealed class Category
        {
            public Category(string id, string label, int count, bool isHeader)
            {
                Id = id;
                Label = label;
                Count = count;
                IsHeader = isHeader;
            }

            /// <summary>Stable, lower-case identifier used by the filter (e.g. "weapontype:sword").</summary>
            public string Id { get; }

            /// <summary>Human-readable label, e.g. "  Swords (123)".</summary>
            public string Label { get; }

            /// <summary>How many items belong to this category. 0 for headers.</summary>
            public int Count { get; }

            /// <summary>True for non-selectable group headers.</summary>
            public bool IsHeader { get; }

            public override string ToString()
            {
                return Label;
            }
        }

        /// <summary>
        /// Build the full category list, ready to drop into the combo box.
        /// </summary>
        public IList<Category> Build(IEnumerable<ServerItem> items)
        {
            var list = new List<Category>();
            if (items == null)
            {
                list.Add(new Category(AllItemsId, "All Items (0)", 0, false));
                return list;
            }

            var snapshot = items as IList<ServerItem> ?? items.ToList();
            int total = snapshot.Count;

            // ALL = no filter at all. Promoted to the top of the dropdown and labelled
            // in upper case so users can quickly snap back to the full unfiltered list.
            list.Add(new Category(AllItemsId, $"ALL ({total})", total, false));

            // Build aggregate counts per (key, value) pair from XmlAttributes.
            // Dictionary<key, Dictionary<value, count>>
            var grouped = new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase);
            int others = 0;

            foreach (var item in snapshot)
            {
                bool matchedAnyPromoted = false;
                foreach (var key in PromotedKeys)
                {
                    string value = item.GetXmlAttribute(key);
                    if (string.IsNullOrEmpty(value))
                        continue;

                    matchedAnyPromoted = true;

                    if (!grouped.TryGetValue(key, out var bucket))
                    {
                        bucket = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                        grouped[key] = bucket;
                    }

                    bucket.TryGetValue(value, out int c);
                    bucket[value] = c + 1;
                }

                // "Others" = anything that wasn't claimed by any of the promoted xml keys,
                // even if it does carry unrelated xml attributes like weight/article.
                if (!matchedAnyPromoted)
                {
                    others++;
                }
            }

            // Emit groups in the configured order (Weapons, Equipment, Type).
            EmitGroup(list, grouped, "weaponType", "Weapons");
            EmitGroup(list, grouped, "slotType",   "Equipment");
            EmitGroup(list, grouped, "type",       "Type");

            // OTB types are always available even when items.xml is missing.
            var otbCounts = new Dictionary<ServerItemType, int>();
            foreach (var item in snapshot)
            {
                otbCounts.TryGetValue(item.Type, out int c);
                otbCounts[item.Type] = c + 1;
            }

            if (otbCounts.Count > 0)
            {
                list.Add(new Category(string.Empty, "──── OTB Types ────", 0, true));
                foreach (var pair in otbCounts.OrderBy(p => p.Key.ToString(), StringComparer.OrdinalIgnoreCase))
                {
                    string id = "otbtype:" + pair.Key.ToString().ToLowerInvariant();
                    string label = $"    {pair.Key} ({pair.Value})";
                    list.Add(new Category(id, label, pair.Value, false));
                }
            }

            // Stack Order group -- one entry per distinct TileStackOrder seen in the dataset.
            // We skip "None" because it would essentially mirror "ALL" minus the few items
            // that DO have a stack order assigned, which is rarely a useful filter.
            EmitStackOrderGroup(list, snapshot);

            // Attributes group -- one toggle per boolean flag with at least one matching
            // item. Counts are computed in a single pass to keep the build O(items * flags)
            // rather than O(items * flags^2).
            EmitAttributesGroup(list, snapshot);

            if (others > 0)
            {
                list.Add(new Category(string.Empty, "──── Other ────", 0, true));
                list.Add(new Category(
                    OthersId,
                    $"    Others ({others})",
                    others,
                    false));
            }

            return list;
        }

        private static void EmitStackOrderGroup(List<Category> list, IList<ServerItem> snapshot)
        {
            var counts = new Dictionary<TileStackOrder, int>();
            foreach (var item in snapshot)
            {
                counts.TryGetValue(item.StackOrder, out int c);
                counts[item.StackOrder] = c + 1;
            }

            // Filter out the None bucket: it's noisy because most items in an OTB carry
            // StackOrder=None by default. The dedicated section is intended for the
            // meaningful orders (Border/Bottom/Top).
            var meaningful = counts
                .Where(p => p.Key != TileStackOrder.None && p.Value > 0)
                .OrderBy(p => (int)p.Key)
                .ToList();

            if (meaningful.Count == 0) return;

            list.Add(new Category(string.Empty, "──── Stack Order ────", 0, true));
            foreach (var pair in meaningful)
            {
                string id = "stackorder:" + pair.Key.ToString().ToLowerInvariant();
                string label = $"    {pair.Key} ({pair.Value})";
                list.Add(new Category(id, label, pair.Value, false));
            }
        }

        private static void EmitAttributesGroup(List<Category> list, IList<ServerItem> snapshot)
        {
            // Single pass: tally each flag's count by walking items once and bumping the
            // matching slots. Avoids re-enumerating the entire item set per flag.
            int[] counts = new int[AttributeFlags.Length];
            for (int i = 0; i < snapshot.Count; i++)
            {
                var item = snapshot[i];
                for (int f = 0; f < AttributeFlags.Length; f++)
                {
                    if (AttributeFlags[f].Selector(item))
                    {
                        counts[f]++;
                    }
                }
            }

            // Only emit the header when at least one flag has a non-zero count, to avoid
            // showing an empty Attributes section on tiny datasets.
            bool anyVisible = false;
            for (int f = 0; f < AttributeFlags.Length; f++)
            {
                if (counts[f] > 0) { anyVisible = true; break; }
            }
            if (!anyVisible) return;

            list.Add(new Category(string.Empty, "──── Attributes ────", 0, true));
            for (int f = 0; f < AttributeFlags.Length; f++)
            {
                int c = counts[f];
                if (c == 0) continue;
                var flag = AttributeFlags[f];
                string id = "attr:" + flag.Id;
                string label = $"    {flag.Label} ({c})";
                list.Add(new Category(id, label, c, false));
            }
        }

        /// <summary>
        /// Returns true when <paramref name="item"/> matches the given category identifier.
        /// Special ids handled: <see cref="AllItemsId"/>, <see cref="UncategorizedId"/>,
        /// otherwise the id has the form "key:value" or "otbtype:value".
        /// </summary>
        public bool Matches(ServerItem item, string categoryId)
        {
            if (item == null || string.IsNullOrEmpty(categoryId))
            {
                return true;
            }

            if (categoryId == AllItemsId)
            {
                return true;
            }

            if (categoryId == OthersId)
            {
                // Anything not claimed by a promoted xml key falls into "Others".
                // We intentionally ignore unrelated attributes like weight/article here
                // so the bucket is genuinely useful instead of being a small subset.
                foreach (var promotedKey in PromotedKeys)
                {
                    if (!string.IsNullOrEmpty(item.GetXmlAttribute(promotedKey)))
                    {
                        return false;
                    }
                }
                return true;
            }

            int sep = categoryId.IndexOf(':');
            if (sep <= 0 || sep >= categoryId.Length - 1)
            {
                return true; // malformed id => don't filter
            }

            string key = categoryId.Substring(0, sep);
            string value = categoryId.Substring(sep + 1);

            if (string.Equals(key, "otbtype", StringComparison.OrdinalIgnoreCase))
            {
                return string.Equals(item.Type.ToString(), value, StringComparison.OrdinalIgnoreCase);
            }

            if (string.Equals(key, "stackorder", StringComparison.OrdinalIgnoreCase))
            {
                return string.Equals(item.StackOrder.ToString(), value, StringComparison.OrdinalIgnoreCase);
            }

            if (string.Equals(key, "attr", StringComparison.OrdinalIgnoreCase))
            {
                // Look up the predicate by id (case insensitive). Unknown attribute
                // names degrade to "no match" rather than throwing -- the dropdown
                // should never crash the form.
                foreach (var flag in AttributeFlags)
                {
                    if (string.Equals(flag.Id, value, StringComparison.OrdinalIgnoreCase))
                    {
                        return flag.Selector(item);
                    }
                }
                return false;
            }

            string actual = item.GetXmlAttribute(key);
            return !string.IsNullOrEmpty(actual)
                && string.Equals(actual, value, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Simple full-text search across server id, client id, name (otb + xml), article,
        /// and every value in <see cref="ServerItem.XmlAttributes"/>. Case insensitive.
        /// Supports "key:value" shorthand to scope to a single xml attribute (e.g. "weapontype:sword").
        /// </summary>
        public bool MatchesSearch(ServerItem item, string query)
        {
            if (item == null) return false;
            if (string.IsNullOrEmpty(query)) return true;

            string trimmed = query.Trim();
            if (trimmed.Length == 0) return true;

            // key:value shorthand -- scope the search.
            int colon = trimmed.IndexOf(':');
            if (colon > 0 && colon < trimmed.Length - 1)
            {
                string key = trimmed.Substring(0, colon).Trim();
                string val = trimmed.Substring(colon + 1).Trim();

                if (string.Equals(key, "sid", StringComparison.OrdinalIgnoreCase))
                {
                    return item.ID.ToString(CultureInfo.InvariantCulture).Contains(val);
                }
                if (string.Equals(key, "cid", StringComparison.OrdinalIgnoreCase))
                {
                    return item.ClientId.ToString(CultureInfo.InvariantCulture).Contains(val);
                }

                string xmlVal = item.GetXmlAttribute(key);
                return !string.IsNullOrEmpty(xmlVal)
                    && xmlVal.IndexOf(val, StringComparison.OrdinalIgnoreCase) >= 0;
            }

            // Free-form contains search.
            if (item.ID.ToString(CultureInfo.InvariantCulture).Contains(trimmed)) return true;
            if (item.ClientId.ToString(CultureInfo.InvariantCulture).Contains(trimmed)) return true;
            if (ContainsCI(item.NameXml, trimmed)) return true;
            if (ContainsCI(item.Name, trimmed)) return true;
            if (ContainsCI(item.ArticleXml, trimmed)) return true;

            if (item.XmlAttributes != null)
            {
                foreach (var pair in item.XmlAttributes)
                {
                    if (ContainsCI(pair.Value, trimmed)) return true;
                    if (ContainsCI(pair.Key, trimmed)) return true;
                }
            }

            return false;
        }

        private static bool ContainsCI(string haystack, string needle)
        {
            return !string.IsNullOrEmpty(haystack)
                && haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void EmitGroup(
            List<Category> list,
            IDictionary<string, Dictionary<string, int>> grouped,
            string key,
            string headerLabel)
        {
            if (!grouped.TryGetValue(key, out var values) || values.Count == 0)
                return;

            list.Add(new Category(string.Empty, $"──── {headerLabel} ────", 0, true));

            foreach (var pair in values.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase))
            {
                string id = key.ToLowerInvariant() + ":" + pair.Key;
                string label = $"    {Pluralize(pair.Key)} ({pair.Value})";
                list.Add(new Category(id, label, pair.Value, false));
            }
        }

        private static string Pluralize(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;

            if (DisplayOverrides.TryGetValue(value, out string display))
            {
                return display;
            }

            // Default heuristic: capitalize and add 's' unless it already ends with 's',
            // 'x', or 'z' (then append 'es'); keep 'y' as 'ies'.
            string capitalized = char.ToUpperInvariant(value[0]) + value.Substring(1);

            if (capitalized.EndsWith("s", StringComparison.OrdinalIgnoreCase) ||
                capitalized.EndsWith("x", StringComparison.OrdinalIgnoreCase) ||
                capitalized.EndsWith("z", StringComparison.OrdinalIgnoreCase))
            {
                return capitalized + "es";
            }

            if (capitalized.EndsWith("y", StringComparison.OrdinalIgnoreCase) && capitalized.Length > 1)
            {
                char before = capitalized[capitalized.Length - 2];
                if ("aeiou".IndexOf(char.ToLowerInvariant(before)) < 0)
                {
                    return capitalized.Substring(0, capitalized.Length - 1) + "ies";
                }
            }

            return capitalized + "s";
        }
    }
}
