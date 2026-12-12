// Копия интерфейсов меню из Ascon.Pilot.SDK 26.20 (сверена с декомпилированной сборкой), чтобы тесты шли на Linux без WPF и без самого SDK.
// ImageSource лежит в PresentationCore, которого на Linux нет, поэтому здесь он заменён пустым классом.
// На Windows тесты собираются против настоящего SDK: dotnet test -p:RealSdk=true (так делает CI).
using System.Collections.Generic;

namespace System.Windows.Media
{
    public abstract class ImageSource
    {
    }
}

namespace Ascon.Pilot.SDK.Menu
{
    public interface IMenuBuilder
    {
        IEnumerable<string> ItemNames { get; }
        int Count { get; }
        void AddSeparator(int index);
        IMenuItemBuilder AddItem(string name, int index);
        ICheckableMenuItemBuilder AddCheckableItem(string name, int index);
        IMenuItemBuilder ReplaceItem(string name);
        void RemoveItem(string name);
        IMenuBuilder GetItem(string name);
    }

    public interface IMenuItemBuilder
    {
        IMenuItemBuilder WithHeader(string header);
        IMenuItemBuilder WithIcon(byte[] icon);
        IMenuItemBuilder WithIcon(System.Windows.Media.ImageSource icon);
        IMenuItemBuilder WithIsEnabled(bool value);
        IMenuBuilder WithSubmenu();
    }

    public interface ICheckableMenuItemBuilder : IMenuItemBuilder
    {
        ICheckableMenuItemBuilder WithIsChecked(bool value);
    }
}
