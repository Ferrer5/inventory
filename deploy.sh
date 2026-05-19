#!/usr/bin/env bash
set -euo pipefail

# ── Config ──────────────────────────────────────────────────────────
REPO_URL="${1:-https://github.com/NicoleBenlot/inventoryweb.git}"
DB_PASSWORD="${DB_PASSWORD:-}"
PORT="${PORT:-8084}"
BRANCH="main"
NEEDS_REBUILD=false

# ── Colors ──────────────────────────────────────────────────────────
RED='\033[0;31m'; GREEN='\033[0;32m'; YELLOW='\033[1;33m'; NC='\033[0m'
info()    { echo -e "${GREEN}[i]${NC} $1"; }
success() { echo -e "${GREEN}[✓]${NC} $1"; }
warn()    { echo -e "${YELLOW}[!]${NC} $1"; }
err()     { echo -e "${RED}[✗]${NC} $1" >&2; }

# ── Docker helpers ──────────────────────────────────────────────────
try_docker() {
  if docker info &>/dev/null 2>&1; then
    "$@"
  else
    warn "Docker needs sudo (re-login to fix group)"
    sudo "$@"
  fi
}

try_compose() {
  if docker compose version &>/dev/null 2>&1; then
    try_docker docker compose "$@"
  elif docker-compose --version &>/dev/null 2>&1; then
    try_docker docker-compose "$@"
  else
    err "Neither 'docker compose' nor 'docker-compose' found"
    exit 1
  fi
}

# ── Verify we're in the right repo ──────────────────────────────────
check_repo() {
  if ! git remote get-url origin 2>/dev/null | grep -qi "inventoryweb"; then
    err "Not the inventoryweb repo. Run deploy.sh from the inventoryweb directory."
    exit 1
  fi
}

# ── Step 0: Clone or pull repo ──────────────────────────────────────
if [ -f "Dockerfile" ] && [ -f "docker-compose.yml" ]; then
  check_repo
  OLD_COMMIT=$(git rev-parse HEAD)
  git fetch origin "$BRANCH"
  NEW_COMMIT=$(git rev-parse "origin/$BRANCH")
  if [ "$OLD_COMMIT" = "$NEW_COMMIT" ]; then
    success "Already up to date ($(echo "$OLD_COMMIT" | head -c 7))."
  else
    info "Updating: $(echo "$OLD_COMMIT" | head -c 7) → $(echo "$NEW_COMMIT" | head -c 7)"
    STASHED=false
    [ -n "$(git status --porcelain 2>/dev/null)" ] && git stash push -m "deploy.sh auto-stash" && STASHED=true
    git checkout -B "$BRANCH" "origin/$BRANCH"
    git pull
    [ "$STASHED" = true ] && git stash pop || true
    NEEDS_REBUILD=true
  fi
elif [ -d "inventoryweb" ] && [ -f "inventoryweb/Dockerfile" ]; then
  cd inventoryweb
  check_repo
  OLD_COMMIT=$(git rev-parse HEAD)
  git fetch origin "$BRANCH"
  NEW_COMMIT=$(git rev-parse "origin/$BRANCH")
  if [ "$OLD_COMMIT" = "$NEW_COMMIT" ]; then
    success "Already up to date ($(echo "$OLD_COMMIT" | head -c 7))."
  else
    info "Updating: $(echo "$OLD_COMMIT" | head -c 7) → $(echo "$NEW_COMMIT" | head -c 7)"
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
  try_compose up -d --build
else
  info "Starting containers..."
  try_compose up -d
fi

# ── Step 4: Open firewall port ──────────────────────────────────────
if command -v ufw &>/dev/null; then
  if ufw status | grep -qi active && ! ufw status | grep -q "$PORT/tcp"; then
    sudo ufw allow "$PORT/tcp"
    success "Firewall: allowed port $PORT/tcp"
  fi
fi

# ── Step 5: Verify all tiers ────────────────────────────────────────
echo
info "Waiting for containers to start..."
sleep 5
try_compose ps

echo
info "Verifying frontend, backend, and database..."

FRONTEND_OK=false
BACKEND_OK=false
DB_OK=false

if curl -sf "http://localhost:$PORT" > /dev/null 2>&1; then
  success "Frontend: serving HTML"
  FRONTEND_OK=true
else
  warn "Frontend not reachable — run 'docker compose logs web'"
fi

if curl -sf "http://localhost:$PORT/api/auth/sections" > /dev/null 2>&1; then
  success "Backend: API responding (DB connected)"
  BACKEND_OK=true
else
  warn "Backend API error — run 'docker compose logs web'"
fi

if try_compose exec -T db mysqladmin ping -u root -p"$DB_PASSWORD" --silent 2>/dev/null; then
  success "Database: connected and queryable"
  DB_OK=true
else
  warn "Database not reachable — run 'docker compose logs db'"
fi

IP=$(curl -s ifconfig.me 2>/dev/null || hostname -I 2>/dev/null | awk '{print $1}' || echo "localhost")
RUNNING_COMMIT=$(git rev-parse HEAD 2>/dev/null || echo "unknown")
echo
success "Running commit: $(echo "$RUNNING_COMMIT" | head -c 7)"
if [ "$FRONTEND_OK" = true ] && [ "$BACKEND_OK" = true ] && [ "$DB_OK" = true ]; then
  success "All systems OK. Open http://$IP:$PORT in your browser."
else
  warn "Some checks failed. See messages above for debugging steps."
fi
