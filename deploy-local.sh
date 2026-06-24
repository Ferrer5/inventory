#!/usr/bin/env bash
set -euo pipefail

# ── Config ──────────────────────────────────────────────────────────
REPO_URL="${1:-https://github.com/NicoleBenlot/inventoryweb.git}"
DB_USER="${DB_USER:-inventoryweb}"
DB_NAME="${DB_NAME:-inventorywebdb}"
DB_PASSWORD="${DB_PASSWORD:-}"
PORT="${PORT:-8085}"
BRANCH="unitupdate"
NEEDS_REBUILD=false
APP_DIR="/opt/inventoryweb-local"
SERVICE_NAME="inventoryweb-local"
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
    err "Not the inventoryweb repo. Run deploy-local.sh from the inventoryweb directory."
    exit 1
  fi
}

# ── Step 0: Clone or pull repo (local branch) ───────────────────────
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
    [ -n "$(git status --porcelain 2>/dev/null)" ] && git stash push -m "deploy-local.sh auto-stash" && STASHED=true
    git checkout -B "$BRANCH" "origin/$BRANCH"
    git pull origin "$BRANCH"
    [ "$STASHED" = true ] && git stash pop || true
    NEEDS_REBUILD=true
  fi
elif [ -d "inventoryweb-local" ] && [ -f "inventoryweb-local/Program.cs" ]; then
  cd inventoryweb-local
  check_repo
  OLD_COMMIT=$(git rev-parse HEAD)
  git fetch origin "$BRANCH"
  NEW_COMMIT=$(git rev-parse "origin/$BRANCH")
  if [ "$OLD_COMMIT" = "$NEW_COMMIT" ]; then
    success "Already up to date ($(echo "$OLD_COMMIT" | head -c 7))."
  else
    info "Updating: $(echo "$OLD_COMMIT" | head -c 7) -> $(echo "$NEW_COMMIT" | head -c 7)"
    STASHED=false
    [ -n "$(git status --porcelain 2>/dev/null)" ] && git stash push -m "deploy-local.sh auto-stash" && STASHED=true
    git checkout -B "$BRANCH" "origin/$BRANCH"
    git pull origin "$BRANCH"
    [ "$STASHED" = true ] && git stash pop || true
    NEEDS_REBUILD=true
  fi
else
  info "Cloning inventoryweb (branch: $BRANCH) from $REPO_URL"
  git clone "$REPO_URL" inventoryweb-local
  cd inventoryweb-local
  git checkout -B "$BRANCH" "origin/$BRANCH"
  NEEDS_REBUILD=true
fi

# ── Detect Ubuntu version ────────────────────────────────────────────
info "Detecting Ubuntu version..."
UBUNTU_VERSION=$(lsb_release -rs 2>/dev/null || echo "unknown")
info "Ubuntu $UBUNTU_VERSION detected"

case "$UBUNTU_VERSION" in
  24.04|24.10|25.04|25.10|26.04)
    DOTNET_SOURCE="repo" ;;
  22.04)
    DOTNET_SOURCE="ppa" ;;
  *)
    err "Unsupported Ubuntu version: $UBUNTU_VERSION (requires 22.04 or 24.04+)"
    exit 1 ;;
esac

sudo apt-get update -q
sudo apt-get install -y git lsb-release software-properties-common

# ── Step 1: Install .NET 8 SDK ───────────────────────────────────────
if ! command -v dotnet &>/dev/null || ! dotnet --list-sdks 2>/dev/null | grep -q "^8."; then
  info "Installing .NET 8 SDK (LTS)..."
  [ "$DOTNET_SOURCE" = "ppa" ] && sudo add-apt-repository -y ppa:dotnet/backports
  sudo apt-get install -y dotnet-sdk-8.0
  success ".NET 8 SDK installed ($(dotnet --version))"
else
  success ".NET 8 SDK already present ($(dotnet --version))"
fi

# ── Step 2: Verify MySQL connection (no schema changes) ──────────────
if [ -z "$DB_PASSWORD" ]; then
  read -s -p "Enter MySQL password for user '$DB_USER': " DB_PASSWORD
  echo
fi

if mysql -u "$DB_USER" -p"$DB_PASSWORD" "$DB_NAME" -e "SELECT 1" &>/dev/null; then
  success "MySQL connection OK ($DB_USER@$DB_NAME)"
else
  err "Cannot connect to MySQL as '$DB_USER' on database '$DB_NAME'."
  exit 1
fi

# ── Step 3: Email + system password config ───────────────────────────
if [ -z "${EMAIL_FROM:-}" ]; then
  read -p "Gmail address [ctuinventory67@gmail.com]: " EMAIL_FROM
  EMAIL_FROM="${EMAIL_FROM:-ctuinventory67@gmail.com}"
fi
while [ -z "${EMAIL_PASSWORD:-}" ]; do
  read -s -p "Gmail app password: " EMAIL_PASSWORD
  echo
  [ -z "$EMAIL_PASSWORD" ] && err "Email password is required."
done

# ── Step 3b: System login password ── ADDED FOR AUTH ─────────────────
while [ -z "${SYSTEM_PASSWORD:-}" ]; do
  read -s -p "System login password (what users type to log in): " SYSTEM_PASSWORD
  echo
  [ -z "$SYSTEM_PASSWORD" ] && err "System password is required."
done

# ── Step 4: Write appsettings.json ───────────────────────────────────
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
    "RecoveryEmail": "${EMAIL_FROM}",
    "PasswordVersion": "1"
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

# ── Step 5: Build & publish ──────────────────────────────────────────
info "Publishing app (branch: $BRANCH)..."
rm -rf ./publish
dotnet publish ./inventoryweb.csproj -c Release -o ./publish

info "Deploying to $APP_DIR..."
sudo rm -rf "$APP_DIR"
sudo mkdir -p "$APP_DIR"
sudo rsync -a --delete ./publish/ "$APP_DIR/"
sudo chown -R "$SERVICE_USER:$SERVICE_USER" "$APP_DIR"
sudo chmod -R u+rwX,g+rX,o+rX "$APP_DIR"

# ── Step 6: Systemd service ──────────────────────────────────────────
SERVICE_FILE="/etc/systemd/system/${SERVICE_NAME}.service"
info "Creating systemd service: $SERVICE_NAME..."
sudo tee "$SERVICE_FILE" > /dev/null <<SERVICEEOF
[Unit]
Description=InventoryWeb LOCAL BRANCH test
After=network.target mysql.service
Requires=mysql.service

[Service]
WorkingDirectory=$APP_DIR
ExecStart=/usr/bin/dotnet $APP_DIR/inventoryweb.dll
Restart=on-failure
RestartSec=10
KillSignal=SIGINT
SyslogIdentifier=$SERVICE_NAME
Environment=ASPNETCORE_URLS=http://0.0.0.0:${PORT}
Environment=ASPNETCORE_ENVIRONMENT=Production
User=$SERVICE_USER
Group=$SERVICE_USER

[Install]
WantedBy=multi-user.target
SERVICEEOF
sudo systemctl daemon-reload
sudo systemctl enable "$SERVICE_NAME"

if systemctl is-active --quiet "$SERVICE_NAME"; then
  info "Restarting service..."
  sudo systemctl restart "$SERVICE_NAME"
else
  info "Starting service..."
  sudo systemctl start "$SERVICE_NAME"
fi

sleep 3
if systemctl is-active --quiet "$SERVICE_NAME"; then
  success "Service '$SERVICE_NAME' is running on port $PORT"
else
  warn "Service may not have started. Check: sudo journalctl -u $SERVICE_NAME -n 30"
fi

# ── Step 7: Open firewall ────────────────────────────────────────────
if command -v ufw &>/dev/null && ufw status | grep -qi active; then
  sudo ufw allow "$PORT/tcp"
  success "Firewall: allowed port $PORT/tcp"
fi

# ── Done ─────────────────────────────────────────────────────────────
PUBLIC_IP=$(curl -s ifconfig.me 2>/dev/null || true)
LOCAL_IP=$(hostname -I 2>/dev/null | awk '{print $1}' || echo "")
echo
success "Local branch deployed! DB untouched."
success "Main (production) still running on port 8084 — untouched."
[ -n "$PUBLIC_IP" ] && success "Test at: http://$PUBLIC_IP:$PORT"
[ -n "$LOCAL_IP"  ] && success "Or:      http://$LOCAL_IP:$PORT (local network)"
echo
info "Logs:    sudo journalctl -u $SERVICE_NAME -n 50 -f"
info "Stop:    sudo systemctl stop $SERVICE_NAME"
info "Restart: sudo systemctl restart $SERVICE_NAME"