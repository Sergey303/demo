# Изолированные запросы, раунд 3

Снимок: `input/`. Манифест SHA-256 файлов: [SHA256SUMS](SHA256SUMS). SHA-256 самого манифеста: `560a0561e15271447d69c6f858220d9b9b05600cd7809f420cbe2ccd5a8f7dc9`.

Команда подготовки из PharmacyReserve: `cp -R architecture contracts models requirements evidence/independent/v3/input/`. Из копии RTM удалён раздел с runtime-ссылками. Команда проверки из PharmacyReserve: `(cd evidence/independent/v3/input && sha256sum -c ../SHA256SUMS)`.

Выполнение через `collaboration.spawn_agent` с `fork_turns=none`, без общей истории и без обращения к внешнему Codex CLI. Версия отдельного CLI неприменима. Выводы двух AI-контекстов сохранены как получены; это два самостоятельных прочтения спецификации.

- `developer_spec` получил только путь к input, указание вывести проект реализации, приоритет неоднозначностей stock/state/authorization/HTTP и acceptance oracles. Единственная цель записи — [developer.md](developer.md).
- `qa_spec` получил только путь к input, указание вывести критерии PR01–PR12 и оценить неоднозначности. Единственная цель записи — [qa.md](qa.md).

Оба запроса запрещали чтение исходников реализации, тестов, других раундов и взаимных выводов. Отдельная проверка реализации запрошена после получения обоих ответов.
