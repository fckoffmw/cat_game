# ПР‑7. Сборка Linux Dedicated Server

1. В Unity Hub откройте **Installs → 6000.3.10f1 → Add modules** и установите **Linux Dedicated Server Build Support**. Если профиля нет, кнопка **Install with Unity Hub** в Build Profiles покажет нужный модуль.
2. В Unity выберите **File → Build Profiles → Add Build Profile → Linux Server** (Intel 64-bit) и нажмите **Switch Profile**. Убедитесь, что в **Scene List** включена `Assets/Rooftop/VentRoof.unity` и она первая. Включите **Development Build** для учебной проверки. **Script Debugging**, **Autoconnect Profiler** и **Deep Profiling Support** оставьте выключенными.
3. Нажмите **Build** и сохраните сборку как `Builds/PR7_LinuxServer/Rooftop.x86_64`. Передавайте всю папку, включая `_Data`, `UnityPlayer.so` и плагины. [Руководство Unity 6.3 по Dedicated Server](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/dedicated-server/build).

Для автоматической сборки закройте Unity Editor и из корня проекта запустите в PowerShell:

```powershell
.\build_linux.bat
```

Скрипт собирает Linux x64 Dedicated Server с `Development Build`. Успех отмечается строкой `BUILD SUCCESS` в `Logs/build.log`. Для нестандартного пути к редактору задайте переменную окружения `UNITY_EXE`.

## Архив для Вани

Из корня проекта в PowerShell:

```powershell
tar.exe -czf .\Builds\Rooftop_Server_PR7.tar.gz -C .\Builds PR7_LinuxServer
Get-FileHash .\Builds\Rooftop_Server_PR7.tar.gz -Algorithm SHA256
```

На Linux:

```sh
tar -xzf Rooftop_Server_PR7.tar.gz
cd PR7_LinuxServer
chmod +x Rooftop.x86_64
./Rooftop.x86_64 -server -roofPort 7777 -steamQueryPort 27015 -logFile -
```

## Проверка запуска

- `PR7 SERVER_READY ... host=False localPlayer=False` подтверждает запуск без локального кота. Подключите два обычных клиента к игровому порту **7777/UDP**. `PR7 ROUND_STARTED players=2` подтверждает старт раунда. Проверьте движение обоих, подбор/сдачу рыбки и выход одного клиента. После результата следующий раунд запускается через 10 секунд при наличии минимум двух игроков.
- Для диагностического теста по IP добавьте `-noSteam` на сервере. В обоих профилях игровой транспорт по умолчанию использует шифрование ПР‑6. Для прежнего учебного сравнения в открытом виде запустите сервер и оба клиента с `-roofPlaintext`.
- Steam использует тестовый **App ID 480**, имя `Rooftop`, карту `VentRoof`, лимит 3 и метки `rooftop_catgame_pr7,build_pr7_v1`. Порт запросов **27015/UDP** отделён от игрового. `STEAM_LOGON_REQUESTED` означает отправку запроса, `STEAM_CONNECTED` означает подключение к Steam. Доступность в списке нужно проверить отдельно с клиента. [Steamworks Game Server API](https://partner.steamgames.com/doc/api/ISteamGameServer).
- Если в Linux-логах Steam не может загрузить `steamclient.so`, установите SteamCMD и сделайте доступной его 64-битную `steamclient.so` в `~/.steam/sdk64/` пользователя, запускающего сервер. Диагностику игровых подключений можно продолжить с `-noSteam`.
- Эта интеграция публикует запись Steam. Поиск сессий на клиенте, Steam Sockets/relay и развёртывание на VM требуют отдельной проверки и работы.

В локальной Windows-проверке с `-server -batchmode -nographics -noSteam` два отдельных клиента подключились по шифрованному транспорту. Сервер запустил раунд, принял оба прыжка и продолжил матч после отключения одного клиента. Linux-сборка и регистрация в Steam этим прогоном не проверялись.
