#!/usr/bin/env bash
# Troca a versão em produção. Roda NO SERVIDOR, chamado pelo publicar.sh (que antes manda a imagem):
#
#   /srv/don-paleteros/trocar-versao.sh <versão>
#
# Também serve à mão, para voltar a uma versão anterior que ainda esteja no disco:
#   docker images don-paleteros            (as versões guardadas)
#   ./trocar-versao.sh <versão anterior>
set -euo pipefail
cd "$(dirname "$0")"

versao="${1:?Uso: trocar-versao.sh <versão>}"
echo "== No servidor: trocando para a versão $versao"

if ! docker image inspect "don-paleteros:$versao" >/dev/null 2>&1; then
  echo "ERRO: a imagem don-paleteros:$versao não está neste servidor." >&2
  exit 1
fi

# Um backup antes, se o banco já estiver no ar: a versão nova pode trazer migrations.
if docker compose ps --status running --services 2>/dev/null | grep -qx postgres; then
  docker compose run --rm -T backup agora
fi

docker tag "don-paleteros:$versao" don-paleteros:atual
esperada=$(docker image inspect --format '{{.Id}}' "don-paleteros:$versao")
imagem_da_api() { docker inspect --format '{{.Image}}' "$(docker compose ps -q api)"; }

# O "up" sobe o que faltar (na primeira vez, tudo) e costuma já trocar a API. Se o compose achar que nada mudou
# (só a tag "atual" mudou) e mantiver o container antigo, recria as migrations e a API; o --no-deps deixa o
# Postgres e o Caddy como estão.
docker compose up -d --no-build
if [[ "$(imagem_da_api)" != "$esperada" ]]; then
  docker compose up -d --no-build --no-deps --force-recreate migracoes api
fi
if [[ "$(imagem_da_api)" != "$esperada" ]]; then
  echo "ERRO: a API não está rodando a versão $versao. Veja: docker compose ps" >&2
  exit 1
fi

# Espera a API ficar saudável: antes disso o Caddy responde 502.
for _ in $(seq 1 60); do
  [[ "$(docker inspect --format '{{.State.Health.Status}}' "$(docker compose ps -q api)")" == healthy ]] && break
  sleep 2
done
if [[ "$(docker inspect --format '{{.State.Health.Status}}' "$(docker compose ps -q api)")" != healthy ]]; then
  echo "ERRO: a API da versão $versao não ficou saudável em 2 minutos. Veja: docker compose logs api" >&2
  exit 1
fi
echo "API rodando a versão $versao."

# A senha do primeiro admin só serve enquanto o banco não tem ninguém. Com um usuário lá, sai do .env.
if grep -qE '^ADMIN_SENHA=.+' .env; then
  usuarios=$(docker compose exec -T postgres psql -U don_paleteros -d don_paleteros -tAc 'select count(*) from usuarios')
  if [[ "$usuarios" -gt 0 ]]; then
    sed -i 's/^ADMIN_SENHA=.*/ADMIN_SENHA=/' .env
    echo "O admin já existe; a senha provisória saiu do .env."
  else
    echo "ATENÇÃO: nenhum usuário no banco. Veja: docker compose logs api" >&2
  fi
fi

# Guarda as 5 versões mais recentes, para poder voltar; as outras saem do disco.
docker images don-paleteros --format '{{.Tag}} {{.CreatedAt}}' \
  | grep -vE "^(atual|$versao) " | sort -k2 -r | tail -n +5 | cut -d' ' -f1 \
  | xargs -r -I{} docker rmi "don-paleteros:{}" >/dev/null
docker compose ps --format '{{.Service}}: {{.Status}}'
