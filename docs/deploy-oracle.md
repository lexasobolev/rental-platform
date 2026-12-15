# Деплой на Oracle Cloud Always Free

Один сервер ARM (Ampere A1, бесплатно до 2 OCPU / 12 ГБ), на нём Docker: Caddy (HTTPS) → Next.js и .NET API → PostgreSQL.
Обновление сайта — пуш в ветку `release`, остальное делает `.github/workflows/deploy.yml`.

## 1. Аккаунт и сервер (один раз, ~30 минут)

1. Зарегистрируйтесь на https://signup.cloud.oracle.com. **Home region выберите Singapore** (ближе всего к Таиланду;
   поменять потом нельзя). Карта нужна для проверки личности, Always Free ресурсы бесплатны.
2. Создайте SSH-ключ на своём компьютере (PowerShell): `ssh-keygen -t ed25519 -f $HOME\.ssh\rental -C rental-deploy`
   (пароль к ключу оставьте пустым — им будет пользоваться GitHub Actions).
3. Console → **Compute → Instances → Create instance**:
   - Image: **Canonical Ubuntu 24.04** (не Minimal).
   - Shape: **Ampere → VM.Standard.A1.Flex, 2 OCPU, 12 GB** (помечено *Always Free-eligible*).
   - Networking: оставьте создание новой VCN и **публичного IPv4**.
   - SSH keys: вставьте содержимое `rental.pub`.
   - Boot volume: можно 100 ГБ (бесплатно до 200 ГБ на аккаунт).
   - Если пишет *Out of capacity* (частая ситуация), запустите в Cloud Shell `deploy/oracle-launch.sh`: он пытается
     создать сервер раз в минуту с теми же настройками и скриптом первой загрузки `deploy/cloud-init.sh`.
4. Откройте порты в облачном файрволе: страница инстанса → Subnet → **Security List → Add Ingress Rules**:
   Source `0.0.0.0/0`, TCP, порты `80,443` (и UDP `443` для HTTP/3, необязательно).
5. Запишите **Public IP** сервера.

### Если сервер не создаётся (Out of capacity): попытки из GitHub Actions

1. Oracle: профиль (иконка справа вверху) → **My profile → API keys → Add API key → Generate API key pair**.
   Скачайте приватный ключ (.pem), нажмите **Add** и скопируйте показанный *Configuration file preview*.
2. GitHub → Settings → Secrets and variables → Actions, три секрета:
   `OCI_CONFIG` — текст preview целиком, `OCI_PRIVATE_KEY` — содержимое .pem, `MODERATOR_EMAIL` — ваш email.
3. Запуск: пуш в ветку `tools/oracle-launch` (или **Re-run all jobs** у последнего запуска workflow *oracle-launch*).
   Один запуск пытается ~5,5 часа; когда сервер создан, IP будет в Summary запуска.
   После этого API-ключ можно удалить в Oracle.

## 2. Подготовка сервера (один раз)

```
ssh -i ~/.ssh/rental ubuntu@<IP>
curl -fsSLO https://raw.githubusercontent.com/lexasobolev/rental-platform/release/deploy/setup-server.sh
bash setup-server.sh
exit
```

Снова зайдите по SSH и создайте файл настроек:

```
cd /opt/rental
curl -fsSLo .env https://raw.githubusercontent.com/lexasobolev/rental-platform/release/deploy/.env.example
nano .env
```

- `SITE_ADDRESS` — ваш домен или, пока его нет, `<IP>.sslip.io` (например `152.67.10.20.sslip.io`): HTTPS заработает и так.
- `POSTGRES_PASSWORD` — длинная случайная строка (`openssl rand -base64 32`).
- `MODERATOR_EMAIL` — ваш email; роль администратора выдаётся при старте API, поэтому после первой регистрации
  перезапустите API: `docker compose -f docker-compose.prod.yml restart api`.
- `ANTHROPIC_API_KEY` — по желанию, для ИИ-поиска.

## 3. Секреты в GitHub (один раз)

Repository → Settings → Secrets and variables → Actions → **New repository secret**:

| Секрет | Значение |
|---|---|
| `DEPLOY_HOST` | Public IP сервера |
| `DEPLOY_USER` | `ubuntu` |
| `DEPLOY_SSH_KEY` | содержимое приватного ключа `~/.ssh/rental` целиком |
| `DEPLOY_SITE` | то же, что `SITE_ADDRESS` |

## 4. Деплой

Каждый пуш в ветку `release` собирает образы на ARM-раннере GitHub, копирует их на сервер, перезапускает контейнеры
и проверяет `https://<SITE>/health`. Ход и ошибки — во вкладке **Actions**.

## Обслуживание

- Логи: `docker compose -f docker-compose.prod.yml logs -f api` (или `web`, `caddy`).
- Бэкап: каждую ночь в 03:30 в `/opt/rental/backups` (база + фото, 14 дней). Время от времени копируйте папку к себе:
  `scp -i ~/.ssh/rental -r ubuntu@<IP>:/opt/rental/backups .`
- Восстановление базы: `docker compose -f docker-compose.prod.yml exec -T postgres pg_restore -U rental -d rental --clean < backups/db-XXXX.dump`.
- Oracle может остановить «простаивающий» Always Free сервер (почти нулевая нагрузка CPU неделю). Сайт с посетителями
  под это не попадает; если случилось — запустите инстанс в консоли.
