# Проба главного меню клиента Pilot

Три одинаковых тестовых модуля (`PotProbeA`, `PotProbeB`, `PotProbeC`), которые по очереди добавляют пункты в одну общую выпадашку главного меню. Нужны, чтобы проверить на живом клиенте, как Pilot строит меню, когда пунктов добавляют несколько модулей, и какие приёмы протокола [меню PilotOpenTools](../README.md) работают.

Что пишет проба в журнал `%LocalAppData%\PotProbe\probe.log`: сколько раз и в каком порядке вызывается `Build`, видит ли модуль пункты соседей (`ItemNames`, `GetItem`), кому приходит щелчок по пункту, какой цвет значков даёт тема клиента.

Сборка и установка (клиент закрыт):

```powershell
foreach ($id in 'A','B','C') { dotnet build PotProbe.csproj -c Release -p:ProbeId=$id }
# каждый модуль в свою папку Development
Copy-Item bin\A\PotProbeA.ext2.dll "$env:LOCALAPPDATA\ASCON\Pilot-ICE Enterprise\Development\PotProbeA\" -Force   # папки создать заранее
```

После проверки папки модулей удалить из `Development` (клиент загружает `*.ext2.dll` из любой подпапки, переименование папки модуль не отключает).
