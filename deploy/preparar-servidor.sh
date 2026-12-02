#!/usr/bin/env bash
# Prepara um Ubuntu 24.04 recém-criado na Hetzner. Roda uma vez, como root, logo depois de criar o servidor:
#
#   ssh root@<ip> 'bash -s' < deploy/preparar-servidor.sh
#
# Depois dele: login só por chave, com o usuário "donpaleteros" (o root não entra mais por SSH), Docker
# oficial instalado, atualizações de segurança automáticas e a pasta /srv/don-paleteros pronta.
# Rodar de novo não estraga nada.
set -euo pipefail

USUARIO=donpaleteros
PASTA=/srv/don-paleteros

if [[ $EUID -ne 0 ]]; then
  echo "Rode como root." >&2
  exit 1
fi

# Sem a chave do root não há como entrar no usuário novo: pararia aqui antes de trancar o SSH.
if [[ ! -s /root/.ssh/authorized_keys ]]; then
  echo "O root não tem chave SSH (/root/.ssh/authorized_keys). Crie o servidor com a chave na Hetzner." >&2
  exit 1
fi

export DEBIAN_FRONTEND=noninteractive
echo "== Atualizando o sistema"
apt-get update -q
apt-get upgrade -y -q
apt-get install -y -q ca-certificates curl unattended-upgrades

echo "== Swap de 2 GB: reserva para os picos (migrations, PDF, backup) num servidor de 1 GB"
if ! swapon --show=NAME --noheadings | grep -qx /swapfile; then
  [[ -f /swapfile ]] || { fallocate -l 2G /swapfile; chmod 600 /swapfile; mkswap /swapfile; }
  swapon /swapfile
fi
grep -q "^/swapfile " /etc/fstab || echo "/swapfile none swap sw 0 0" >> /etc/fstab
# Só usa o swap quando a memória acabar de verdade: o disco é muito mais lento.
echo "vm.swappiness=10" > /etc/sysctl.d/90-don-paleteros.conf
sysctl -q -p /etc/sysctl.d/90-don-paleteros.conf

echo "== Fuso de Madrid (logs e backups na hora local)"
timedatectl set-timezone Europe/Madrid

echo "== Usuário $USUARIO, com a mesma chave do root"
if ! id "$USUARIO" >/dev/null 2>&1; then
  adduser --disabled-password --gecos "" "$USUARIO"
fi
install -d -m 700 -o "$USUARIO" -g "$USUARIO" "/home/$USUARIO/.ssh"
install -m 600 -o "$USUARIO" -g "$USUARIO" /root/.ssh/authorized_keys "/home/$USUARIO/.ssh/authorized_keys"
# Sem senha para o sudo: o usuário não tem senha nenhuma, e só entra por chave.
echo "$USUARIO ALL=(ALL) NOPASSWD:ALL" > "/etc/sudoers.d/90-$USUARIO"
chmod 440 "/etc/sudoers.d/90-$USUARIO"
visudo -cf "/etc/sudoers.d/90-$USUARIO"

echo "== Docker (repositório oficial)"
if ! command -v docker >/dev/null 2>&1; then
  install -d -m 755 /etc/apt/keyrings
  curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
  chmod a+r /etc/apt/keyrings/docker.asc
  # shellcheck disable=SC1091
  . /etc/os-release
  echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.asc] https://download.docker.com/linux/ubuntu $VERSION_CODENAME stable" \
    > /etc/apt/sources.list.d/docker.list
  apt-get update -q
  apt-get install -y -q docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
fi
usermod -aG docker "$USUARIO"

# Os logs dos containers não enchem o disco: 3 arquivos de 10 MB por container.
cat > /etc/docker/daemon.json <<'EOF'
{ "log-driver": "json-file", "log-opts": { "max-size": "10m", "max-file": "3" } }
EOF
systemctl restart docker

echo "== Atualizações de segurança automáticas, com reinício às 4h30 se precisar"
cat > /etc/apt/apt.conf.d/52don-paleteros <<'EOF'
Unattended-Upgrade::Automatic-Reboot "true";
Unattended-Upgrade::Automatic-Reboot-Time "04:30";
EOF
cat > /etc/apt/apt.conf.d/20auto-upgrades <<'EOF'
APT::Periodic::Update-Package-Lists "1";
APT::Periodic::Unattended-Upgrade "1";
EOF

echo "== Pasta do app"
install -d -m 750 -o "$USUARIO" -g "$USUARIO" "$PASTA" "$PASTA/backups"

echo "== SSH só por chave, sem root"
cat > /etc/ssh/sshd_config.d/10-don-paleteros.conf <<'EOF'
PermitRootLogin no
PasswordAuthentication no
KbdInteractiveAuthentication no
EOF
sshd -t
systemctl reload ssh

echo
echo "Pronto. Daqui para a frente: ssh $USUARIO@<ip>"
