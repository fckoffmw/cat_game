# ПР‑7. Сборка и запуск Rooftop

Карта `Assets/Rooftop/VentRoof.unity`. Unity 6000.3.10f1, Netcode for GameObjects 2.7.0, Facepunch.Steamworks. Для защиты используйте [сценарий демонстрации и отчёт](PR7_Report_and_Defense.md).

## 1. Взять сборки

Скачайте архивы и `SHA256SUMS` с [релиза ПР‑7 в GitHub](https://github.com/fckoffmw/cat_game/releases/tag/pr7-rc1). Распаковывайте весь пакет, включая `Rooftop_Data`, библиотеки и плагины.

На VM возьмите конфигурацию Docker из ветки итогового PR.

```sh
git clone --branch feature/pr7-integration https://github.com/fckoffmw/cat_game.git
cd cat_game
```

На Linux положите `Rooftop_Server_PR7.tar.gz` и `SHA256SUMS` в `Builds/` внутри клона. Проверьте архив и распакуйте его из корня проекта.

```sh
(cd Builds && sha256sum -c --ignore-missing SHA256SUMS && tar --exclude='*/._*' -xzf Rooftop_Server_PR7.tar.gz)
test -f Builds/PR7_LinuxServer/Rooftop.x86_64
```

Для исходного архива Арины SHA‑256 равна `6c50aa76589f815d961f2af33102be72c483f68253e610533a5bb1ed757b1a74`. В переданной копии имя файла содержало опечатку `Rooftop_Sever_PR7.tar.gz`. Версия Арины пригодна для первого запуска в профиле `ip` и использует прежний игровой транспорт. Распаковывайте её для диагностики в отдельный каталог.

На каждом Mac откройте `Rooftop.app` из архива `Rooftop_macOS_PR7.zip`. Если macOS запросит разрешение на первый запуск, используйте **Finder → контекстное меню приложения → Открыть** либо **Системные настройки → Конфиденциальность и безопасность → Всё равно открыть**. Для Steam-профиля заранее запустите приложение Steam, войдите в учётную запись и проверьте, что Steam в сети. На двух Mac используйте два аккаунта.

## 2. Собрать из исходников

В Unity Hub для Unity **6000.3.10f1** установите **Linux Dedicated Server Build Support**. Для сборки диагностического Linux-клиента установите **Linux Build Support (Mono)**. Для Windows-клиента требуется **Windows Build Support (Mono)**. Закройте Unity Editor перед командной сборкой.

```sh
Tools/build_pr7.sh linux-server
Tools/build_pr7.sh macos
# Дополнительные цели для проверки совместимости
Tools/build_pr7.sh linux-client
Tools/build_pr7.sh windows
```

Для иного пути к редактору задайте `UNITY_EXE`. На Windows сервер собирается через `build_linux.bat`. В редакторе доступны **File → Build Profiles → Linux Server → Switch Profile → Development Build → Build**. В Scene List первой должна быть `VentRoof`. Сохраните результат как `Builds/PR7_LinuxServer/Rooftop.x86_64`. Успех командной сборки отмечен `BUILD SUCCESS` в `Logs/pr7-*-build.log`. Серверная цель Unity включает `StandaloneBuildSubtarget.Server`. [Unity 6.3 Dedicated Server](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/dedicated-server/build).

Упакуйте сборки из корня проекта и запишите их SHA‑256.

```sh
COPYFILE_DISABLE=1 tar -czf Builds/Rooftop_Server_PR7.tar.gz -C Builds PR7_LinuxServer
ditto -c -k --keepParent Builds/PR7_macOS/Rooftop.app Builds/Rooftop_macOS_PR7.zip
(cd Builds && shasum -a 256 Rooftop_Server_PR7.tar.gz Rooftop_macOS_PR7.zip)
```

## 3. Запустить на Linux VM с Docker

Нужны Linux x86_64, публичный IPv4, Docker Engine и Compose v2. На VM и в правилах облачной сети откройте входящий **UDP 7777** для игрового трафика. В Steam-профиле дополнительно откройте **UDP 27015** для A2S-запросов к серверу. Для SSH **TCP 22** ограничьте доверенными административными IP на стороне облачной сети. Сервер должен иметь исходящий доступ к Steam. При проверке извне используйте машину вне локальной сети VM.

Запустите контейнер из корня проекта на VM.

```sh
docker compose -f deploy/compose.yaml up -d --build ip
docker compose -f deploy/compose.yaml logs -f ip
```

В другом терминале можно получить состояние и конфигурацию. `Ctrl+C` закрывает просмотр логов.

```sh
docker compose -f deploy/compose.yaml ps
docker compose -f deploy/compose.yaml config
docker inspect -f 'user={{.Config.User}} restart={{.RestartCount}}' \
  "$(docker compose -f deploy/compose.yaml ps -q ip)"
```

Ищите `SERVER_READY scene=VentRoof ... driver=EncryptedTransport host=False localPlayer=False`. Два человека вводят публичный IPv4 и порт в левой панели «Адрес и UDP-порт» и нажимают её кнопку **Подключиться**. Сервер автоматически начнёт раунд с двумя игроками. Для командной проверки подойдёт Linux-клиент или исполняемый файл внутри macOS-приложения.

```sh
python3 Tools/check_pr7.py "/путь/к/исполняемому/файлу" Logs/pr7-run --host IPV4_VM --port 7777
```

Для macOS можно добавить `--screenshots`. В Linux используйте графический сеанс или `xvfb-run` с тем же флагом. Для демонстрации с ноутбуков управляйте двумя котами вручную.

Для Steam остановите IP-профиль, чтобы освободить игровой порт. Скрипт скачает пакет Valve SteamCMD через `curl`, проверит SHA‑256 и извлечёт Linux x86_64 `steamclient.so` через `unzip` либо Python 3. Можно задать `ROOF_STEAMCLIENT_PATH` с абсолютным путём к библиотеке из собственной установки SteamCMD. [Steamworks Game Servers](https://partner.steamgames.com/doc/features/multiplayer/game_servers).

```sh
docker compose -f deploy/compose.yaml stop ip
Tools/fetch_pr7_steam_runtime.sh
docker compose -f deploy/compose.yaml up -d --build steam
docker compose -f deploy/compose.yaml logs -f steam
```

Ищите `TRANSPORT_LISTEN driver=SteamSocketsTransport route=direct-ip`, `SERVER_READY`, затем `STEAM_CONNECTED`. Для проверки из внешней сети выполните `python3 Tools/query_pr7_steam.py IPV4_VM 27015`. Ответ A2S подтверждает доступность порта запросов и метаданных. Публикацию в общем каталоге подтверждайте отдельно через **Найти Steam-сессию → Найти серверы** на Mac. Выберите **Rooftop | VentRoof**, нажмите **Подключиться** и дождитесь появления кота и строки `PR7 STEAM_JOINED` в журнале клиента.

Стандартные значения можно переопределить через `ROOF_GAME_PORT`, `ROOF_QUERY_PORT` и `ROOF_BIND`. Значение `ROOF_BIND=127.0.0.1` удобно для локального теста. Для VM по умолчанию используется `0.0.0.0`. Внешний адрес и опубликованные порты должны быть достижимы с клиентских машин. Docker `EXPOSE` описывает порт образа, а Compose `ports` публикует его. Базовый Ubuntu 24.04 закреплён digest. Сервер работает как UID/GID 10001. [Публикация портов Docker](https://docs.docker.com/get-started/docker-concepts/running-containers/publishing-ports/).

## 4. Перезапуск, завершение и логи

```sh
mkdir -p Logs/pr7-defense
docker compose -f deploy/compose.yaml logs --no-color ip > Logs/pr7-defense/ip-server.log
docker compose -f deploy/compose.yaml restart steam
docker compose -f deploy/compose.yaml logs -f steam
```

После второй строки `STEAM_CONNECTED` повторите поиск на одном из Mac. После штатного `docker compose -f deploy/compose.yaml stop steam` сохраните журнал.

```sh
docker compose -f deploy/compose.yaml logs --no-color steam > Logs/pr7-defense/steam-server.log
```

При остановке обёртка Docker запрашивает штатное завершение Unity, а Steam снимает рекламу и завершает соединение с каталогом. В логе появляются `SERVER_STOP_REQUESTED` и `STEAM_STOPPED`. Для проверки аварийной политики используйте тестовый контейнер и завершите его игровой процесс изнутри. Compose сохраняет политику `unless-stopped`. Измерьте `RestartCount` и дождитесь новой строки `SERVER_READY`. Команды проверки приведены в [workflow](../.github/workflows/pr7-smoke.yml).

На Mac журнал по умолчанию находится в `~/Library/Logs/DefaultCompany/game_cats/Player.log`. Для двух запусков на одном Mac укажите разные файлы через `-logFile`.

```sh
open -n "/путь/к/Rooftop.app" --args -logFile "$HOME/Desktop/pr7-client-A.log"
```

Для сдачи сохраните серверный лог, логи двух игроков, скриншот строки Steam-поиска, скриншот счёта после сдачи рыбок и кадр повторного поиска после рестарта. Если Steam не загружается, посмотрите `STEAM_INIT_FAILED` и путь к `steamclient.so`. Если сервер отвечает на 27015, но не отображается в браузере, проверьте наличие `STEAM_CONNECTED`, публичный IPv4, доступность UDP с другой сети и обе метки. Если сервер виден, но вход не проходит, отдельно проверьте UDP 7777 и состояние `TRANSPORT_CONNECTED` на обоих концах.
