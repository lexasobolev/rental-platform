#!/bin/bash
# First-boot setup of the server: cloud-init user data (deploy/oracle-launch.sh) or run over SSH by deploy.yml.
# SETUP_USER is the account that deploys (default ubuntu; root on Contabo).
# __MODERATOR_EMAIL__ is replaced by oracle-launch.sh.
exec > /var/log/rental-setup.log 2>&1
set -x
REPO=https://raw.githubusercontent.com/lexasobolev/rental-platform/release/deploy
curl -fsSLo /tmp/setup-server.sh $REPO/setup-server.sh
for i in 1 2 3; do
  while fuser /var/lib/dpkg/lock-frontend /var/lib/apt/lists/lock >/dev/null 2>&1; do sleep 10; done
  sudo -u "${SETUP_USER:-ubuntu}" -H bash /tmp/setup-server.sh && break
  sleep 30
done
cd /opt/rental
if [ ! -f .env ]; then
  curl -fsSLo .env $REPO/.env.example
  IP=$(curl -fsS https://api.ipify.org)
  sed -i "s|^SITE_ADDRESS=.*|SITE_ADDRESS=$IP.sslip.io|; s|^POSTGRES_PASSWORD=.*|POSTGRES_PASSWORD=$(openssl rand -hex 24)|; s|^MODERATOR_EMAIL=.*|MODERATOR_EMAIL=__MODERATOR_EMAIL__|" .env
  chown "${SETUP_USER:-ubuntu}": .env
  chmod 600 .env
fi
echo RENTAL-SETUP-DONE
