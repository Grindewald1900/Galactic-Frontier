using System;
using System.IO;
using Assets.Resources.Scripts.Quest.Domain;
using UnityEngine;

namespace GalacticFrontier.Tests.EditMode
{
    public static class QuestCatalogTestUtil
    {
        public static string FindQuestsPath()
        {
            var env = Environment.GetEnvironmentVariable("GF_QUESTS_JSON");
            if (!string.IsNullOrEmpty(env) && File.Exists(env)) return env;
            var fromData = Path.Combine(Application.dataPath, "Resources/Data/Quests.json");
            if (File.Exists(fromData)) return fromData;
            var cwd = Path.Combine(Directory.GetCurrentDirectory(), "Assets/Resources/Data/Quests.json");
            if (File.Exists(cwd)) return cwd;
            throw new FileNotFoundException("Quests.json not found");
        }

        public static QuestCatalogFileV2 LoadCatalog()
        {
            var json = File.ReadAllText(FindQuestsPath());
            var file = JsonUtility.FromJson<QuestCatalogFileV2>(json);
            if (file == null || file.quests == null)
                throw new InvalidOperationException("Failed to deserialize Quests.json");
            return file;
        }

        public static QuestCatalogIdSet DefaultIds(QuestCatalogFileV2 file)
        {
            var ids = new QuestCatalogIdSet
            {
                Quests = new System.Collections.Generic.HashSet<string>(),
                Characters = new System.Collections.Generic.HashSet<string> { "Asra", "Cole", "Magki", "Sernia", "Mita" },
                Dialogues = new System.Collections.Generic.HashSet<string>
                {
                    "ch1_wake", "ch1_prologue_clear", "ch1_mita_recruit", "ch1_asra_formation",
                    "ch1_sernia_signal", "ch1_magki_armor"
                },
                LegacyIds = QuestCatalogValidatorV2.CollectLegacyQuestIds()
            };
            if (file?.quests != null)
                foreach (var q in file.quests) if (q != null) ids.Quests.Add(q.id);
            return ids;
        }
    }
}
