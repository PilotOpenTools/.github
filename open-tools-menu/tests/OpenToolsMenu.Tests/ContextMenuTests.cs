using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;
using Menu = PilotOpenTools.Menu.OpenToolsMenu;
using PilotOpenTools.Menu;

namespace OpenToolsMenu.Tests
{
    /// <summary>Общий блок PilotOpenTools в контекстном меню объектов: пункты расширений лежат вместе, после разделителя, в порядке рангов.</summary>
    public class ContextMenuTests
    {
        private static readonly string Ask = Menu.ContextItemName(Menu.RankChat, "Ask");
        private static readonly string LookSelected = Menu.ContextItemName(Menu.RankLookUp, "LookSelected");
        private static readonly string UserAccess = Menu.ContextItemName(Menu.RankLookUp, "UserAccess");

        private static readonly Dictionary<string, Action<FakeMenu>> Modules = new Dictionary<string, Action<FakeMenu>>
        {
            ["Chat"] = m => Menu.AddContextItem(m, Menu.RankChat, "Ask", "Спросить у ИИ", OpenToolsIcons.Ask),
            ["LookUp"] = m =>
            {
                Menu.AddContextItem(m, Menu.RankLookUp, "LookSelected", "LookSelected", OpenToolsIcons.LookSelected);
                Menu.AddContextItem(m, Menu.RankLookUp, "UserAccess", "Права пользователя на объект", OpenToolsIcons.Access);
            },
            ["ForeignA"] = m => m.AddForeign("ForeignA"),
            ["ForeignB"] = m => m.AddForeign("ForeignB"),
        };

        /// <summary>Встроенные пункты клиента: с собственным разделителем, они строятся до расширений.</summary>
        private static FakeMenu ClientMenu()
        {
            var menu = new FakeMenu();
            menu.AddForeign("Open");
            menu.AddSeparator(menu.Count);
            menu.AddForeign("Copy");
            return menu;
        }

        [Fact]
        public void ContextItemName_FollowsTheNamingRules()
        {
            Assert.Equal("OpenToolsCtx_10_Ask", Ask);
            Assert.Equal("OpenToolsCtx_20_LookSelected", LookSelected);
            Assert.Throws<ArgumentException>(() => Menu.ContextItemName(10, "Спросить"));
            Assert.Throws<ArgumentOutOfRangeException>(() => Menu.ContextItemName(100, "A"));
        }

        [Fact]
        public void OneModule_GetsSeparatorThenItems()
        {
            var menu = ClientMenu();
            Modules["LookUp"](menu);
            Assert.Equal(new[] { "Open", "---", "Copy", "---", LookSelected, UserAccess }, menu.Layout());
        }

        [Fact]
        public void EmptyMenu_NeedsNoLeadingSeparator()
        {
            var menu = new FakeMenu();
            Modules["Chat"](menu);
            Assert.Equal(new[] { Ask }, menu.Layout());
        }

        [Fact]
        public void EveryLoadOrder_KeepsTheBlockTogether_AfterOneSeparator_InRankOrder()
        {
            var expectedBlock = new[] { Ask, LookSelected, UserAccess };
            foreach (var order in Permutations(Modules.Keys.ToList()))
            {
                var menu = ClientMenu();
                foreach (var module in order)
                    Modules[module](menu);

                var layout = menu.Layout();
                var block = layout.Where(n => n.StartsWith("OpenToolsCtx_")).ToArray();
                Assert.True(expectedBlock.SequenceEqual(block), string.Join(",", order) + ": " + string.Join(" ", layout));

                var first = Array.IndexOf(layout, Ask);
                // вместе: пункты блока идут подряд
                Assert.True(layout.Skip(first).Take(3).SequenceEqual(expectedBlock), string.Join(",", order) + ": " + string.Join(" ", layout));
                // перед блоком ровно один наш разделитель (кроме встроенного в «Open ---  Copy»)
                Assert.Equal("---", layout[first - 1]);
                Assert.Equal(2, layout.Count(n => n == "---"));
                // чужие пункты никуда не делись
                foreach (var foreign in new[] { "Open", "Copy", "ForeignA", "ForeignB" }.Where(f => order.Contains(f) || f == "Open" || f == "Copy"))
                    Assert.Contains(foreign, layout);
            }
        }

        [Fact]
        public void RepeatedBuildOnTheSameMenu_AddsNothingTwice()
        {
            var menu = ClientMenu();
            Modules["Chat"](menu);
            Modules["LookUp"](menu);
            var before = menu.Layout();
            Assert.False(Menu.AddContextItem(menu, Menu.RankChat, "Ask", "Спросить у ИИ", OpenToolsIcons.Ask));
            Modules["Chat"](menu);
            Modules["LookUp"](menu);
            Assert.Equal(before, menu.Layout());
        }

        [Fact]
        public void ItemsGetTheirIcons()
        {
            var menu = ClientMenu();
            Modules["Chat"](menu);
            var item = menu.Items.Single(i => i.Name == Ask);
            Assert.Equal("Спросить у ИИ", item.Header);
            Assert.True(item.HasIcon);
            Assert.Contains("<svg", System.Text.Encoding.UTF8.GetString(item.Icon));
        }

        [Fact]
        public void WhenNamesDoNotMatchPositions_ItemsAreAppended_WithOneSeparator()
        {
            foreach (var order in Permutations(Modules.Keys.ToList()))
            {
                var menu = ClientMenu();
                menu.ItemNamesExcludeSeparators = true;
                foreach (var module in order)
                    Modules[module](menu);

                var layout = menu.Layout();
                // все пункты на месте, без дублей, разделитель блока один
                Assert.Equal(new[] { Ask, LookSelected, UserAccess }.OrderBy(x => x), layout.Where(n => n.StartsWith("OpenToolsCtx_")).OrderBy(x => x));
                Assert.Equal(2, layout.Count(n => n == "---"));
                Assert.Equal("---", layout[Array.FindIndex(layout, n => n.StartsWith("OpenToolsCtx_")) - 1]);
            }
        }

        [Fact]
        public void WhenSeparatorsAreNotSupported_ItemsAreStillAdded()
        {
            var menu = ClientMenu();
            menu.SeparatorThrows = true;
            Modules["Chat"](menu);
            Modules["LookUp"](menu);
            Assert.Equal(new[] { "Open", "---", "Copy", Ask, LookSelected, UserAccess }, menu.Layout());
        }

        /// <summary>PilotLookUp, issue 26: пункт вставлялся за концом меню, и клиент падал при его открытии.</summary>
        [Fact]
        public void WhenSeparatorIsSilentlyIgnored_ItemsAreAppended()
        {
            foreach (var order in Permutations(new List<string> { "Chat", "LookUp" }))
            {
                var menu = new FakeMenu { SeparatorIgnored = true };
                menu.AddForeign("Open");
                foreach (var module in order)
                    Modules[module](menu);
                Assert.Equal(new[] { "Open", Ask, LookSelected, UserAccess }, menu.Layout());
            }
        }

        [Fact]
        public void WhenCountIsGreaterThanTheRealNumberOfItems_ItemsAreStillAdded()
        {
            var menu = new FakeMenu();
            menu.AddForeign("Open");
            menu.CountExcess = 2;
            Modules["Chat"](menu);
            Modules["LookUp"](menu);
            Assert.Equal(new[] { "Open", Ask, LookSelected, UserAccess }, menu.Layout().OrderBy(n => n == "Open" ? 0 : 1));
        }

        [Fact]
        public void WhenTheMenuTakesNoItems_BuildDoesNotThrow()
        {
            var menu = ClientMenu();
            menu.AddItemThrows = true;
            Assert.False(Menu.AddContextItem(menu, Menu.RankChat, "Ask", "Спросить у ИИ", OpenToolsIcons.Ask));
        }

        [Fact]
        public void Trace_IsWrittenOnlyWhenTheVariableIsSet()
        {
            var path = Path.Combine(Path.GetTempPath(), "opentools-trace-" + Guid.NewGuid().ToString("N") + ".log");
            try
            {
                Modules["Chat"](ClientMenu());
                Assert.False(File.Exists(path));

                Environment.SetEnvironmentVariable(Menu.TraceVariable, path);
                var menu = ClientMenu();
                Modules["Chat"](menu);
                Modules["LookUp"](menu);
                var lines = File.ReadAllLines(path);
                Assert.Equal(3, lines.Length);
                Assert.Contains("context " + Ask + " count=3 names=3 aligned=True index=3 separator=True [Open|<null>|Copy]", lines[0]);
                Assert.Contains("context " + LookSelected, lines[1]);
            }
            finally
            {
                Environment.SetEnvironmentVariable(Menu.TraceVariable, null);
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        private static IEnumerable<List<T>> Permutations<T>(List<T> items)
        {
            if (items.Count <= 1)
            {
                yield return new List<T>(items);
                yield break;
            }
            for (var i = 0; i < items.Count; i++)
            {
                var rest = new List<T>(items);
                rest.RemoveAt(i);
                foreach (var tail in Permutations(rest))
                {
                    tail.Insert(0, items[i]);
                    yield return tail;
                }
            }
        }
    }
}
