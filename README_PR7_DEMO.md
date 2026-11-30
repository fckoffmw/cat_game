# ПР‑7. Как сдаём

## До защиты

- На сервере нужны Linux x86_64, публичный IPv4, Docker Compose, `git`, `curl` и один распаковщик — `unzip` или Python 3. Откройте входящие **UDP 7777 и 27015** в настройках VM и облачной сети.
- На оба Mac скачайте ZIP, распакуйте и откройте `Rooftop.app`. Войдите в Steam под разными аккаунтами. Для проверки входа извне используйте Mac за пределами сети VM. [Скачать игру для Mac](https://github.com/fckoffmw/cat_game/releases/download/pr7-rc1/Rooftop_macOS_PR7.zip)
- Игрок А будет выходить и заходить снова. Игрок Б остаётся в матче. На защите держите открытыми оба окна игры и терминал VM.

## 1. Запускаем сервер и заходим по IP

На VM выполните команды из нового каталога. Последняя команда открывает лог сервера.

```bash
git clone -b feature/pr7-integration https://github.com/fckoffmw/cat_game.git &&
cd cat_game &&
mkdir -p Builds &&
(
  set -e
  cd Builds
  release=https://github.com/fckoffmw/cat_game/releases/download/pr7-rc1
  curl -fLO "$release/Rooftop_Server_PR7.tar.gz"
  curl -fLO "$release/SHA256SUMS"
  sha256sum -c --ignore-missing SHA256SUMS
  tar --exclude='*/._*' -xzf Rooftop_Server_PR7.tar.gz
) &&
Tools/fetch_pr7_steam_runtime.sh &&
docker compose -f deploy/compose.yaml up -d --build ip &&
docker compose -f deploy/compose.yaml logs -f ip
```

1. Покажите в логе `SERVER_READY` и `host=False localPlayer=False`. Скажите «Сервер запущен отдельно, и на нём нет игрока». Чтобы вернуться к командам, нажмите **Ctrl+C**.
2. На обоих Mac **в левой панели** введите публичный IP VM и порт **7777**. Нажмите **Подключиться** под полями адреса. Раунд начнётся сам, когда зайдёт второй игрок.
3. Подвигайтесь по очереди, чтобы движение каждого было видно на другом экране. Подойдите к рыбке и отнесите её к коробке своего цвета. Покажите общий счёт **1:1**.
4. А нажимает **Отключиться**. Б остаётся на крыше и сдаёт ещё одну рыбку до конца раунда. Покажите **2 очка у Б**.

## 2. Находим сервер через Steam и заходим снова

На VM в папке `cat_game` переключите профиль.

```bash
docker compose -f deploy/compose.yaml stop ip &&
docker compose -f deploy/compose.yaml up -d steam &&
docker compose -f deploy/compose.yaml logs -f steam
```

1. Дождитесь `STEAM_CONNECTED`. На обоих Mac нажмите **Найти Steam-сессию → Найти серверы → выбрать Rooftop (карта VentRoof) → Подключиться**.
2. Покажите двух котов на крыше. А нажимает **Отключиться**, снова находит сервер и заходит. Б всё это время остаётся в игре.
3. На VM нажмите **Ctrl+C**, выполните `docker compose -f deploy/compose.yaml restart steam` и снова откройте лог командой `docker compose -f deploy/compose.yaml logs -f steam`. После новой строки `STEAM_CONNECTED` снова нажмите **Найти серверы** на Mac и зайдите в Rooftop.

## 3. Что отдаём преподавателю

Сохраните кадры **счёта до и после выхода А**, **двух котов после входа через Steam** и **строки Rooftop в поиске после рестарта**. На VM сохраните логи командой ниже.

```bash
docker compose -f deploy/compose.yaml --profile ip --profile steam logs --no-color > pr7-server.log
```

Приложите кадры и лог к PR №10. Для сдачи покажите PR и релиз со сборками. [PR №10](https://github.com/fckoffmw/cat_game/pull/10) · [Релиз](https://github.com/fckoffmw/cat_game/releases/tag/pr7-rc1)
