#!/usr/bin/env bash
# A pasta e a versão são do PC de quem publica e vão prontas para o servidor (expandem aqui, de propósito).
# shellcheck disable=SC2029
#
# Publica a versão do commit atual no servidor. Roda no PC de quem publica (Git Bash serve):
#
#   deploy/publicar.sh donpaleteros@<ip>
#
# Monta a imagem aqui e manda por SSH: o servidor não precisa do código, do SDK nem de acesso ao
# repositório. Antes de trocar a versão, faz um backup do banco; as migrations rodam antes da API nova.
#
# Voltar para a versão anterior (no servidor):
#   /srv/don-paleteros/trocar-versao.sh <commit anterior>
set -euo pipefail
cd "$(dirname "$0")/.."

destino="${1:?Uso: deploy/publicar.sh <usuario@servidor>}"
pasta=/srv/don-paleteros

# Só o que está commitado: a versão publicada tem que existir no histórico.
if [[ -n "$(git status --porcelain)" ]]; then
  echo "Há mudanças não commitadas. Commit antes de publicar." >&2
  exit 1
fi
versao=$(git rev-parse --short HEAD)

# A configuração vai primeiro: na primeira vez, é ela que leva o criar-env.sh para o servidor.
echo "== Enviando a configuração"
scp -q deploy/docker-compose.yml deploy/Caddyfile deploy/backup.sh deploy/restaurar.sh \
  deploy/criar-env.sh deploy/copiar-backup.sh deploy/trocar-versao.sh "$destino:$pasta/"
ssh "$destino" "chmod +x $pasta/*.sh"

if ! ssh "$destino" "test -f $pasta/.env"; then
  echo >&2
  echo "Falta o .env no servidor. Crie uma vez (as senhas são geradas lá) e rode o publicar.sh de novo:" >&2
  echo "  ssh $destino $pasta/criar-env.sh <domínio> <email do primeiro admin>" >&2
  exit 1
fi

echo "== Imagem da versão $versao"
docker build -t "don-paleteros:$versao" .

echo "== Enviando a imagem"
docker save "don-paleteros:$versao" | gzip | ssh "$destino" 'gunzip | docker load'

echo "== Trocando a versão no servidor"
# Um arquivo que já está lá (foi com a configuração), chamado pelo nome. Antes ia como texto pela entrada do
# ssh, e no Git Bash de um PC chegou vazio: o servidor não trocou nada e o script seguiu como se tivesse trocado.
ssh "$destino" "$pasta/trocar-versao.sh $versao"

dominio=$(ssh "$destino" "grep -E '^DOMINIO=' $pasta/.env | cut -d= -f2-")
echo "== Conferindo https://$dominio/health"
# A API já estava saudável no servidor; as tentativas cobrem o Caddy pegar o container novo.
curl -fsS --retry 5 --retry-delay 3 --retry-all-errors "https://$dominio/health" && echo " no ar: versão $versao"
