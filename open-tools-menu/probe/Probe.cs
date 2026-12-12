using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Media;
using Ascon.Pilot.SDK;
using Ascon.Pilot.SDK.Menu;

namespace PotProbe
{
    // Проба: как клиент Pilot строит главное меню, когда несколько модулей добавляют пункты.
    // Ничего не делает с данными Pilot; пишет журнал %LocalAppData%\PotProbe\probe.log и показывает пункты меню.
    [Export(typeof(IMenu<MainViewContext>))]
    public sealed class Probe : IMenu<MainViewContext>
    {
#if PROBE_A
        private const string Id = "A";
#elif PROBE_B
        private const string Id = "B";
#else
        private const string Id = "C";
#endif
        private const string Root = "PotRoot";
        private static int _builds;
        private static readonly object Gate = new object();

        public void Build(IMenuBuilder builder, MainViewContext context)
        {
            var n = ++_builds;
            Log($"Build #{n}: builder#{H(builder)} Count={builder.Count} items=[{string.Join(", ", builder.ItemNames)}]");
            try
            {
                if (Id == "A" && n == 1)
                    LogTheme();

                // 1. Корень: найти или создать
                var existed = builder.ItemNames.Contains(Root);
                if (!existed)
                {
                    var rootItem = builder.AddItem(Root, builder.Count).WithHeader("PilotOpenTools [проба]").WithIcon(Svg("M9 7 V5.5 A1.5 1.5 0 0 1 10.5 4 H13.5 A1.5 1.5 0 0 1 15 5.5 V7 M4 9 A2 2 0 0 1 6 7 H18 A2 2 0 0 1 20 9 V17 A2 2 0 0 1 18 19 H6 A2 2 0 0 1 4 17 Z M4 12.5 H20"));
                    Log($"  root created by {Id}; WithSubmenu#{H(rootItem.WithSubmenu())}");
                }
                else
                {
                    Log($"  root already exists (seen by {Id})");
                }

                // 2. Подменю корня через GetItem
                var sub = builder.GetItem(Root);
                Log($"  GetItem({Root}) => #{H(sub)} Count={sub?.Count} items=[{string.Join(", ", sub?.ItemNames ?? new string[0])}]");
                if (sub == null)
                    return;

                // 3. Свой пункт в выпадашке: SVG-иконка, с порядком по рангу (A=10, B=20, C=30)
                var rank = Id == "A" ? "10" : Id == "B" ? "20" : "30";
                var name = $"PotRoot_{rank}_{Id}";
                var index = 0;
                foreach (var existing in sub.ItemNames)
                {
                    if (string.CompareOrdinal(existing, name) > 0)
                        break;
                    index++;
                }
                if (!sub.ItemNames.Contains(name))
                {
                    var item = sub.AddItem(name, index).WithHeader($"Проба {Id}: SVG-иконка (индекс {index})").WithIcon(Svg("M3 12 H7 L9.5 6 L13.5 18 L16 12 H21"));
                    Log($"  added {name} at index {index}");

                    // 4. Вложенная группа: корень > группа > команды (3 уровня) и иконка-ImageSource
                    var group = sub.AddItem($"PotGroup_{rank}_{Id}", sub.Count).WithHeader($"Проба {Id}: группа ▸").WithIcon(Img("M4 6 H20 M4 12 H20 M4 18 H20")).WithSubmenu();
                    group.AddItem($"PotCmd_{Id}_1", 0).WithHeader($"{Id}: команда 1 (ImageSource)").WithIcon(Img("M5 12 L10 17 L19 7"));
                    group.AddItem($"PotCmd_{Id}_2", 1).WithHeader($"{Id}: команда 2 (без иконки)");
                    Log($"  added group PotGroup_{rank}_{Id} with 2 commands; sub.Count now {sub.Count}");
                }
                else
                {
                    Log($"  {name} already present, skipped");
                }

                // 5. Старый стиль: свой верхний пункт рядом (для сравнения, только у модуля C)
                if (Id == "C" && !builder.ItemNames.Contains("PotLegacy_C"))
                {
                    builder.AddItem("PotLegacy_C", builder.Count).WithHeader("PotLegacy C (старый стиль)").WithSubmenu().AddItem("PotLegacy_C_1", 0).WithHeader("Старый стиль: команда");
                    Log("  legacy top-level item added by C");
                }
            }
            catch (Exception ex)
            {
                Log($"  ОШИБКА в Build: {ex}");
            }
            Log($"  after: Count={builder.Count} items=[{string.Join(", ", builder.ItemNames)}]");
        }

        public void OnMenuItemClick(string name, MainViewContext context)
        {
            Log($"CLICK '{name}' received by module {Id}");
            if (name.Contains("_" + Id + "_") || name.EndsWith("_" + Id) || name.StartsWith("PotCmd_" + Id))
                MessageBox.Show($"Модуль {Id} получил клик: {name}", "PotProbe");
        }

        // ---- иконки ----
        private static string Glyph = "#606161";

        private static byte[] Svg(string d)
        {
            var svg = $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\"><path d=\"{d}\" fill=\"none\" stroke=\"{Glyph}\" stroke-width=\"1.8\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/></svg>";
            return Encoding.UTF8.GetBytes(svg);
        }

        private static ImageSource Img(string d)
        {
            var pen = new Pen(new SolidColorBrush((Color)ColorConverter.ConvertFromString(Glyph)), 1.8) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
            pen.Freeze();
            var drawing = new GeometryDrawing(null, pen, Geometry.Parse(d));
            // невидимый прямоугольник 24x24 задаёт размер картинки
            var group = new DrawingGroup();
            group.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, 24, 24))));
            group.Children.Add(drawing);
            group.Freeze();
            var image = new DrawingImage(group);
            image.Freeze();
            return image;
        }

        // ---- тема ----
        private static void LogTheme()
        {
            try
            {
                var asm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "Ascon.Pilot.Theme");
                Log($"  theme assembly: {(asm == null ? "нет" : asm.GetName().ToString())}");
                var type = asm?.GetType("Ascon.Pilot.Theme.ColorScheme.ColorScheme");
                if (type != null)
                {
                    foreach (var p in new[] { "GlyphColor", "ForegroundColor", "BackgroundColor", "ToolBarBackgroundColor", "AccentColor" })
                    {
                        var value = type.GetProperty(p, BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
                        Log($"  ColorScheme.{p} = {value}");
                    }
                    var theme = type.GetField("_currentTheme", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null);
                    Log($"  ColorScheme._currentTheme = {theme}");
                }
                var app = Application.Current;
                if (app != null)
                {
                    foreach (var key in new object[] { SystemColors.MenuTextBrushKey, SystemColors.MenuBrushKey, "ForegroundBrush", "GlyphBrush", "BackgroundBrush", "MenuForeground", "MenuBackground" })
                    {
                        var res = app.TryFindResource(key);
                        Log($"  resource {key} = {res}");
                    }
                    foreach (var d in app.Resources.MergedDictionaries)
                        Log($"  merged dictionary: {d.Source}");
                }
            }
            catch (Exception ex)
            {
                Log($"  тема: ошибка {ex.Message}");
            }
        }

        private static string H(object o) => o == null ? "null" : RuntimeHelpers.GetHashCode(o).ToString("x");

        private static void Log(string line)
        {
            try
            {
                lock (Gate)
                {
                    var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PotProbe");
                    Directory.CreateDirectory(dir);
                    File.AppendAllText(Path.Combine(dir, "probe.log"), $"{DateTime.Now:HH:mm:ss.fff} [{Id}] {line}{Environment.NewLine}");
                }
            }
            catch { }
        }
    }
}
