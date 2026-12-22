# Деплой на Contabo (Cloud VPS 6, Сингапур)

Один сервер x86-64: Caddy (HTTPS) → Next.js и .NET API → PostgreSQL, всё в Docker.
Первую настройку сервера и каждый деплой делает `.github/workflows/deploy.yml` при пуше в ветку `release`.

## 1. Заказ (PO, один раз)
1. contabo.com → **Cloud VPS 6**, хранилище **100 GB NVMe**, регион **Singapore**, образ **Ubuntu 24.04**.
2. В поле SSH key вставьте публичный ключ деплоя (`rental-deploy-key/rental.pub`). Root-пароль задайте свой и не передавайте.
3. Дождитесь письма с IP. В панели Contabo → Firewall оставьте открытыми только 22, 80, 443 (TCP) и 443 (UDP).

## 2. Секреты GitHub (Settings → Secrets and variables → Actions)
| Секрет | Значение |
|---|---|
| `DEPLOY_HOST` | IP сервера |
| `DEPLOY_USER` | `root` |
| `DEPLOY_SSH_KEY` | приватный ключ `rental-deploy-key/rental` |
| `DEPLOY_SITE` | `<IP>.sslip.io` или свой домен |
| `MODERATOR_EMAIL` | email администратора |

## 3. Деплой
Пуш в `release` (или **Re-run** последнего запуска *deploy*). Первый запуск сам ставит Docker, файрвол, обновления,
ночной бэкап и создаёт `/opt/rental/.env` со случайным паролем базы (`deploy/cloud-init.sh`), затем поднимает сайт
и проверяет `https://<DEPLOY_SITE>/health`.

Обслуживание, логи и восстановление из бэкапа — как в `docs/deploy-oracle.md` (раздел «Обслуживание»), только
пользователь `root`. Снапшот в панели Contabo перед крупными изменениями — бесплатно.
