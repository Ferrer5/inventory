# Deploy — inventoryweb on Ubuntu

**Requires:** Ubuntu 22.04+ with sudo, 2 GB RAM.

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

| Variable | Default | Your value |
|----------|---------|------------|
| `DB_USER` | `inventoryweb` | `inventoryweb` |
| `DB_NAME` | `inventorywebdb` | `inventorywebdb` |
| `DB_PASSWORD` | *(prompted)* | `StrongPassword123!` |
| `PORT` | `8084` | `8084` (internal — Nginx proxies :80 → :8084) |
| `EMAIL_FROM` | `ctuinventory67@gmail.com` | *(your Gmail)* |
| `EMAIL_PASSWORD` | *(prompted)* | *(your app password)* |

### 4. Run deploy

```bash
bash deploy.sh
```

## Database changes

If your update modifies `schema.sql`, back up first:

```bash
mysqldump -u inventoryweb -p inventorywebdb > backup.sql
```

Then re-run `bash deploy.sh` (it reapplies `schema.sql` safely).

For destructive changes (rename/drop), apply a manual SQL migration.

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
