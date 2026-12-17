using System;
using Assets.Resources.Scripts.Economy.Domain;
using Assets.Resources.Scripts.World.Domain;

namespace Assets.Resources.Scripts.Quest.Domain.Ui
{
    /// <summary>
    /// Resolves condition argument ids to localized display names for quest progress lines.
    /// Domain-safe: uses Economy/World catalogs; UI supplies locale callbacks.
    /// </summary>
    public static class QuestProgressDisplay
    {
        /// <summary>Production display-name callback used by UI and catalog tests.</summary>
        public static Func<string, string, string> ResolveForUi { get; set; } =
            (kind, id) => Resolve(kind, id, (en, zh) => string.IsNullOrEmpty(en) ? zh : en, null);

        public static void Wire(Func<string, string, string> localize, Func<string, string> strings)
        {
            ResolveForUi = (kind, id) => Resolve(kind, id, localize, strings);
        }

        public static string Resolve(
            string kind,
            string id,
            Func<string, string, string> localize,
            Func<string, string> strings)
        {
            if (localize == null) localize = (en, zh) => en ?? "";
            kind = kind ?? "";
            id = (id ?? "").Trim();

            if (id == "*")
                return localize("any", "任意");

            if (string.IsNullOrEmpty(id))
                return "";

            // CondDict consts (Located/Fogged/Stable) and CharacterName enum ids are already displayable.
            if (id.IndexOf('_') < 0 && char.IsUpper(id[0]))
            {
                if (string.Equals(kind, "deck", StringComparison.Ordinal) ||
                    string.Equals(kind, "card", StringComparison.Ordinal) ||
                    string.Equals(kind, "bodies", StringComparison.Ordinal) ||
                    string.Equals(kind, "body", StringComparison.Ordinal))
                {
                    if (strings != null)
                    {
                        string key = "ui.character." + id;
                        string named = strings(key);
                        if (!string.IsNullOrEmpty(named) && !string.Equals(named, key, StringComparison.Ordinal))
                            return named;
                    }
                    return id;
                }
            }

            if (string.Equals(kind, "deck", StringComparison.Ordinal) ||
                string.Equals(kind, "card", StringComparison.Ordinal))
            {
                if (strings != null)
                {
                    string key = "ui.character." + id;
                    string named = strings(key);
                    if (!string.IsNullOrEmpty(named) && !string.Equals(named, key, StringComparison.Ordinal))
                        return named;
                }
                return id;
            }

            if (string.Equals(kind, "quest", StringComparison.Ordinal) && strings != null)
            {
                string titleKey = "quest." + id + ".title";
                string title = strings(titleKey);
                if (!string.IsNullOrEmpty(title) && !string.Equals(title, titleKey, StringComparison.Ordinal))
                    return title;
            }

            var item = ItemCatalog.Get(id);
            if (item != null)
                return localize(item.displayNameEn, item.displayNameZh);

            var region = RegionCatalog.Get(id);
            if (region != null)
                return localize(region.displayNameEn, region.displayNameZh);

            var body = SectorMapCatalog.Get(id);
            if (body != null)
                return localize(body.displayNameEn, body.displayNameZh);

            // Prefer ItemAcquire gather labels (node id is stored on recipeId) — avoids ProgressionDomain.
            foreach (var itemKv in ItemCatalog.All)
            {
                foreach (var src in ItemAcquireCatalog.ForItem(itemKv.Key))
                {
                    if (src != null && src.kind == ItemAcquireKind.Gather &&
                        string.Equals(src.recipeId, id, StringComparison.Ordinal))
                        return localize(src.labelEn, src.labelZh);
                }
            }

            var mod = ShipModuleCatalog.Get(id);
            if (mod != null)
                return localize(mod.displayNameEn, mod.displayNameZh);

            var line = ProductionLineCatalog.Get(id);
            if (line != null)
                return localize(line.displayNameEn, line.displayNameZh);

            if (strings != null)
            {
                string featureKey = "ui.feature." + id;
                string feature = strings(featureKey);
                if (!string.IsNullOrEmpty(feature) && !string.Equals(feature, featureKey, StringComparison.Ordinal))
                    return feature;
            }

            return "";
        }
    }
}
