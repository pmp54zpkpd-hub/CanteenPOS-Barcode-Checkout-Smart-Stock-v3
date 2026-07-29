# Canteen POS & Smart Stock Management — v2

![Version](https://img.shields.io/badge/Version-v2-blueviolet?style=for-the-badge)
![Status](https://img.shields.io/badge/Status-Active-success?style=for-the-badge)
![License](https://img.shields.io/badge/License-MIT-blue?style=for-the-badge)
![Stack](https://img.shields.io/badge/ASP.NET%20Core-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![Database](https://img.shields.io/badge/SQLite-003B57?style=for-the-badge&logo=sqlite&logoColor=white)

**Canteen POS & Smart Stock Management v2** is a standalone, production-oriented Point of Sale and inventory platform for canteens, school kiosks, and small retail counters.

It is the **advanced successor** of the original project:

> **Previous version (v1):** [CanteenPOS-Barcode-Checkout-Smart-Stock](https://github.com/pmp54zpkpd-hub/CanteenPOS-Barcode-Checkout-Smart-Stock)

v2 keeps the reliable barcode checkout, FIFO stock engine, recipes, and desktop launchers from v1, then extends the product into full daily operations: cash desk, expenses, pricing pools, richer goods receipt, and template-based reporting.

---

## Why v2 exists

| | **v1 (original repo)** | **v2 (this repo)** |
|--|------------------------|--------------------|
| Focus | Fast barcode POS + smart stock | POS **plus** cash, expenses, settings, reports |
| Payments | Cash + card | Cash, Partners, Personnel, Student (prepaid) |
| Goods receipt | Case total ÷ qty | Optional pack→units, discount, net cost, planned sales |
| Cash day | — | Opening, bank, count vs calculated, net → next day |
| Reports | Dashboard KPIs | Clickable report templates + parameters |
| Settings | — | Default markup + price pools |
| Relationship | Baseline / simpler edition | **Enhanced edition of v1** |

Use **v1** if you only need checkout and stock.  
Use **this v2 repo** if you need end-of-day cash, expenses, and manager-facing reports.

---

## Highlights

- **Barcode-first POS** — keyboard scanner or device camera (`html5-qrcode`)
- **FIFO batches** with expiry (SKT) and purchase history by supplier
- **Recipe products** — selling toast deducts cheese/bread automatically
- **Optional pack conversion** on intake (e.g. 3 packs × 50 slices = 150 ready units)
- **Purchase discounts** with automatic net cost
- **Configurable sell markup** (Settings) with rounding rules
- **Price pools** to group products by price bands / basket counts
- **Cash desk (Kasa)** with counted vs calculated end-of-day and carry-forward opening
- **Expenses** by Bank / Cash / Partners / Personnel
- **Report gallery** — pick a template → enter parameters → generate the table
- **One-click Windows launch** — `Baslat.bat` / `Durdur.bat`

---

## Feature guide

### 1. Sales (POS)
- Scan or type barcode → product + price enter the cart
- Adjust quantity, see change for cash tender
- Payment buttons:
  - **Cash** — increases drawer cash
  - **Partners / Personnel / Student** — require a short note; sale & stock are recorded, **drawer cash does not increase** (student = prepaid)

### 2. Goods receipt (Giriş)
- Default simple flow: supplier, total purchase, ready quantity, optional discount
- Optional **pack / slice mode** when items are bought as packs and sold as units
- Suggested sell price from unit cost × markup
- SKT, gramaj, category, optional price pool

### 3. Stock
- Products, batch list, summary
- Inline **sell price** edit
- Filter by price pool
- Manual stock adjust / archive

### 4. Cash desk & expenses
- **Harcama:** log expense type + amount + day
- **Kasa:** opening, bank deposit, calculated end, counted end, status (balanced / over / short)
- Net end-of-day becomes the **next day’s opening** when that day is first opened

### 5. Reports
Template cards, for example:
- Product stock & sales — day / month / year
- Product report filtered by price pool  

Flow: choose template → fill parameters → **Generate report**.

### 6. Settings
- Default price multiplier used on goods receipt
- CRUD for price pools (base price + basket count)

### 7. Dashboard (Özet)
- Day search, revenue / cost / profit
- Cash vs other payment breakdown
- Expiry & low-stock alerts
- Day reset with stock restore (as in v1)

---

## Architecture

```
KantinOtomasyon.slnx
├── Domain          Entities, enums, pricing contracts
├── Infrastructure  EF Core + SQLite, FIFO, migrations
├── API             REST (Sales, Stock, CashDays, Expenses, Reports, Settings, …)
└── Web             MVC UI + YARP proxy /api → API
```

| Service | Typical URL |
|---------|-------------|
| API | `http://127.0.0.1:5027` |
| Web (HTTP) | `http://127.0.0.1:5011` |
| Web (HTTPS, camera) | `https://127.0.0.1:7159` |

Database: **SQLite** (created locally; `*.db` is gitignored).  
EF migrations run on API startup (`Database.Migrate()`).

---

## Requirements

- Windows recommended (desktop batch launchers)
- [.NET SDK](https://dotnet.microsoft.com/download) matching the solution target (project uses modern ASP.NET Core / .NET 10 tooling)
- Browser with camera permission if you use barcode camera mode
- For HTTPS camera: accept the local self-signed certificate once

---

## Installation

```bash
git clone https://github.com/pmp54zpkpd-hub/CanteenPOS-Barcode-Checkout-Smart-Stock-v2.git
cd CanteenPOS-Barcode-Checkout-Smart-Stock-v2
```

### Option A — Desktop launchers (recommended)

1. Double-click **`Baslat.bat`** (or a desktop shortcut if you created one).
2. Wait until the launcher reports the stack is ready.
3. Open preferably: `https://127.0.0.1:7159/Pos`
4. Stop with **`Durdur.bat`**.

### Option B — Manual run

```bash
dotnet run --project src/KantinOtomasyon.API/KantinOtomasyon.API.csproj --urls http://127.0.0.1:5027
dotnet run --project src/KantinOtomasyon.Web/KantinOtomasyon.Web.csproj --urls http://127.0.0.1:5011
```

Then open `http://127.0.0.1:5011/Pos`.

---

## Menu map

| Turkish menu | English meaning |
|--------------|-----------------|
| Satış | POS sales |
| Stok | Inventory |
| Giriş | Goods receipt |
| Geçmiş | Purchase history |
| Reçete | Recipes |
| Harcama | Expenses |
| Kasa | Cash desk |
| Özet | Dashboard |
| Rapor | Reports |
| Ayarlar | Settings |

---

## Payment → cash drawer rules

| Method | Stock deducted | Cash drawer |
|--------|----------------|-------------|
| Cash | Yes | Increases |
| Partners | Yes | No |
| Personnel | Yes | No |
| Student (prepaid) | Yes | No |
| Card | Legacy data only | Not used for new sales in v2 |

---

## Project layout (important paths)

```
scripts/                 Launch helpers (Baslat / Durdur)
src/KantinOtomasyon.API/
src/KantinOtomasyon.Web/
src/KantinOtomasyon.Domain/
src/KantinOtomasyon.Infrastructure/
Baslat.bat
Durdur.bat
README.md                You are here
```

Local-only (not in git): SQLite DB files, HTTPS cert folders.

---

## Migrating from v1

1. Keep using the [v1 repository](https://github.com/pmp54zpkpd-hub/CanteenPOS-Barcode-Checkout-Smart-Stock) as the simpler baseline if needed.
2. Clone **this v2 repo** separately — it is a full project, not a branch inside v1.
3. Do **not** share the same SQLite file casually between versions unless you understand the newer migrations (v2 adds expenses, cash days, settings, pools, intake fields).
4. Prefer a fresh DB for v2 evaluation, or back up v1’s DB before pointing v2 at it.

---

## License

MIT License — free to use, study, and adapt for your own canteen or kiosk automation.

---

## Credits

Built on the operational lessons of the original **Canteen POS & Smart Stock** release, expanded into a day-to-day management suite without abandoning barcode-first checkout.
