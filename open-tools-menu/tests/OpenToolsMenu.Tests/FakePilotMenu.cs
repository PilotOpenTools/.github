using System;
using System.Collections.Generic;
using System.Linq;
using Ascon.Pilot.SDK.Menu;

namespace OpenToolsMenu.Tests
{
    /// <summary>
    /// Модель главного меню клиента для проверки протокола: один общий построитель на все модули, пункты видны всем
    /// (<c>ItemNames</c>), <c>GetItem</c> отдаёт подменю пункта. Устройство клиента подтверждено живой пробой (см. README протокола).
    /// </summary>
    internal sealed class FakeMenu : IMenuBuilder
    {
        private readonly List<FakeItem> _items = new List<FakeItem>();

        /// <summary>Принудительная ошибка: имитация клиента, у которого <c>GetItem</c> не работает.</summary>
        public bool GetItemThrows { get; set; }

        public IReadOnlyList<FakeItem> Items => _items;

        public IEnumerable<string> ItemNames => _items.Select(i => i.Name).ToList();

        public int Count => _items.Count;

        public void AddSeparator(int index) => throw new NotSupportedException();

        public IMenuItemBuilder AddItem(string name, int index)
        {
            if (index < 0 || index > _items.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            if (_items.Any(i => i.Name == name))
                throw new ArgumentException("Повторное имя пункта: " + name);
            var item = new FakeItem(name, this);
            _items.Insert(index, item);
            return item;
        }

        public ICheckableMenuItemBuilder AddCheckableItem(string name, int index) => throw new NotSupportedException();

        public IMenuItemBuilder ReplaceItem(string name) => throw new NotSupportedException();

        public void RemoveItem(string name) => _items.RemoveAll(i => i.Name == name);

        public IMenuBuilder GetItem(string name)
        {
            if (GetItemThrows)
                throw new InvalidOperationException("GetItem не поддерживается");
            return _items.Single(i => i.Name == name).Submenu;
        }

        /// <summary>Имена пунктов вложенного меню по пути, например <c>Names("PilotOpenTools")</c>.</summary>
        public string[] Names(params string[] path)
        {
            var menu = this;
            foreach (var name in path)
                menu = menu._items.Single(i => i.Name == name).Submenu;
            return menu._items.Select(i => i.Name).ToArray();
        }
    }

    internal sealed class FakeItem : IMenuItemBuilder
    {
        public FakeItem(string name, FakeMenu owner)
        {
            Name = name;
            Submenu = new FakeMenu();
        }

        public string Name { get; }
        public string Header { get; private set; }
        public byte[] Icon { get; private set; }

        /// <summary>Картинка, переданная через <c>WithIcon(ImageSource)</c> (в режиме без WPF логотип приходит байтами PNG в <see cref="Icon"/>).</summary>
        public System.Windows.Media.ImageSource Image { get; private set; }

        public bool HasIcon => Icon != null || Image != null;
        public FakeMenu Submenu { get; }
        public bool HasSubmenu { get; private set; }

        public IMenuItemBuilder WithHeader(string header) { Header = header; return this; }

        public IMenuItemBuilder WithIcon(byte[] icon) { Icon = icon; return this; }

        public IMenuItemBuilder WithIcon(System.Windows.Media.ImageSource icon) { Image = icon; return this; }

        public IMenuItemBuilder WithIsEnabled(bool value) => this;

        public IMenuBuilder WithSubmenu() { HasSubmenu = true; return Submenu; }
    }
}
