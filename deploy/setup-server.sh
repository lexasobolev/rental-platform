#!/usr/bin/env bash
# One-time setup of a fresh Ubuntu 24.04 server (Oracle Cloud Ampere A1 or any VPS). Run as the default user:
#   bash setup-server.sh
set -euo pipefail

echo "== Docker"
if ! command -v docker >/dev/null; then
  curl -fsSL https://get.docker.com | sudo sh
fi
sudo usermod -aG docker "$USER"

echo "== Firewall: Oracle's Ubuntu images reject everything but SSH in iptables; open HTTP and HTTPS"
for port in 80 443; do
  sudo iptables -C INPUT -p tcp --dport "$port" -j ACCEPT 2>/dev/null || sudo iptables -I INPUT 5 -p tcp --dport "$port" -j ACCEPT
done
sudo iptables -C INPUT -p udp --dport 443 -j ACCEPT 2>/dev/null || sudo iptables -I INPUT 5 -p udp --dport 443 -j ACCEPT
if command -v netfilter-persistent >/dev/null; then sudo netfilter-persistent save; fi

echo "== Automatic security updates"
sudo apt-get update -y
sudo apt-get install -y unattended-upgrades
sudo dpkg-reconfigure -f noninteractive unattended-upgrades

echo "== App folder"
sudo mkdir -p /opt/rental/backups
sudo chown -R "$USER":"$USER" /opt/rental

echo "== Daily backup at 03:30"
( crontab -l 2>/dev/null | grep -v rental-backup; echo "30 3 * * * /opt/rental/backup.sh >> /opt/rental/backups/backup.log 2>&1 # rental-backup" ) | crontab -

echo "Done. Log out and back in (docker group), then create /opt/rental/.env from .env.example."
