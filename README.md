# Canteen POS & Smart Stock — v2

![Version](https://img.shields.io/badge/Version-v2-blueviolet?style=for-the-badge)
![Status](https://img.shields.io/badge/Status-Active-success?style=for-the-badge)
![License](https://img.shields.io/badge/License-MIT-blue?style=for-the-badge)
![Stack](https://img.shields.io/badge/Stack-ASP.NET%20Core-purple?style=for-the-badge)

**v2** is the enhanced edition of the canteen Point of Sale and inventory system.  
It keeps the proven barcode checkout and FIFO stock engine from **v1 (`master`)**, and adds cash-desk operations, expenses, pricing pools, richer goods receipt, template-based reports, and clearer day-end cash control.

> **Branch note:** Stable baseline lives on [`master`](../../tree/master). This **`v2`** branch is the upgraded product line — use it when you want the full operations suite.

---

## What’s new in v2

| Area | Improvement |
|------|-------------|
| **Goods receipt** | Optional pack → slice conversion, discount → net purchase, markup from Settings, planned sales total, optional gramaj |
| **Settings** | Default sell-price multiplier and **price pools** (e.g. “10 TL bands · 5 baskets”) |
| **POS payments** | Cash, Partners, Personnel, Student (prepaid). Card removed for new sales. Non-cash types require a note and **do not** increase drawer cash |
| **Cash desk (Kasa)** | Opening, bank deposit, expense splits, counted end-of-day vs calculated, auto surplus/shortage status, **net end → next day opening** |
| **Expenses** | Bank / Cash / Partners / Personnel entries |
| **Reports** | Clickable report templates → parameter form → generated table (day / month / year / pool filter) |
| **Stock** | Inline sell-price edit, pool filter |
| **Dashboard** | Cash vs other payment breakdown (partners / personnel / student) |

Core barcode POS, camera scan, recipe deduction, FIFO costing, and desktop **Baslat / Durdur** launch remain the same as v1.

---

## Features (full picture)

### Sales (POS)
- Barcode keyboard wedge or camera scan
- Cart with qty adjust
- **Cash** with tendered amount & change
- **Partners / Personnel / Student** with mandatory description (sale recorded, stock deducted, drawer cash unchanged)

### Goods receipt (Mal giriş)
- Simple mode: quantity + total purchase + optional discount
- Optional **pack mode**: packs × units-per-pack = ready-for-sale qty
- Suggested price = unit cost × markup (Settings default, adjustable on screen), then rounding rules
- Supplier, category, SKT, gramaj, optional price pool

### Inventory
- Batch stock with FIFO deduction
- Recipe products (raw materials deducted on sale)
- Stock adjust / archive product
- Edit sell price from Stock screen

### Finance
- **Harcama** — daily expenses by type
- **Kasa** — day register with net carry-forward
- **Özet** — day KPIs, profit estimate, expiry & low-stock alerts

### Reports & settings
- Template cards for product stock/sales reports
- Settings: default markup + price pool CRUD

---

## Architecture

| Layer | Role |
|-------|------|
| **KantinOtomasyon.API** | REST API, SQLite, EF Core migrations on startup |
| **KantinOtomasyon.Web** | MVC UI; `/api` proxied to API via YARP |
| **Domain / Infrastructure** | Entities, FIFO deduction, pricing suggestions |

**Ports (typical):** API `5027`, Web HTTP `5011`, HTTPS `7159` (self-signed for camera).

---

## Quick start

**Requirements:** [.NET 10 SDK](https://dotnet.microsoft.com/download) (or the SDK version targeted by the solution), Windows recommended for the desktop launchers.

```bash
git clone https://github.com/pmp54zpkpd-hub/KantinOtomasyon.git
cd KantinOtomasyon
git checkout v2
```

**Desktop (easiest):**
1. Run `Baslat.bat` (or the desktop “Kantin Baslat” shortcut if installed).
2. Wait until the launcher reports ready.
3. Prefer camera-friendly URL: `https://127.0.0.1:7159/Pos` (accept the local certificate).
4. Stop with `Durdur.bat`.

**Manual:**
```bash
dotnet run --project src/KantinOtomasyon.API/KantinOtomasyon.API.csproj --urls http://127.0.0.1:5027
dotnet run --project src/KantinOtomasyon.Web/KantinOtomasyon.Web.csproj --urls http://127.0.0.1:5011
```

Open `http://127.0.0.1:5011/Pos`.

SQLite DB and HTTPS certs under the app folders are gitignored — they are created locally on first run. Migrations apply automatically when the API starts.

---

## Main menu map

| Menu | Purpose |
|------|---------|
| Satış | POS checkout |
| Stok | Products, batches, price edit |
| Giriş | Goods receipt |
| Geçmiş | Purchase history |
| Reçete | Recipe products |
| Harcama | Expenses |
| Kasa | Cash day |
| Özet | Dashboard |
| Rapor | Report templates |
| Ayarlar | Markup & price pools |

---

## Payment → cash drawer rules (v2)

| Method | Stock | Drawer cash |
|--------|-------|-------------|
| Cash | Deducted | Increases |
| Partners / Personnel / Student | Deducted | No |
| Card (legacy rows only) | Historical | Shown separately where relevant |

---

## v1 vs v2

| | **master (v1)** | **v2 (this branch)** |
|--|-----------------|----------------------|
| Barcode POS + FIFO + recipes | Yes | Yes |
| Cash + card checkout | Yes | Cash + partners / personnel / student |
| Expenses + cash day + net carry | — | Yes |
| Settings / price pools / reports UI | — | Yes |
| Pack/slice + discount on intake | — | Yes (pack optional) |

---

## License

MIT — free to use, study, and adapt for your own canteen or kiosk automation.

---

## Maintainers

Built for real canteen day-to-day use: fast checkout first, operations and reporting without breaking the core flow.
