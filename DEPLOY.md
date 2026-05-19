# Deploy — inventoryweb on Ubuntu

## Before you start

- Ubuntu **22.04 or 24.04** with **sudo** access
- At least **2 GB RAM**

---

## Quickest way

SSH into the server, then:

```bash
git clone https://github.com/NicoleBenlot/inventoryweb.git
cd inventoryweb
bash deploy.sh
```

This single command handles both first deploy and updates. It clones the repo (or pulls latest code if already cloned), installs Docker (if missing), prompts for a DB password and email config, builds, starts, opens the firewall, and prints the URL. Done.

For subsequent updates, just re-run from the repo:

```bash
cd inventoryweb
bash deploy.sh
```

## Manual step-by-step

### Step 1 — Install Docker

```bash
sudo apt update
sudo apt install -y docker.io docker-compose-v2 git
sudo usermod -aG docker $USER
```

**Log out and back in** (or run `newgrp docker`), then verify:

```bash
docker --version
docker compose version
```

---

## Step 2 — Clone the repo

```bash
git clone <repo-url> inventoryweb
cd inventoryweb
```

---

## Step 3 — Set the database password

```bash
export DB_PASSWORD=your_strong_password_here
```

> If you skip this, the password defaults to `changeme` — change it before going live.

---

## Step 4 — Build and start

```bash
docker compose up -d
```

This single command:
1. Pulls the .NET SDK, ASP.NET runtime, and MySQL 8.0 images
2. Builds the app
3. Creates the database and all 29 tables (via `docker-init.sql`)
4. Starts both containers

First run takes **2–5 minutes**.

---

## Step 5 — Verify

```bash
# Both containers should show Up and healthy
docker compose ps

# App should return HTML
curl http://localhost:8084

# No errors in logs
docker compose logs web --tail=20
docker compose logs db --tail=10
```

---

## Step 6 — Firewall

```bash
sudo ufw allow 8084/tcp
sudo ufw allow OpenSSH
sudo ufw enable
```

Open `http://<your-server-ip>:8084` in a browser.

---

## Day-to-day

```bash
# View live logs
docker compose logs -f web

# Stop
docker compose down

# Start again
docker compose up -d

# Reset everything (wipes DB)
docker compose down -v
docker compose up -d

# Rebuild after code changes
docker compose build --no-cache web
docker compose up -d
```

---

## Update the app

```bash
git pull
docker compose up -d --build
```

> If the update includes **database schema changes** (new tables, columns, or indexes in `docker-init.sql`), you must destroy and recreate the MySQL volume:
> ```bash
> docker compose down -v
> docker compose up -d
> ```
> This wipes all data. For production, take a backup first:
> ```bash
> docker exec -t inventoryweb-db-1 mysqldump -u root -p inventory > backup.sql
> ```

---

## I already have MySQL on this server

Skip the Docker MySQL container and connect directly to your host database.

### 1. Remove the `db` service

Edit `docker-compose.yml` and delete lines 2–22 (the `db:` service block) and lines 41–43 (the `volumes:` block). Keep only the `web:` service.

### 2. Change the connection string

Replace the `ConnectionStrings__DefaultConnection` value with:
```
Server=host.docker.internal;Port=${DB_PORT:-3306};Database=inventory;User=root;Password=${DB_PASSWORD};SslMode=None;
```
And add `extra_hosts` under the `web:` service:
```yaml
extra_hosts:
  - "host.docker.internal:host-gateway"
```

### 3. Seed the database once

```bash
mysql -u root -p < docker-init.sql
```

### 4. Start

```bash
export DB_PASSWORD=your_mysql_password
docker compose up -d
```

---

## Troubleshooting

| Symptom | Likely cause | Fix |
|---------|-------------|------|
| `port is already allocated` | Port 8084 or 3306 in use | `sudo lsof -i :8084` to find it. Change port: `export PORT=8080; docker compose up -d` |
| `connection refused` | DB not ready or wrong credentials | `docker compose logs web --tail=30` to see the exact error |
| `docker: command not found` | Docker not installed | `sudo apt install -y docker.io docker-compose-v2` |
| `permission denied` | User not in `docker` group | `sudo usermod -aG docker $USER` then log out and back in |
| `Access denied for user` | Wrong `DB_PASSWORD` | `export DB_PASSWORD=correct_password; docker compose up -d` |
| `Cannot connect to the Docker daemon` | Daemon not running | `sudo systemctl enable --now docker` |

---

## Reference

### Files

| File | Purpose |
|------|---------|
| `Dockerfile` | Builds the .NET app into a container |
| `docker-compose.yml` | Both services: `web` (app) + `db` (MySQL), linked by Docker DNS |
| `.dockerignore` | Prevents build bloat (bin/, obj/, .git) |
| `docker-init.sql` | Schema — creates 29 tables with indexes and foreign keys, seeds `bstatus` |

### Environment variables

| Variable | Default | Description |
|----------|---------|-------------|
| `DB_PASSWORD` | `changeme` | MySQL root password |
| `PORT` | `8084` | Host port for the web app |
| `EMAIL_FROM` | `ctuinventory67@gmail.com` | Gmail address for sending OTP emails |
| `EMAIL_PASSWORD` | *(set)* | Gmail app password for SMTP auth |
| `EMAIL_DISPLAY_NAME` | `Simplified Monitoring...` | Sender name shown in emails |

### Architecture

```
┌──────────────┐     :3306     ┌──────────────┐
│   web        │──────────────▶│    db        │
│  :80 → :8084 │     db        │  MySQL 8.0   │
│  ASP.NET 10  │  (DNS name)   │  volume:     │
│              │               │  db_data     │
└──────────────┘               └──────────────┘
```
