using System.Linq;
using DQ9_Cheat.GameData;
using Xunit;

namespace DQ9.Core.Tests;

/// <summary>
/// P0 engine tests for the game-data tables: the GetItem value index
/// (dictionary lookup replacing the ~300-entry linear scan) must resolve
/// every declared item of every type and keep the original first-match
/// semantics for lookups without a type.
/// </summary>
public class GameDataTests
{
    [Fact]
    public void ItemDataList_GetItem_ResolvesEveryListItemByValue()
    {
        for (var type = ItemType.Tool; type < ItemType.MAX; ++type)
        {
            var list = ItemDataList.GetList(type, null);
            Assert.NotNull(list);
            foreach (var item in list)
                Assert.Same(item, ItemDataList.GetItem(type, item.Value));
        }
    }

    [Fact]
    public void ItemDataList_GetItem_ResolvesEveryItemWithoutATypeToo()
    {
        var all = Enumerable.Range(0, (int)ItemType.MAX)
            .SelectMany(t => ItemDataList.GetList((ItemType)t, null))
            .ToList();
        Assert.True(all.Count > 1000); // the merged table is fully covered
        foreach (var item in all)
        {
            var found = ItemDataList.GetItem(item.Value);
            Assert.NotNull(found);
            Assert.Equal(item.Value, found.Value);
        }
    }

    [Fact]
    public void ItemDataList_GetItem_UnknownValueReturnsNull()
    {
        // values below the first declared tool id or out of every table range
        Assert.Null(ItemDataList.GetItem(ItemType.Tool, 0));
        Assert.Null(ItemDataList.GetItem(ItemType.Weapon, ushort.MaxValue));
        Assert.Null(ItemDataList.GetItem(ushort.MaxValue));
        Assert.Null(ItemDataList.GetItem(ItemType.MAX, 0));
    }

    [Fact]
    public void ItemDataList_GetItem_KeepsFirstMatchSemanticsOnDuplicateValues()
    {
        // if a table ever declares a duplicate value, the first entry must win
        // exactly like the original linear scan did.
        for (var type = ItemType.Tool; type < ItemType.MAX; ++type)
        {
            var list = ItemDataList.GetList(type, null);
            var duplicates = list.GroupBy(i => i.Value).Where(g => g.Count() > 1).ToList();
            foreach (var group in duplicates)
                Assert.Same(list.First(i => i.Value == group.Key),
                    ItemDataList.GetItem(type, group.Key));
        }
    }
}
