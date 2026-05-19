#!/usr/bin/env bash
set -euo pipefail

# ── Config ──────────────────────────────────────────────────────────
REPO_URL="${1:-https://github.com/NicoleBenlot/inventoryweb.git}"
DB_PASSWORD="${DB_PASSWORD:-}"
PORT="${PORT:-5239}"
BRANCH="main"
NEEDS_REBUILD=false

# ── Colors ──────────────────────────────────────────────────────────
RED='\033[0;31m'; GREEN='\033[0;32m'; YELLOW='\033[1;33m'; NC='\033[0m'
info()  { echo -e "${GREEN}[✓]${NC} $1"; }
warn()  { echo -e "${YELLOW}[!]${NC} $1"; }
err()   { echo -e "${RED}[✗]${NC} $1" >&2; }

# ── Docker helper (falls back to sudo if user not in docker group) ──
try_docker() {
  if docker info &>/dev/null 2>&1; then
    "$@"
  else
    warn "Docker needs sudo (re-login to fix group)"
    sudo "$@"
  fi
}

# ── Step 0: Clone or pull repo ──────────────────────────────────────
if [ -f "Dockerfile" ] && [ -f "docker-compose.yml" ]; then
  OLD_COMMIT=$(git rev-parse HEAD)
  git fetch origin "$BRANCH"
  NEW_COMMIT=$(git rev-parse "origin/$BRANCH")
  if [ "$OLD_COMMIT" = "$NEW_COMMIT" ]; then
    info "Already up to date ($(echo "$OLD_COMMIT" | head -c 7))."
  else
    info "Updating: $(echo "$OLD_COMMIT" | head -c 7) → $(echo "$NEW_COMMIT" | head -c 7)"
    git checkout "$BRANCH"
    git pull
    NEEDS_REBUILD=true
  fi
elif [ -d "inventoryweb" ] && [ -f "inventoryweb/Dockerfile" ]; then
  cd inventoryweb
  OLD_COMMIT=$(git rev-parse HEAD)
  git fetch origin "$BRANCH"
  NEW_COMMIT=$(git rev-parse "origin/$BRANCH")
  if [ "$OLD_COMMIT" = "$NEW_COMMIT" ]; then
    info "Already up to date ($(echo "$OLD_COMMIT" | head -c 7))."
  else
    info "Updating: $(echo "$OLD_COMMIT" | head -c 7) → $(echo "$NEW_COMMIT" | head -c 7)"
    git checkout "$BRANCH"
    git pull
    NEEDS_REBUILD=true
  fi
else
  info "Cloning inventoryweb from $REPO_URL"
  git clone "$REPO_URL" inventoryweb
  cd inventoryweb
  git checkout "$BRANCH"
  NEEDS_REBUILD=true
fi

# ── Step 1: Install Docker if missing ───────────────────────────────
if ! command -v docker &>/dev/null; then
  info "Installing Docker..."
  sudo apt update
  sudo apt install -y docker.io docker-compose-v2
  sudo usermod -aG docker "$USER"
  warn "User added to 'docker' group. Log out and back in if you get permission errors."
fi

# ── Step 2: Prompt for DB password ──────────────────────────────────
if [ -z "$DB_PASSWORD" ]; then
  read -s -p "Enter MySQL root password (or set DB_PASSWORD env var): " DB_PASSWORD
  echo
fi
export DB_PASSWORD

# ── Step 2b: Optional email config ──────────────────────────────────
if [ -z "${EMAIL_FROM:-}" ]; then
  read -p "Gmail address for OTP emails [ctuinventory67@gmail.com]: " EMAIL_FROM
  EMAIL_FROM="${EMAIL_FROM:-ctuinventory67@gmail.com}"
fi
if [ -z "${EMAIL_PASSWORD:-}" ]; then
  read -s -p "Gmail app password (enter to keep default): " EMAIL_PASSWORD
  echo
  EMAIL_PASSWORD="${EMAIL_PASSWORD:-uczqovixyspncnbs}"
fi
export EMAIL_FROM EMAIL_PASSWORD

# ── Step 3: Build and start containers ──────────────────────────────
if [ "$NEEDS_REBUILD" = "true" ]; then
  info "Building and starting containers..."
  try_docker docker compose up -d --build
else
  info "Starting containers..."
  try_docker docker compose up -d
fi

# ── Step 4: Open firewall port ──────────────────────────────────────
if command -v ufw &>/dev/null; then
  if ufw status | grep -qi active && ! ufw status | grep -q "$PORT/tcp"; then
    sudo ufw allow "$PORT/tcp"
    info "Firewall: allowed port $PORT/tcp"
  fi
fi

# ── Step 5: Verify ──────────────────────────────────────────────────
echo
info "Waiting for containers to start..."
sleep 5
try_docker docker compose ps

IP=$(curl -s ifconfig.me 2>/dev/null || hostname -I 2>/dev/null | awk '{print $1}' || echo "localhost")
RUNNING_COMMIT=$(git rev-parse HEAD 2>/dev/null || echo "unknown")
echo
info "Running commit: $(echo "$RUNNING_COMMIT" | head -c 7)"
info "Done! Open http://$IP:$PORT in your browser."
