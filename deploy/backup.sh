#!/usr/bin/env bash
# Nightly backup (cron, see setup-server.sh): database dump + uploaded photos, kept for 14 days in /opt/rental/backups.
# Copy that folder off the server now and then (or sync it to Object Storage): a backup on the same disk is not enough.
set -euo pipefail
cd /opt/rental
stamp=$(date +%Y%m%d-%H%M)
docker compose -f docker-compose.prod.yml exec -T postgres pg_dump -U rental -d rental --format=custom > "backups/db-$stamp.dump"
docker run --rm -v rental_appdata:/data:ro -v /opt/rental/backups:/backup alpine tar czf "/backup/files-$stamp.tar.gz" -C /data .
find backups -name 'db-*.dump' -mtime +14 -delete
find backups -name 'files-*.tar.gz' -mtime +14 -delete
echo "$(date -Is) backup ok: $stamp"
