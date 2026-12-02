#!/bin/sh
# Roda no container "backup" (a mesma imagem do Postgres, para o pg_dump bater com o servidor).
#
#   sem argumento: fica no ar e faz um backup por dia, depois das 3h de Madrid. Se o servidor estava
#                  desligado às 3h, faz assim que voltar. Apaga os de mais de DIAS_GUARDADOS dias.
#   agora:         um backup na hora (antes de uma restauração, de uma atualização) e sai.
set -eu

PASTA=/backups
DIAS="${DIAS_GUARDADOS:-30}"

# Madrid sem depender do pacote de fusos: CET no inverno, CEST do último domingo de março ao de outubro.
export TZ="CET-1CEST,M3.5.0,M10.5.0/3"

# Formato "custom" do pg_dump: comprimido, e o pg_restore escolhe o que restaurar.
# Escreve num arquivo temporário e renomeia: um backup pela metade nunca parece completo.
fazer_backup() {
  destino="$PASTA/$1.dump"
  pg_dump --format=custom --file="$destino.parcial"
  chmod 600 "$destino.parcial"
  # Do dono da pasta (no servidor, o usuário do app), e não do root do container: a cópia para a Storage Box
  # e o restaurar.sh rodam com esse usuário.
  chown "$(stat -c %u:%g "$PASTA")" "$destino.parcial"
  mv "$destino.parcial" "$destino"
  echo "$(date '+%F %T') backup feito: $destino ($(du -h "$destino" | cut -f1))"
}

if [ "${1:-}" = "agora" ]; then
  fazer_backup "don_paleteros-$(date +%F-%H%M%S)-manual"
  exit 0
fi

echo "Backup diário depois das 3h (hora de Madrid), guardado por $DIAS dias em $PASTA."
while true; do
  hoje="don_paleteros-$(date +%F)"
  if [ "$(date +%H)" -ge 3 ] && [ ! -f "$PASTA/$hoje.dump" ]; then
    # Uma falha (o banco reiniciando, por exemplo) não derruba o laço: tenta de novo em 15 minutos.
    if fazer_backup "$hoje"; then
      find "$PASTA" -name 'don_paleteros-*.dump' -mtime "+$DIAS" -print -delete
    else
      echo "$(date '+%F %T') o backup falhou; nova tentativa em 15 minutos." >&2
      rm -f "$PASTA/$hoje.dump.parcial"
    fi
  fi
  sleep 900
done
