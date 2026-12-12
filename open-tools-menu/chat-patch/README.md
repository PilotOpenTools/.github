# Правка PilotIntelligentChat (временный файл)

`chat-menu.patch` переносит чат в общую выпадашку «PilotOpenTools» и добавляет пункт «Спросить у ИИ» в контекстное меню объектов. Правка уже поднимает версию чата до 0.2.0 (`Directory.Build.props`, `CHANGELOG.md`, документация, `PackageConsumer`): после слияния остаётся поставить тег `v0.2.0`. Репозиторий чата (`PilotOpenTools/PilotIntelligentChat`) из облачной среды недоступен для записи, поэтому правку применяет и пушит сессия на ПК разработчика.

Применять к `main` чата вместе с файлом `OpenToolsMenu.cs` из этого каталога (кладётся в `src/PilotIntelligentChat.Plugin/Entry/`):

```
git apply --ignore-whitespace chat-menu.patch
```

Удалить этот каталог, когда правка вошла в чат.
