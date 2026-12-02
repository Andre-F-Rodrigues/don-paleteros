#!/usr/bin/env bash
# Cria o .env no servidor, uma vez só, com as senhas geradas ali mesmo: elas nunca passam pelo chat nem
# pelo PC de quem publica. Mostra a senha provisória do primeiro admin uma única vez.
#
#   ./criar-env.sh app.example.com email-da-empresa@exemplo.es
set -euo pipefail
cd "$(dirname "$0")"

dominio="${1:?Uso: ./criar-env.sh <domínio> <email do primeiro admin>}"
email="${2:?Uso: ./criar-env.sh <domínio> <email do primeiro admin>}"

if [[ -e .env ]]; then
  echo "O .env já existe. Nada foi mudado." >&2
  exit 1
fi

# Só letras e números: a senha do banco vai dentro da connection string.
senha_do_banco=$(openssl rand -hex 32)

# No formato da senha provisória da API (xxxx-xxxx-xxxx), sem letras que se confundem (l, o, 0, 1).
letras=$(openssl rand -base64 96 | tr -dc 'abcdefghjkmnpqrstuvwxyz23456789' | cut -c1-12)
senha_do_admin="${letras:0:4}-${letras:4:4}-${letras:8:4}"

umask 077
cat > .env <<EOF
DOMINIO=$dominio
POSTGRES_PASSWORD=$senha_do_banco

# Usada só na primeira subida, para criar o admin; o publicar.sh apaga depois que ele existe.
ADMIN_EMAIL=$email
ADMIN_SENHA=$senha_do_admin

# Cópia dos backups fora do servidor (Storage Box da Hetzner), usada pelo copiar-backup.sh.
# Ex.: STORAGE_BOX=u123456@u123456.your-storagebox.de
STORAGE_BOX=
EOF

echo ".env criado (só o dono lê)."
echo
echo "Senha provisória do primeiro admin ($email):"
echo
echo "    $senha_do_admin"
echo
echo "Ela não aparece de novo. Entregue em pessoa ou por chamada, e peça para trocar no primeiro login"
echo "(Contraseña, no menu de cima)."
