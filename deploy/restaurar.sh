#!/usr/bin/env bash
# Volta o banco ao estado de um backup. Tudo o que foi registrado depois dele se perde, então antes faz
# um backup do estado atual (fica em backups/, com "manual" no nome) e pede confirmação.
#
#   ./restaurar.sh backups/don_paleteros-2027-03-14.dump
set -euo pipefail
cd "$(dirname "$0")"

arquivo="${1:?Uso: ./restaurar.sh <arquivo .dump>}"
if [[ ! -f "$arquivo" ]]; then
  echo "Não achei o arquivo $arquivo." >&2
  exit 1
fi

echo "O banco vai voltar ao estado de $arquivo. O que foi registrado depois disso se perde."
read -r -p "Para confirmar, digite RESTAURAR: " resposta
if [[ "$resposta" != "RESTAURAR" ]]; then
  echo "Nada foi feito."
  exit 1
fi

echo "Backup do estado atual, por segurança:"
docker compose run --rm -T backup agora

# A API parada: ninguém grava no meio da restauração.
docker compose stop api

# Uma transação só: se algo falhar, o banco fica como estava.
docker compose exec -T postgres sh -c \
  'pg_restore --clean --if-exists --no-owner --single-transaction -U "$POSTGRES_USER" -d "$POSTGRES_DB"' < "$arquivo"

docker compose start api
echo "Banco restaurado e API de volta no ar."
