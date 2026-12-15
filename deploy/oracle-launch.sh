#!/usr/bin/env bash
# Keeps trying to create the free Ampere A1 server until Oracle has capacity ("Out of capacity" is common).
# Run in Oracle Cloud Shell (OCI CLI is preconfigured there):
#   curl -fsSLO https://raw.githubusercontent.com/lexasobolev/rental-platform/release/deploy/oracle-launch.sh
#   MODERATOR_EMAIL=you@example.com SSH_PUBLIC_KEY="ssh-ed25519 AAAA..." nohup bash oracle-launch.sh > launch.log 2>&1 &
# Expects the VCN from the console wizard ("public subnet-<vcn>") with ports 80/443 open (docs/deploy-oracle.md).
set -uo pipefail
: "${MODERATOR_EMAIL:?}" "${SSH_PUBLIC_KEY:?}"
NAME=${NAME:-rental}
OCPUS=${OCPUS:-2}
MEMORY_GB=${MEMORY_GB:-12}
SUBNET_NAME=${SUBNET_NAME:-public subnet-rental-vcn}
INTERVAL=${INTERVAL:-60}
TENANCY=${OCI_TENANCY:?run this in Oracle Cloud Shell}

AD=$(oci iam availability-domain list -c "$TENANCY" --query 'data[0].name' --raw-output)
SUBNET=$(oci network subnet list -c "$TENANCY" --all --query "data[?\"display-name\"=='$SUBNET_NAME'].id | [0]" --raw-output)
IMAGE=$(oci compute image list -c "$TENANCY" --operating-system "Canonical Ubuntu" --operating-system-version "24.04" \
  --shape VM.Standard.A1.Flex --sort-by TIMECREATED --sort-order DESC --all \
  --query "data[?!contains(\"display-name\", 'Minimal')].id | [0]" --raw-output)
echo "AD=$AD SUBNET=$SUBNET IMAGE=$IMAGE"
[ -n "$SUBNET" ] && [ "$SUBNET" != null ] && [ -n "$IMAGE" ] && [ "$IMAGE" != null ] || { echo "subnet or image not found"; exit 1; }

curl -fsSL https://raw.githubusercontent.com/lexasobolev/rental-platform/release/deploy/cloud-init.sh \
  | sed "s|__MODERATOR_EMAIL__|$MODERATOR_EMAIL|" > cloud-init.sh
echo "$SSH_PUBLIC_KEY" > ssh-key.pub

attempt=0
while true; do
  attempt=$((attempt + 1))
  existing=$(oci compute instance list -c "$TENANCY" --display-name "$NAME" --query "data[?\"lifecycle-state\"!='TERMINATED'].id | [0]" --raw-output 2>/dev/null)
  if [ -n "$existing" ] && [ "$existing" != null ]; then echo "$(date -u +%FT%TZ) instance exists: $existing"; break; fi
  out=$(oci compute instance launch -c "$TENANCY" --availability-domain "$AD" --display-name "$NAME" \
    --shape VM.Standard.A1.Flex --shape-config "{\"ocpus\": $OCPUS, \"memoryInGBs\": $MEMORY_GB}" \
    --image-id "$IMAGE" --subnet-id "$SUBNET" --assign-public-ip true \
    --ssh-authorized-keys-file ssh-key.pub --user-data-file cloud-init.sh 2>&1)
  if echo "$out" | grep -q '"lifecycle-state"'; then echo "$(date -u +%FT%TZ) attempt $attempt: CREATED"; break; fi
  echo "$(date -u +%FT%TZ) attempt $attempt: $(echo "$out" | grep -o '"message": "[^"]*' | head -1 | cut -c13-90)"
  sleep "$INTERVAL"
done
