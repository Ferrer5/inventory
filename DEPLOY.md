# Deploy — inventoryweb on Ubuntu

**Requires:** Ubuntu 22.04+ with sudo, 2 GB RAM, .NET 8 SDK.

## Quick start

```bash
git clone https://github.com/NicoleBenlot/inventoryweb.git
cd inventoryweb
bash deploy.sh
```

Re-run `bash deploy.sh` for updates — it pulls, rebuilds, and restarts.

## Before deploying

### 1. Set up MySQL user and database

MySQL must be installed and running. Create the app user and database:

```sql
CREATE USER 'inventoryweb'@'%' IDENTIFIED BY 'StrongPassword123!';
CREATE DATABASE inventorywebdb;
GRANT ALL PRIVILEGES ON inventorywebdb.* TO 'inventoryweb'@'%';
FLUSH PRIVILEGES;
```

> Using `@'%'` allows both localhost (socket) and `127.0.0.1` (TCP) connections — the app connects via TCP.

Verify:
```bash
mysql -u inventoryweb -p inventorywebdb -e "SELECT 1"    # enter: StrongPassword123!
```

### 2. Clone the repo

```bash
git clone https://github.com/NicoleBenlot/inventoryweb.git
cd inventoryweb
```

### 3. Set env vars (optional — skips prompts)

| Variable | Default | Required? | Your value |
|----------|---------|-----------|------------|
| `DB_USER` | `inventoryweb` | No | `inventoryweb` |
| `DB_NAME` | `inventorywebdb` | No | `inventorywebdb` |
| `DB_PASSWORD` | *(prompted)* | Yes | `StrongPassword123!` |
| `PORT` | `8084` | No | `8084` (internal — Nginx proxies :80 → :8084) |
| `EMAIL_FROM` | `ctuinventory67@gmail.com` | No | *(your Gmail)* |
| `EMAIL_PASSWORD` | *(prompted)* | Yes | *(your app password)* |
| `SYSTEM_PASSWORD` | *(prompted)* | Yes | *(your login password)* |

### 4. Run deploy

```bash
bash deploy.sh
```

## Database changes

The deploy script automatically backs up the existing database before reapplying `schema.sql`.
Backups are saved to `/tmp/inventoryweb-backup-<timestamp>.sql`.

For destructive changes (rename/drop columns), apply a manual SQL migration after running deploy.

## Troubleshooting

```bash
# App logs
sudo journalctl -u inventoryweb -n 50 -f

# App status
sudo systemctl status inventoryweb

# Restart
sudo systemctl restart inventoryweb

# Nginx status / reload
sudo systemctl status nginx
sudo systemctl reload nginx
```
