using System;
using System.Collections.Generic;
using System.Linq;
using WheresMyItem.Core;
using Lumina.Excel;
using Lumina.Excel.Sheets;

namespace WheresMyItem.Game;

internal static class ItemCatalog
{
    /// <summary>The category of what every job can use, which says nothing about any one of them.</summary>
    private const uint AllJobs = 1;

    public static ItemIndex Read(ExcelSheet<Item> items, ExcelSheet<ClassJobCategory> categories, ExcelSheet<ClassJob> jobs)
    {
        var jobWords = categories.ToDictionary(category => category.RowId, category => JobWords(category, jobs));
        var types = new Dictionary<uint, string>();
        return new(
            items.Select(item => new ItemEntry(
                             item.RowId, item.Name.ExtractText(), TypeOf(item), item.LevelEquip,
                             jobWords.GetValueOrDefault(item.ClassJobCategory.RowId))),
            id => items.GetRowOrDefault(id)?.Description.ExtractText() ?? string.Empty);

        string TypeOf(Item item)
        {
            var id = item.ItemUICategory.RowId;
            if (!types.TryGetValue(id, out var name))
                types[id] = name = item.ItemUICategory.ValueNullable?.Name.ExtractText() ?? string.Empty;
            return name;
        }
    }

    /// <summary>The category's own words, such as 魔法導師, and each job in it by name and by English abbreviation.</summary>
    private static string[] JobWords(ClassJobCategory category, ExcelSheet<ClassJob> jobs)
    {
        var words = category.Name.ExtractText().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (category.RowId == AllJobs) return words;

        return
        [
            .. words.Concat(jobs.Where(job => Includes(category, job))
                                .SelectMany(job => new[] { job.Name.ExtractText(), job.Abbreviation.ExtractText() }))
                    .Distinct(),
        ];
    }

    /// <summary>The sheet has one column per job, named after its abbreviation.</summary>
    private static bool Includes(ClassJobCategory category, ClassJob job)
    {
        var abbreviation = job.Abbreviation.ExtractText();
        return abbreviation.Length > 0
               && typeof(ClassJobCategory).GetProperty(abbreviation)?.GetValue(category) is true;
    }
}
