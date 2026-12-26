#!/bin/sh
set -e

# Mise à jour du cache des bibliothèques partagées (Très important !)
ldconfig

# Création de l'utilisateur système avec son dossier /home/birdnet et accès audio
if ! id -u birdnet >/dev/null 2>&1; then
  useradd -r -m -d /home/birdnet -s /bin/false -G audio birdnet
fi

# Création des dossiers AVANT de changer les droits
mkdir -p /home/birdnet/.config/birdnet-go
mkdir -p /var/lib/birdnet-go
mkdir -p /etc/birdnet-go

# Attribution des droits
chown -R birdnet:birdnet /home/birdnet /var/lib/birdnet-go /etc/birdnet-go

# Création du service systemd
cat <<EOF >/etc/systemd/system/birdnet-go.service
[Unit]
Description=BirdNET-Go Service
After=network.target sound.target

[Service]
Type=simple
User=birdnet
Group=birdnet
SupplementaryGroups=audio
WorkingDirectory=/var/lib/birdnet-go
ExecStart=/usr/local/bin/birdnet-go realtime
Restart=on-failure
RestartSec=10

[Install]
WantedBy=multi-user.target
EOF

# Activation et démarrage immédiat du service si systemd est actif
if [ -d /run/systemd/system ]; then
  systemctl daemon-reload
  systemctl enable --now birdnet-go
fi
