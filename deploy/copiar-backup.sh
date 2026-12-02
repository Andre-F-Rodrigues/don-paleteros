#!/usr/bin/env bash
# Copia os backups do servidor para a Storage Box da Hetzner (outro prédio, outra cidade): se o servidor
# for perdido, os dados não vão junto. Roda todo dia pelo timer do systemd, depois do backup das 3h.
#
#   ./copiar-backup.sh             copia agora
#   sudo ./copiar-backup.sh --instalar   instala o timer diário (5h15)
#
# Na caixa nada é apagado: um backup apagado aqui, por erro ou por invasão, continua lá.
set -euo pipefail
cd "$(dirname "$0")"
pasta=$(pwd)

if [[ "${1:-}" == "--instalar" ]]; then
  dono=$(stat -c %U "$pasta")
  cat > /etc/systemd/system/don-paleteros-copia.service <<EOF
[Unit]
Description=Copia os backups do Don Paleteros para a Storage Box

[Service]
Type=oneshot
User=$dono
ExecStart=$pasta/copiar-backup.sh
EOF
  cat > /etc/systemd/system/don-paleteros-copia.timer <<'EOF'
[Unit]
Description=Copia diária dos backups do Don Paleteros

[Timer]
OnCalendar=*-*-* 05:15
Persistent=true

[Install]
WantedBy=timers.target
EOF
  systemctl daemon-reload
  systemctl enable --now don-paleteros-copia.timer
  echo "Timer instalado. Próxima cópia:"
  systemctl list-timers don-paleteros-copia.timer --no-pager
  exit 0
fi

caixa=$(grep -E '^STORAGE_BOX=' .env | cut -d= -f2- || true)
if [[ -z "$caixa" ]]; then
  echo "STORAGE_BOX vazio no .env: nenhuma cópia feita." >&2
  exit 1
fi

# A Storage Box fala SSH na porta 23. A chave é só desta cópia (ver README).
rsync -a --ignore-existing \
  -e "ssh -p 23 -i $HOME/.ssh/storage_box -o BatchMode=yes" \
  backups/ "$caixa:don-paleteros/"
echo "$(date '+%F %T') backups copiados para a Storage Box."
