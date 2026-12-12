using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using PilotOpenTools.Menu;
using Xunit;

namespace OpenToolsMenu.Tests
{
    public class OpenToolsMenuTests
    {
        private static readonly string Chat = PilotOpenTools.Menu.OpenToolsMenu.ItemName(PilotOpenTools.Menu.OpenToolsMenu.RankChat, "Chat");
        private static readonly string LookUp = PilotOpenTools.Menu.OpenToolsMenu.ItemName(PilotOpenTools.Menu.OpenToolsMenu.RankLookUp, "LookUp");
        private static readonly string Reports = PilotOpenTools.Menu.OpenToolsMenu.ItemName(PilotOpenTools.Menu.OpenToolsMenu.RankReports, "Reports");
        private static readonly string Dynamo = PilotOpenTools.Menu.OpenToolsMenu.ItemName(PilotOpenTools.Menu.OpenToolsMenu.RankDynamo, "Dynamo");
        private static readonly string TestHost = PilotOpenTools.Menu.OpenToolsMenu.ItemName(PilotOpenTools.Menu.OpenToolsMenu.RankTestHost, "TestHost");

        // Модули так, как их строят настоящие расширения.
        private static readonly Dictionary<string, Action<FakeMenu>> Modules = new Dictionary<string, Action<FakeMenu>>
        {
            ["Chat"] = m => PilotOpenTools.Menu.OpenToolsMenu.AddItem(m, PilotOpenTools.Menu.OpenToolsMenu.RankChat, "Chat", "Чат с ИИ", OpenToolsIcons.Chat),
            ["LookUp"] = m =>
            {
                var sub = PilotOpenTools.Menu.OpenToolsMenu.AddGroup(m, PilotOpenTools.Menu.OpenToolsMenu.RankLookUp, "LookUp", "PilotLookUp", OpenToolsIcons.LookUp);
                if (sub == null)
                    return;
                PilotOpenTools.Menu.OpenToolsMenu.Decorate(sub.AddItem("LookSelected", 0).WithHeader("LookSelected"), OpenToolsIcons.LookSelected);
                PilotOpenTools.Menu.OpenToolsMenu.Decorate(sub.AddItem("LookDB", 1).WithHeader("LookDB"), OpenToolsIcons.LookDb);
            },
            ["Reports"] = m => PilotOpenTools.Menu.OpenToolsMenu.AddItem(m, PilotOpenTools.Menu.OpenToolsMenu.RankReports, "Reports", "Отчёты", OpenToolsIcons.Reports),
            ["Dynamo"] = m => PilotOpenTools.Menu.OpenToolsMenu.AddItem(m, PilotOpenTools.Menu.OpenToolsMenu.RankDynamo, "Dynamo", "DynamoPilot", OpenToolsIcons.Dynamo),
            ["TestHost"] = m => PilotOpenTools.Menu.OpenToolsMenu.AddItem(m, PilotOpenTools.Menu.OpenToolsMenu.RankTestHost, "TestHost", "Запустить тесты", OpenToolsIcons.TestHost),
        };

        private static readonly string[] Expected = { "Chat", "LookUp", "Reports", "Dynamo", "TestHost" };

        public static IEnumerable<object[]> AllOrders()
        {
            foreach (var order in Permutations(Expected.ToList()))
                yield return new object[] { string.Join(",", order) };
        }

        [Theory]
        [MemberData(nameof(AllOrders))]
        public void AnyLoadOrder_GivesOneDropdownInRankOrder(string order)
        {
            var menu = new FakeMenu();
            foreach (var id in order.Split(','))
                Modules[id](menu);

            Assert.Equal(new[] { "PilotOpenTools" }, menu.Names());
            Assert.Equal(new[] { Chat, LookUp, Reports, Dynamo, TestHost }, menu.Names("PilotOpenTools"));
            Assert.Equal(new[] { "LookSelected", "LookDB" }, menu.Names("PilotOpenTools", LookUp));
        }

        [Fact]
        public void SingleModule_CreatesDropdownByItself()
        {
            var menu = new FakeMenu();
            Modules["Reports"](menu);

            Assert.Equal(new[] { "PilotOpenTools" }, menu.Names());
            Assert.Equal(new[] { Reports }, menu.Names("PilotOpenTools"));
            Assert.Equal("PilotOpenTools", menu.Items.Single().Header);
        }

        [Theory]
        [InlineData("Chat,LookUp,Reports")]
        [InlineData("Reports,Chat,LookUp")]
        public void BuildCalledAgain_DoesNotDuplicate(string order)
        {
            var menu = new FakeMenu();
            var ids = order.Split(',');
            foreach (var id in ids)
                Modules[id](menu);
            var before = menu.Names("PilotOpenTools");

            foreach (var id in ids)
                Modules[id](menu);

            Assert.Equal(before, menu.Names("PilotOpenTools"));
            Assert.Equal(new[] { "LookSelected", "LookDB" }, menu.Names("PilotOpenTools", LookUp));
        }

        [Fact]
        public void AddItemAndAddGroup_TellWhenAlreadyThere()
        {
            var menu = new FakeMenu();
            Assert.True(PilotOpenTools.Menu.OpenToolsMenu.AddItem(menu, 30, "Reports", "Отчёты", null));
            Assert.False(PilotOpenTools.Menu.OpenToolsMenu.AddItem(menu, 30, "Reports", "Отчёты", null));
            Assert.NotNull(PilotOpenTools.Menu.OpenToolsMenu.AddGroup(menu, 20, "LookUp", "PilotLookUp", null));
            Assert.Null(PilotOpenTools.Menu.OpenToolsMenu.AddGroup(menu, 20, "LookUp", "PilotLookUp", null));
        }

        [Fact]
        public void UnknownToolsGoAfterKnownOnes_ByRankThenId()
        {
            var menu = new FakeMenu();
            PilotOpenTools.Menu.OpenToolsMenu.AddItem(menu, PilotOpenTools.Menu.OpenToolsMenu.RankOther, "Zeta", "Zeta", null);
            PilotOpenTools.Menu.OpenToolsMenu.AddItem(menu, PilotOpenTools.Menu.OpenToolsMenu.RankOther, "Alpha", "Alpha", null);
            Modules["TestHost"](menu);
            Modules["Chat"](menu);

            Assert.Equal(new[] { Chat, TestHost, "OpenTools_90_Alpha", "OpenTools_90_Zeta" }, menu.Names("PilotOpenTools"));
        }

        [Fact]
        public void ForeignItemsInDropdown_AreKept()
        {
            var menu = new FakeMenu();
            Modules["Reports"](menu);
            menu.Items.Single().Submenu.AddItem("SomethingElse", 0);

            Modules["Chat"](menu);

            // чужой пункт остаётся на месте, новый встаёт перед первым пунктом инструмента с большим рангом
            Assert.Equal(new[] { "SomethingElse", Chat, Reports }, menu.Names("PilotOpenTools"));
        }

        [Fact]
        public void LegacyTopLevelItemsOfOldModules_AreNotTouched()
        {
            var menu = new FakeMenu();
            menu.AddItem("Services", 0);
            menu.AddItem("PilotLookUp", 1);

            Modules["Chat"](menu);

            Assert.Equal(new[] { "Services", "PilotLookUp", "PilotOpenTools" }, menu.Names());
        }

        [Fact]
        public void WhenClientCannotGetSubmenu_ToolFallsBackToOwnTopLevelButton()
        {
            var menu = new FakeMenu { GetItemThrows = true };

            Modules["Reports"](menu);
            var sub = PilotOpenTools.Menu.OpenToolsMenu.AddGroup(menu, PilotOpenTools.Menu.OpenToolsMenu.RankLookUp, "LookUp", "PilotLookUp", null);

            Assert.NotNull(sub);
            Assert.Contains(Reports, menu.Names());
            Assert.Contains(LookUp, menu.Names());
            // повторная сборка: дублей нет
            Modules["Reports"](menu);
            Assert.Null(PilotOpenTools.Menu.OpenToolsMenu.AddGroup(menu, PilotOpenTools.Menu.OpenToolsMenu.RankLookUp, "LookUp", "PilotLookUp", null));
            Assert.Equal(1, menu.Names().Count(n => n == Reports));
        }

        [Theory]
        [InlineData(-1, "Id")]
        [InlineData(100, "Id")]
        [InlineData(10, "")]
        [InlineData(10, "Look.Up")]
        [InlineData(10, "Поиск")]
        [InlineData(10, "Look Up")]
        public void ItemName_RejectsNamesTheClientCannotUse(int rank, string id)
        {
            Assert.ThrowsAny<ArgumentException>(() => PilotOpenTools.Menu.OpenToolsMenu.ItemName(rank, id));
        }

        [Fact]
        public void ItemName_CarriesRankSoNamesSortLikeTheMenu()
        {
            Assert.Equal("OpenTools_05_A", PilotOpenTools.Menu.OpenToolsMenu.ItemName(5, "A"));
            Assert.True(string.CompareOrdinal(PilotOpenTools.Menu.OpenToolsMenu.ItemName(5, "Z"), PilotOpenTools.Menu.OpenToolsMenu.ItemName(10, "A")) < 0);
        }

        [Fact]
        public void CommandIcons_AreSvgWithOneThemeColour()
        {
            foreach (var icon in new[] { OpenToolsIcons.LookSelected, OpenToolsIcons.LookDb, OpenToolsIcons.Search, OpenToolsIcons.Events, OpenToolsIcons.Settings, OpenToolsIcons.Access })
            {
                Assert.False(icon.IsLogo);
                var svg = Encoding.UTF8.GetString(icon.ToSvg());
                Assert.StartsWith("<svg ", svg);
                // темы клиента в тесте нет: берётся запасной цвет
                Assert.Contains("stroke=\"" + OpenToolsIcon.FallbackGlyph + "\"", svg);
                Assert.DoesNotContain("currentColor", svg);
                Assert.Single(System.Text.RegularExpressions.Regex.Matches(svg, "<path "));
            }
        }

        [Fact]
        public void Logos_ArePng48x48_OneForTheRootAndEveryTool()
        {
            var logos = new[] { OpenToolsIcons.Root, OpenToolsIcons.Chat, OpenToolsIcons.LookUp, OpenToolsIcons.Reports, OpenToolsIcons.TestHost, OpenToolsIcons.Dynamo };
            foreach (var icon in logos)
            {
                Assert.True(icon.IsLogo);
                var png = icon.ToPng();
                Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, png.Take(8).ToArray());
                // IHDR: ширина и высота четырьмя байтами, старший первым
                Assert.Equal(48, (png[16] << 24) | (png[17] << 16) | (png[18] << 8) | png[19]);
                Assert.Equal(48, (png[20] << 24) | (png[21] << 16) | (png[22] << 8) | png[23]);
                Assert.InRange(png.Length, 500, 8000);
            }
            Assert.Equal(logos.Length, logos.Select(l => Convert.ToBase64String(l.ToPng())).Distinct().Count());
        }

        [Fact]
        public void IconsAreAttached_ToolsAndRootGetLogos()
        {
            var menu = new FakeMenu();
            Modules["Chat"](menu);
            var root = menu.Items.Single();
            var tool = (FakeItem)root.Submenu.Items.Single();
            Assert.True(root.HasIcon);
            Assert.True(tool.HasIcon);
            // логотип уходит как картинка (в режиме без WPF как байты PNG), а не как SVG контуров
            if (tool.Icon != null)
                Assert.Equal(0x89, tool.Icon[0]);
            else
                Assert.NotNull(tool.Image);
        }

        [Fact]
        public void IconFailure_DoesNotBreakTheMenu()
        {
            var menu = new FakeMenu();
            var broken = OpenToolsIcon.Logo("не base64");
            Assert.True(PilotOpenTools.Menu.OpenToolsMenu.AddItem(menu, PilotOpenTools.Menu.OpenToolsMenu.RankOther, "Broken", "Сломанный значок", broken));
            var tool = menu.Items.Single().Submenu.Items.Single();
            Assert.Equal("Сломанный значок", tool.Header);
            Assert.False(tool.HasIcon);
        }

        [Fact]
        public void RootSuffix_GoesToTheRootHeader_WhicheverModuleCreatesTheRoot()
        {
            PilotOpenTools.Menu.OpenToolsMenu.SetRootSuffix("srv-01");
            try
            {
                foreach (var first in Modules.Keys)
                {
                    var menu = new FakeMenu();
                    Modules[first](menu);
                    Assert.Equal("PilotOpenTools · srv-01", menu.Items.Single().Header);
                }
            }
            finally
            {
                PilotOpenTools.Menu.OpenToolsMenu.SetRootSuffix(null);
            }
        }

        [Fact]
        public void RootHeader_IsPlain_WithoutSuffix_AndSuffixIsTrimmedAndClipped()
        {
            PilotOpenTools.Menu.OpenToolsMenu.SetRootSuffix(null);
            var menu = new FakeMenu();
            Modules["Chat"](menu);
            Assert.Equal("PilotOpenTools", menu.Items.Single().Header);

            PilotOpenTools.Menu.OpenToolsMenu.SetRootSuffix("   ");
            Assert.Equal("PilotOpenTools", PilotOpenTools.Menu.OpenToolsMenu.RootHeaderNow());
            PilotOpenTools.Menu.OpenToolsMenu.SetRootSuffix("  " + new string('x', 200) + "  ");
            try
            {
                Assert.Equal("PilotOpenTools · " + new string('x', 60), PilotOpenTools.Menu.OpenToolsMenu.RootHeaderNow());
            }
            finally
            {
                PilotOpenTools.Menu.OpenToolsMenu.SetRootSuffix(null);
            }
        }

        [Fact]
        public void RootSuffix_ChangedLater_AppliesToMenusBuiltAfterIt()
        {
            // Меню строится много раз при старте, каждый раз заново: подпись, выставленная позже, попадает в следующую сборку.
            var first = new FakeMenu();
            Modules["Chat"](first);
            Assert.Equal("PilotOpenTools", first.Items.Single().Header);
            PilotOpenTools.Menu.OpenToolsMenu.SetRootSuffix("srv-02");
            try
            {
                var second = new FakeMenu();
                Modules["Chat"](second);
                Assert.Equal("PilotOpenTools · srv-02", second.Items.Single().Header);
            }
            finally
            {
                PilotOpenTools.Menu.OpenToolsMenu.SetRootSuffix(null);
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
