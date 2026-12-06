#!/usr/bin/env bash
# Собирает описание GitHub Release из секции Changelog.md с нужным тегом.
#
# Использование:
#   release_notes.sh <тег>            — только проверить, что секция есть;
#   release_notes.sh <тег> <файл>     — записать описание в файл.
#
# Секция тега начинается строкой "## [<тег>]" и заканчивается следующим
# заголовком "## [". Технические подробности в Changelog.md не пишутся:
# только изменения, заметные игроку.

set -eo pipefail

readonly changelog="Changelog.md"

tag="${1:?не передан тег релиза}"
output="${2:-}"

if [ ! -f "${changelog}" ]; then
  echo "Файл ${changelog} не найден." >&2
  exit 1
fi

section=$(awk -v tag="${tag}" '
  index($0, "## [" tag "]") == 1 { found = 1; next }
  found && index($0, "## [") == 1 { exit }
  found { print }
' "${changelog}")

# Пустая секция — ошибка: релиз без описания выпускать нельзя.
if [ -z "$(printf '%s' "${section}" | tr -d '[:space:]')" ]; then
  echo "В ${changelog} нет секции «## [${tag}]»." >&2
  echo "Добавьте описание релиза перед пушем тега." >&2
  exit 1
fi

if [ -z "${output}" ]; then
  echo "Секция «## [${tag}]» найдена."
  exit 0
fi

# Предыдущий тег нужен только для ссылки на полный список изменений.
previous=$(git describe --tags --abbrev=0 "${tag}^" 2>/dev/null || true)

{
  printf '%s\n' "${section}"
  if [ -n "${previous}" ] && [ -n "${GITHUB_REPOSITORY:-}" ]; then
    echo
    echo "**Полный список изменений:** ${GITHUB_SERVER_URL:-https://github.com}/${GITHUB_REPOSITORY}/compare/${previous}...${tag}"
  fi
} > "${output}"
