# Althea — .NET 8 K-Beauty Store

A complete e-commerce storefront inspired by the Aliona Cosmetics best-sellers design, built with **ASP.NET Core 8 MVC + Razor + EF Core (SQLite)**. Includes a session cart, cash-on-delivery checkout, order receipts, public order tracking, and a protected **admin console** with product CRUD, a single storefront video block and Flash Drop order handoff.

## Features

- **Storefront** — Aliona-style home page (hero slider, 8-product best-seller grid, info band, editorial banners, press strip), collections with category filters, sorting and site-wide search, product detail pages with gallery modes, accordions, results block, video block and reviews, plus responsive mobile navigation/drawer.
- **Admin product CRUD (`/admin/products`)** — create, edit and delete products; change price, compare-at price, stock, badge, rating, review count, category, descriptions and best-seller flag; upload a product image (JPG/PNG/WebP/GIF, up to 5 MB) or paste an image URL; live image preview; slug auto-fill; search the catalogue with pagination (12 products per page).
- **Single storefront video (`/admin/settings`)** — upload one video (MP4/WebM/OGV, up to 80 MB) plus edit its heading and description. It appears on the home page and in the **"How to Use Our Products"** block on every product page; uploading a new file replaces the previous one and removing it hides the block.
- **Cart** — session-based bag, quantity updates, remove/clear, free-shipping progress bar ($45 threshold, otherwise flat $5.95).
- **Checkout** — contact + delivery form with validation, cash on delivery, stock reservation, order number generation.
- **Order receipt & tracking** — public `/order/{orderNumber}` receipt and `/track-order` lookup showing items, totals and live status.
- **Admin orders (`/admin`)** — cookie authentication, dashboard stats, status filters, paginated order list (10 orders per page), order review, **Confirm** and **Reject** (optional note). Rejecting restores reserved stock. Confirming marks the order confirmed and **redirects the admin straight to `https://flash-drop.com/expediteur/index.php`** for delivery handoff; the order page also keeps an "Open Flash Drop ↗" link.
- **Content pages** — About Us, Contact Us, FAQ, Shipping Info, Returns, Privacy Policy, Terms & Conditions, Track Order.
- **Self-contained catalog** — 19 products with local images seeded automatically on first run. No external APIs or paid services.

## Tech stack

- .NET 8 / ASP.NET Core MVC (Razor views)
- EF Core 8 + SQLite (`App_Data/store.db`, created and seeded on startup)
- Cookie authentication for admin, in-memory session cache for the cart
- Plain CSS + vanilla JS (no front-end framework)

## Run locally

Prerequisite: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
cd AltheaStore
dotnet run
```

- Store: <http://localhost:5080>
- Admin: <http://localhost:5080/admin>

Default admin credentials:

| Username | Password |
|----------|----------|
| `admin`  | `Admin1234!` |

The SQLite database is created automatically in `App_Data/store.db` on first start. Delete the `App_Data` folder to reset products, orders, settings and the admin user.

## Using the admin console

1. Sign in at `/admin/login`.
2. **Products** — search the list, click **+ Add product** or **Edit**.
   - Pictures: upload a JPG/PNG/WebP/GIF (max 5 MB), paste an image URL, or check **Reset to default image**. Uploaded files live in `wwwroot/uploads/products` (or `Storage:UploadsPath`) and are served from `/uploads/...`.
   - Prices are in USD with a dot decimal separator (for example `22.95`). A compare-at price higher than the price shows the % off badge.
3. **Store video** — upload/replace/remove the one video shown on the home page and in the "How to Use Our Products" block on product pages, and edit its heading/description.
4. **Orders** — open an order and click **Confirm & Open Flash Drop** or **Reject order**. Confirming saves the status and immediately redirects to the Flash Drop expeditor portal; rejecting accepts an optional note and returns reserved quantities to stock.

## Configuration

`appsettings.json`:

```json
{
  "ConnectionStrings": { "Default": "Data Source=App_Data/store.db" },
  "Admin": { "Username": "admin", "Password": "Admin1234!" },
  "Delivery": { "FlashDropUrl": "https://flash-drop.com/expediteur/index.php" },
  "Storage": { "UploadsPath": "" }
}
```

- `Admin:Username` / `Admin:Password` are only used when the admin user is seeded for the first time. Changing them later does not update an existing database; delete `App_Data/store.db` to reseed (this clears orders/products too).
- `Delivery:FlashDropUrl` is the absolute http/https URL opened after an order is confirmed. It defaults to `https://flash-drop.com/expediteur/index.php` and is validated on use.
- `Storage:UploadsPath` is optional. When empty, uploads are stored in `wwwroot/uploads`; set it to an absolute path (or path relative to the app content root) to keep uploads outside the web root.
- Store video metadata is saved in `App_Data/site-settings.json`.
- Environment variable overrides use `__`, e.g. `Admin__Password=MyStrongPass!`, `ConnectionStrings__Default="Data Source=/var/lib/althea/store.db"`, `Storage__UploadsPath=/var/lib/althea/uploads`, `Delivery__FlashDropUrl=https://flash-drop.com/expediteur/index.php`.

### Upload limits and validation

| Upload | Types | Max size | Where |
|--------|-------|----------|-------|
| Product image | JPG, PNG, WebP, GIF (checked by magic bytes) | 5 MB | `/admin/products/new`, `/admin/products/{id}/edit` |
| Storefront video | MP4, WebM, OGV (checked by magic bytes) | 80 MB | `/admin/settings` |

Kestrel and form options accept request bodies up to 100 MB (`Program.cs`). The sample nginx config sets `client_max_body_size 100m;`.

## Deploy on OVHcloud VPS

Target: an OVHcloud VPS (e.g. <https://www.ovhcloud.com/fr-tn/vps/>) running Ubuntu 22.04/24.04, with your domain's DNS A record pointing to the VPS IP.

### 1. Publish a self-contained Linux build (on your machine)

```bash
cd AltheaStore
dotnet publish -c Release -r linux-x64 --self-contained true -o publish
```

The `publish` folder contains everything needed — the VPS does not need .NET installed.

### 2. Copy the files to the VPS

```bash
ssh root@YOUR_VPS_IP "mkdir -p /var/www/althea /var/lib/althea/uploads"
scp -r publish/* root@YOUR_VPS_IP:/var/www/althea/
scp deploy/althea.service deploy/nginx.conf root@YOUR_VPS_IP:/root/
ssh root@YOUR_VPS_IP
```

### 3. Install nginx and certbot on the VPS

```bash
apt update && apt install -y nginx certbot python3-certbot-nginx
```

### 4. Set permissions

```bash
chown -R www-data:www-data /var/www/althea /var/lib/althea
```

### 5. Install the systemd service

Install the unit uploaded to `/root/althea.service` and edit the admin password before starting:

```bash
cp /root/althea.service /etc/systemd/system/althea.service
nano /etc/systemd/system/althea.service   # change Admin__Password and paths if needed
systemctl daemon-reload
systemctl enable --now althea
systemctl status althea
```

The service listens on `http://127.0.0.1:5000`, stores the database in `/var/lib/althea/store.db`, and stores admin uploads in `/var/lib/althea/uploads` (`Storage__UploadsPath`). Keep both writable by `www-data`; keeping uploads under `/var/lib/althea` preserves them across redeploys.

### 6. Configure nginx

```bash
cp /root/nginx.conf /etc/nginx/sites-available/althea
nano /etc/nginx/sites-available/althea   # replace your-domain.com
ln -s /etc/nginx/sites-available/althea /etc/nginx/sites-enabled/althea
rm -f /etc/nginx/sites-enabled/default
nginx -t && systemctl reload nginx
```

The config sets `client_max_body_size 100m;` so 80 MB video uploads pass through the proxy.

### 7. Enable HTTPS (Let's Encrypt)

```bash
certbot --nginx -d your-domain.com -d www.your-domain.com
```

### 8. Firewall

```bash
ufw allow OpenSSH
ufw allow 'Nginx Full'
ufw enable
```

Now open `https://your-domain.com` and `https://your-domain.com/admin`.

### Operations

- **Logs:** `journalctl -u althea -f`
- **Restart:** `systemctl restart althea`
- **Database backup:** stop the service and copy `/var/lib/althea/store.db` (plus `-wal`/`-shm` files if present), or use `sqlite3 /var/lib/althea/store.db ".backup '/root/store-backup.db'"`.
- **Uploads backup:** copy `/var/lib/althea/uploads` and `/var/www/althea/App_Data/site-settings.json` (if present).
- **Update the app:** publish again, copy the new `publish/*` over `/var/www/althea/`, then `systemctl restart althea`.

## Project structure

```
AltheaStore/
├── Controllers/          Home, Shop, Cart, Checkout, Pages, Admin, AdminProducts, AdminSettings
├── Data/                 AppDbContext, DbSeeder (19 seed products + admin)
├── Models/               Product, Order, OrderItem, AdminUser, SiteSettings, ViewModels
├── Services/             CartService, StoreSettings, SiteSettingsService, UploadStorage
├── Views/                Razor views (storefront, checkout, pages, admin, auth, layouts)
├── wwwroot/              CSS, JS, favicon, product images, local uploads (ignored by git)
├── deploy/               systemd unit + nginx config
├── Program.cs            App startup, auth, session, routes, uploads, seeding
├── appsettings.json      Connection string, admin credentials, Flash Drop URL, storage
└── AltheaStore.csproj    net8.0 + EF Core SQLite 8.0.11
```

## Notes

- Payments are **cash on delivery** only (no payment gateway keys required).
- Admin POST actions are protected with anti-forgery tokens and cookie authentication; only `Pending` orders can be confirmed or rejected.
- Rejecting an order returns reserved stock; confirming keeps stock decremented and sends the admin to the Flash Drop portal.
- Request localization is pinned to the invariant culture so decimal prices in admin forms always use `.` regardless of server locale.
- Google Fonts is the only external resource; the site falls back to system fonts if offline.
