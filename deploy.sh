#!/usr/bin/env bash
set -euo pipefail

# ── Config ──────────────────────────────────────────────────────────
REPO_URL="${1:-https://github.com/NicoleBenlot/inventoryweb.git}"
DB_USER="${DB_USER:-inventoryweb}"
DB_NAME="${DB_NAME:-inventorywebdb}"
DB_PASSWORD="${DB_PASSWORD:-}"
PORT="${PORT:-8084}"
BRANCH="main"
NEEDS_REBUILD=false
APP_DIR="/opt/inventoryweb"
SERVICE_USER="inventoryweb"

# ── Colors ──────────────────────────────────────────────────────────
RED='\033[0;31m'; GREEN='\033[0;32m'; YELLOW='\033[1;33m'; NC='\033[0m'
info()    { echo -e "${GREEN}[i]${NC} $1"; }
success() { echo -e "${GREEN}[✓]${NC} $1"; }
warn()    { echo -e "${YELLOW}[!]${NC} $1"; }
err()     { echo -e "${RED}[✗]${NC} $1" >&2; }

# ── Verify we're in the right repo ──────────────────────────────────
check_repo() {
  if ! git remote get-url origin 2>/dev/null | grep -qi "inventoryweb"; then
    err "Not the inventoryweb repo. Run deploy.sh from the inventoryweb directory."
    exit 1
  fi
}

# ── Step 0: Clone or pull repo ──────────────────────────────────────
if [ -f "Program.cs" ] && [ -f "inventoryweb.csproj" ]; then
  check_repo
  OLD_COMMIT=$(git rev-parse HEAD)
  git fetch origin "$BRANCH"
  NEW_COMMIT=$(git rev-parse "origin/$BRANCH")
  if [ "$OLD_COMMIT" = "$NEW_COMMIT" ]; then
    success "Already up to date ($(echo "$OLD_COMMIT" | head -c 7))."
  else
    info "Updating: $(echo "$OLD_COMMIT" | head -c 7) -> $(echo "$NEW_COMMIT" | head -c 7)"
    STASHED=false
    [ -n "$(git status --porcelain 2>/dev/null)" ] && git stash push -m "deploy.sh auto-stash" && STASHED=true
    git checkout -B "$BRANCH" "origin/$BRANCH"
    git pull
    [ "$STASHED" = true ] && git stash pop || true
    NEEDS_REBUILD=true
  fi
elif [ -d "inventoryweb" ] && [ -f "inventoryweb/Program.cs" ]; then
  cd inventoryweb
  check_repo
  OLD_COMMIT=$(git rev-parse HEAD)
  git fetch origin "$BRANCH"
  NEW_COMMIT=$(git rev-parse "origin/$BRANCH")
  if [ "$OLD_COMMIT" = "$NEW_COMMIT" ]; then
    success "Already up to date ($(echo "$OLD_COMMIT" | head -c 7))."
  else
    info "Updating: $(echo "$OLD_COMMIT" | head -c 7) -> $(echo "$NEW_COMMIT" | head -c 7)"
    STASHED=false
    [ -n "$(git status --porcelain 2>/dev/null)" ] && git stash push -m "deploy.sh auto-stash" && STASHED=true
    git checkout -B "$BRANCH" "origin/$BRANCH"
    git pull
    [ "$STASHED" = true ] && git stash pop || true
    NEEDS_REBUILD=true
  fi
else
  info "Cloning inventoryweb from $REPO_URL"
  git clone "$REPO_URL" inventoryweb
  cd inventoryweb
  git checkout -B "$BRANCH" "origin/$BRANCH"
  NEEDS_REBUILD=true
fi

# ── Detect Ubuntu version ──────────────────────────────────────────
info "Detecting Ubuntu version..."
UBUNTU_VERSION=$(lsb_release -rs 2>/dev/null || echo "unknown")
info "Ubuntu $UBUNTU_VERSION detected"

case "$UBUNTU_VERSION" in
  24.04|24.10|25.04|25.10|26.04)
    DOTNET_SOURCE="repo"
    ;;
  22.04)
    DOTNET_SOURCE="ppa"
    ;;
  *)
    err "Unsupported Ubuntu version: $UBUNTU_VERSION (requires 22.04 or 24.04+)"
    exit 1
    ;;
esac

# Ensure base tools are installed
sudo apt-get update
sudo apt-get install -y git lsb-release software-properties-common

# ── Step 1: Install .NET 8 SDK (LTS) ─────────────────────────────────
if ! command -v dotnet &>/dev/null || ! dotnet --list-sdks 2>/dev/null | grep -q "^8."; then
  info "Installing .NET 8 SDK (LTS)..."

  if [ "$DOTNET_SOURCE" = "ppa" ]; then
    sudo add-apt-repository -y ppa:dotnet/backports
  fi

  sudo apt-get install -y dotnet-sdk-8.0
  success ".NET 8 SDK installed ($(dotnet --version))"
else
  success ".NET 8 SDK already present ($(dotnet --version))"
fi

# ── Step 2: Verify MySQL connection ─────────────────────────────────
if [ -z "$DB_PASSWORD" ]; then
  read -s -p "Enter MySQL password for user '$DB_USER': " DB_PASSWORD
  echo
fi

if mysql -u "$DB_USER" -p"$DB_PASSWORD" "$DB_NAME" -e "SELECT 1" &>/dev/null; then
  success "MySQL connection OK ($DB_USER@$DB_NAME)"
else
  err "Cannot connect to MySQL as '$DB_USER' on database '$DB_NAME'."
  err "Create the user and database first, then re-run."
  exit 1
fi

BACKUP_FILE="/tmp/inventoryweb-backup-$(date +%Y%m%d-%H%M%S).sql"
if mysql -u "$DB_USER" -p"$DB_PASSWORD" -e "USE $DB_NAME" 2>/dev/null; then
  info "Backing up existing database to $BACKUP_FILE..."
  mysqldump -u "$DB_USER" -p"$DB_PASSWORD" "$DB_NAME" > "$BACKUP_FILE" && \
    success "Backup saved to $BACKUP_FILE" || \
    warn "Backup failed — continuing anyway"
fi

if [ -f "schema.sql" ]; then
  info "Running schema (schema.sql)..."
  mysql -u "$DB_USER" -p"$DB_PASSWORD" "$DB_NAME" < schema.sql
  success "Database schema applied"
fi

# ── Step 3: Prompt for email config ─────────────────────────────────
if [ -z "${EMAIL_FROM:-}" ]; then
  read -p "Gmail address for OTP emails [ctuinventory67@gmail.com]: " EMAIL_FROM
  EMAIL_FROM="${EMAIL_FROM:-ctuinventory67@gmail.com}"
fi
while [ -z "${EMAIL_PASSWORD:-}" ]; do
  read -s -p "Gmail app password (required for OTP emails): " EMAIL_PASSWORD
  echo
  if [ -z "$EMAIL_PASSWORD" ]; then
    err "Email password is required."
  fi
done

# ── Step 3b: System login password ── ADDED FOR AUTH ────────────────
while [ -z "${SYSTEM_PASSWORD:-}" ]; do
  read -s -p "System login password (what users type to log in): " SYSTEM_PASSWORD
  echo
  [ -z "$SYSTEM_PASSWORD" ] && err "System password is required."
done

# ── Step 4: Write appsettings.json with real config ──────────────────
info "Writing appsettings.json..."
cat > appsettings.json <<JSONEOF
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "DefaultConnection": "Server=127.0.0.1;Port=3306;Database=${DB_NAME};User=${DB_USER};Password=${DB_PASSWORD};SslMode=None;"
  },
  "Email": {
    "From": "${EMAIL_FROM}",
    "Password": "${EMAIL_PASSWORD}",
    "DisplayName": "Simplified Monitoring And Inventory Tracking (S.M.A.R.T.)"
  },
  "Auth": {
    "SystemPassword": "${SYSTEM_PASSWORD}",
    "RecoveryEmail": "${EMAIL_FROM}"
  },
  "Smtp": {
    "Host": "smtp.gmail.com",
    "Port": "587",
    "Username": "${EMAIL_FROM}",
    "Password": "${EMAIL_PASSWORD}"
  }
}
JSONEOF
chmod 640 appsettings.json
success "appsettings.json written"

# ── Step 4b: Test SMTP connectivity ────────────────────────────
info "Testing SMTP connection to Gmail..."
if timeout 5 bash -c 'echo | openssl s_client -connect smtp.gmail.com:587 -starttls smtp 2>/dev/null' | grep -q "220"; then
  success "SMTP connection to smtp.gmail.com:587 OK"
else
  warn "Could not reach smtp.gmail.com:587 — OTP emails will fail. Check internet/firewall."
fi

echo "[i] Publishing app locally..."
rm -rf ./publish
dotnet publish ./inventoryweb.csproj -c Release -o ./publish

echo "[i] Deploying published files to $APP_DIR..."
sudo rm -rf "$APP_DIR"
sudo mkdir -p "$APP_DIR"
sudo rsync -a --delete ./publish/ "$APP_DIR/"
sudo chown -R "$SERVICE_USER:$SERVICE_USER" "$APP_DIR"
sudo chmod -R u+rwX,g+rX,o+rX "$APP_DIR"

# ── Step 7: Create systemd service ──────────────────────────────────
SERVICE_FILE="/etc/systemd/system/inventoryweb.service"
info "Creating systemd service..."
sudo tee "$SERVICE_FILE" > /dev/null <<SERVICEEOF
[Unit]
Description=InventoryWeb ASP.NET Core App
After=network.target mysql.service
Requires=mysql.service

[Service]
WorkingDirectory=$APP_DIR
ExecStart=/usr/bin/dotnet $APP_DIR/inventoryweb.dll
Restart=on-failure
RestartSec=10
KillSignal=SIGINT
SyslogIdentifier=inventoryweb
Environment=ASPNETCORE_URLS=http://0.0.0.0:${PORT}
Environment=ASPNETCORE_ENVIRONMENT=Production
User=$SERVICE_USER
Group=$SERVICE_USER

[Install]
WantedBy=multi-user.target
SERVICEEOF
sudo systemctl daemon-reload
success "systemd service created"

# ── Step 8: Start / restart the service ─────────────────────────────
sudo systemctl enable inventoryweb
if [ "$NEEDS_REBUILD" = "true" ]; then
  info "Restarting service..."
  sudo systemctl restart inventoryweb
else
  info "Starting service..."
  sudo systemctl start inventoryweb
fi

sleep 3
if systemctl is-active --quiet inventoryweb; then
  success "Service is running"
else
  warn "Service may not have started. Check: sudo journalctl -u inventoryweb -n 30"
fi

# ── Step 9: Install and configure Nginx ────────────────────────────
if ! command -v nginx &>/dev/null; then
  info "Installing Nginx..."
  sudo apt-get install -y nginx
fi

info "Configuring Nginx reverse proxy..."
sudo tee /etc/nginx/sites-available/inventoryweb > /dev/null <<NGINXEOF
server {
    listen 80;
    server_name _;

    location / {
        proxy_pass http://127.0.0.1:${PORT};
        proxy_set_header Host \$host;
        proxy_set_header X-Real-IP \$remote_addr;
        proxy_set_header X-Forwarded-For \$proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto \$scheme;
    }
}
NGINXEOF
sudo ln -sf /etc/nginx/sites-available/inventoryweb /etc/nginx/sites-enabled/
sudo rm -f /etc/nginx/sites-enabled/default
sudo nginx -t && sudo systemctl reload nginx
success "Nginx configured on port 80"

# ── Step 10: Open firewall ──────────────────────────────────────────
if command -v ufw &>/dev/null; then
  # Remove old app port rule if it exists
  sudo ufw delete allow "$PORT/tcp" 2>/dev/null || true
  # Ensure SSH is allowed to prevent lockout
  if ufw status | grep -qi active && ! ufw status | grep -qi "22/tcp"; then
    sudo ufw allow ssh
    success "Firewall: allowed SSH (port 22)"
  fi
  # Allow Nginx public port
  if ufw status | grep -qi active && ! ufw status | grep -q "^80/tcp"; then
    sudo ufw allow 80/tcp
    success "Firewall: allowed port 80/tcp (Nginx)"
  fi
fi

# ── Step 11: Verify all tiers ───────────────────────────────────────
echo
info "Verifying frontend, backend, and database..."

NGINX_OK=false
APP_OK=false
BACKEND_OK=false
DB_OK=false

if curl -sf "http://localhost:80" > /dev/null 2>&1; then
  success "Nginx: proxying on port 80"
  NGINX_OK=true
else
  warn "Nginx not reachable — run 'sudo systemctl status nginx'"
fi

if curl -sf "http://localhost:$PORT" > /dev/null 2>&1; then
  success "App: serving on port $PORT"
  APP_OK=true
else
  warn "App not reachable — run 'sudo journalctl -u inventoryweb -n 30'"
fi

if curl -sf "http://localhost:$PORT/api/auth/sections" > /dev/null 2>&1; then
  success "API: responding (DB connected)"
  BACKEND_OK=true
else
  warn "API error — run 'sudo journalctl -u inventoryweb -n 30'"
fi

if mysqladmin ping -u "$DB_USER" -p"$DB_PASSWORD" --silent 2>/dev/null; then
  success "Database: connected and queryable"
  DB_OK=true
else
  warn "Database not reachable — run 'sudo systemctl status mysql'"
fi

PUBLIC_IP=$(curl -s ifconfig.me 2>/dev/null || true)
LOCAL_IP=$(hostname -I 2>/dev/null | awk '{print $1}' || echo "")
RUNNING_COMMIT=$(git rev-parse HEAD 2>/dev/null || echo "unknown")
echo
success "Running commit: $(echo "$RUNNING_COMMIT" | head -c 7)"
if [ "$NGINX_OK" = true ] && [ "$BACKEND_OK" = true ] && [ "$DB_OK" = true ]; then
  success "All systems OK."
  [ -n "$PUBLIC_IP" ] && success "Open http://$PUBLIC_IP in your browser."
  [ -n "$LOCAL_IP" ] && success "Or http://$LOCAL_IP (local network)."
else
  warn "Some checks failed. See messages above for debugging steps."
fi