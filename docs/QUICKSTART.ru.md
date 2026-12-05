# Быстрый старт (для PO)

## Один раз
1. Установить .NET 10 SDK, Docker, Python 3, `gh`, Claude Code. Желательно: `pip install diff-cover`, gitleaks.
2. `git init`, первый коммит, создать репозиторий на GitHub и запушить `main`.
3. В `.github/CODEOWNERS` заменить `@YOUR_GITHUB_USERNAME` на свой логин.
4. GitHub → Settings → Branches → защита `main`: только через PR; обязательные проверки
   `build-test`, `migrations`, `secrets`, `pr-size`, `commit-trailers`; review от Code Owners.
5. `dotnet tool restore && ./scripts/gate.sh`. Каркас .NET не собирался при создании харнесса —
   если что-то красное, это и есть первая история **E1-1** для агентов.

## Каждая история
1. Написать `docs/backlog/<ID>.md` по шаблону `_template.md` (критерии приёмки — главное).
2. В Claude Code: `/story <ID> <slug>`.
3. Прочитать план архитектора → ответить «approve» или поправки (контрольная точка 1).
4. Ждать результат: `READY_FOR_PO` (открыт PR с таблицей баллов) или `ESCALATE` (с причиной и предложением).
5. Проверить на staging, смёржить PR, затем `/accept <ID> accept [свой балл 0–100]`.
   Свой балл ставьте хотя бы для каждой 5-й истории — это калибровка ревьюера.

## Раз в неделю
`/metrics` → смотреть первую приёмку, итерации, токены, топ причин падений.
Любое изменение харнесса записывать в `docs/agent-log/changes.md` вместе с метрикой, которую оно должно улучшить.

## Править сам харнесс
Агенты не могут менять рубрику, CI, скрипты и определения агентов (блокирует `guard.py`).
Чтобы править их через Claude Code самому: запустить сессию с `HARNESS_ADMIN=1 claude`.

## Что где
| Что | Где |
| --- | --- |
| Правила для агентов | `CLAUDE.md`, `src/Modules/*/CLAUDE.md` |
| Агенты | `.claude/agents/` |
| Команды | `.claude/commands/` |
| Права и хуки | `.claude/settings.json`, `scripts/hooks/` |
| Рубрика | `docs/quality-rubric.md`, `.json` |
| Журнал и метрики | `docs/agent-log/`, `.agent-log/` (локально) |
| Цены моделей для расчёта стоимости | `scripts/pricing.json` (заполнить) |
