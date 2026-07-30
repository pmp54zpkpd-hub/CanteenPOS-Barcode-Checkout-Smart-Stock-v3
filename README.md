# Canteen POS & Smart Stock Management — v3

![Version](https://img.shields.io/badge/Version-v3-indigo?style=for-the-badge)
![Status](https://img.shields.io/badge/Status-Active-success?style=for-the-badge)
![License](https://img.shields.io/badge/License-MIT-blue?style=for-the-badge)
![Stack](https://img.shields.io/badge/ASP.NET%20Core-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![Database](https://img.shields.io/badge/SQLite-003B57?style=for-the-badge&logo=sqlite&logoColor=white)

**Canteen POS & Smart Stock Management v3** is the latest standalone edition of the canteen Point of Sale and inventory platform for school kiosks, canteens, and small retail counters.

It keeps the barcode-first checkout and FIFO stock engine that made earlier versions reliable, and focuses this release on **clearer cash-desk operations**, **settings-driven opening cash**, and **smarter reporting filters**.

### Version lineage

| Version | Repository |
|---------|------------|
| **v1** (baseline) | [CanteenPOS-Barcode-Checkout-Smart-Stock](https://github.com/pmp54zpkpd-hub/CanteenPOS-Barcode-Checkout-Smart-Stock) |
| **v2** (operations suite) | [CanteenPOS-Barcode-Checkout-Smart-Stock-v2](https://github.com/pmp54zpkpd-hub/CanteenPOS-Barcode-Checkout-Smart-Stock-v2) |
| **v3** (this repo) | [CanteenPOS-Barcode-Checkout-Smart-Stock-v3](https://github.com/pmp54zpkpd-hub/CanteenPOS-Barcode-Checkout-Smart-Stock-v3) |

Each major version is published as its **own public repository**, so older editions stay untouched for demos, CV portfolios, or production rollbacks.

---

## What’s new in v3 (vs v2)

v2 introduced the full day-to-day management suite (cash desk, expenses, settings, reports).  
**v3 refines that suite** based on real manager feedback—without breaking the core POS / barcode / FIFO flow.

| Area | **v2** | **v3 (this repo)** |
|------|--------|--------------------|
| Cash desk layout | Formula tables + separate **manual entry** panel | Compact single-screen layout: **Nakit + Veresiye** on the left, **Toplam satış** on the right; info tip beside Veresiye |
| Opening cash | Editable on the Kasa page | Configured in **Settings (Ayarlar)**; shown read-only on Kasa |
| Physical count | Manual-entry field + separate net-end row | Integrated into **Fiziki Kasa Sayımı** row (count + Save) |
| Variance label | Could show the wrong shortage/overage side | Correct rule: **Count − Calculated** → short = **Eksik** (red), over = **Fazla** (green), match = **Eşit** (white text) |
| Variance amount | Often status text only | Status **and** amount under Save / count, TL column aligned |
| Net end-of-day row | Visible “Net gün sonu kasa” | Removed from UI (carry-forward still uses counted end when present) |
| Reports | Product/stock could filter by price pool | **Ürün havuzu (price pool)** also available on **sales** reports |
| Settings UI | Markup + pools | Same, plus a **minimal opening-cash** control (rarely used after first setup) |
| Typography / TL | Mixed input-group TL badges | Uniform amount + **TL** column alignment across Nakit / Veresiye / Toplam |

### Still unchanged from v2 (on purpose)

- Barcode POS (scanner + camera)
- FIFO batches, recipes, goods receipt pack mode
- Payment methods: Cash / Partners / Personnel / Student
- Expenses (Harcama)
- Desktop launchers `Baslat.bat` / `Durdur.bat`

---

## How v3 compares to v1

| | **v1** | **v3** |
|--|--------|--------|
| Goal | Fast barcode POS + smart stock | Full counter ops: POS + cash desk + expenses + reports + settings |
| Payments | Cash + card | Cash + credit-style channels (partners / personnel / student) |
| Cash desk | — | Manager-approved Kasa formulas and physical count workflow |
| Expenses | — | Bank / Cash / Partners / Personnel |
| Settings | — | Markup, price pools, opening cash |
| Reports | Dashboard KPIs | Template/radio reports with date range, product, **and price-pool** filters |
| Relationship | Original baseline | **Third-generation** product; use v1 only if you want the simplest POS |

**Choose v1** for a minimal checkout + stock demo.  
**Choose v2** if you want the first full operations suite.  
**Choose v3** (this repo) for the polished cash-desk UX and corrected day-end logic.

---

## Highlights

- **Barcode-first POS** — keyboard scanner or device camera (`html5-qrcode`)
- **FIFO batches** with expiry (SKT) and supplier purchase history
- **Recipe products** — selling a prepared item deducts ingredients automatically
- **Optional pack → unit conversion** on goods receipt
- **Purchase discounts** with automatic net cost
- **Configurable sell markup** and **price pools**
- **Cash desk (Kasa)** redesigned for one viewport:
  - Opening cash from Settings
  - Bank deposit + cash expenses in the Nakit formula
  - **Fiziki Kasa Sayımı** with Save, Eksik / Fazla / Eşit + amount
  - Veresiye (non-cash sales) and Toplam satış side by side
- **Expenses** by Bank / Cash / Partners / Personnel
- **Reports** with date range, payment, product, and **ürün havuzu** filters
- **One-click Windows launch** — `Baslat.bat` / `Durdur.bat`

---

## Feature guide

### 1. Sales (POS)
- Scan or type barcode → product and price enter the cart
- Adjust quantity; cash tender shows change
- Payment buttons:
  - **Cash** — increases drawer cash
  - **Partners / Personnel / Student** — require a short note; sale and stock are recorded, **drawer cash does not increase** (student = prepaid)

### 2. Goods receipt (Giriş)
- Simple flow: supplier, purchase total, ready quantity, optional discount
- Optional pack / slice mode when buying packs and selling units
- Suggested sell price = unit cost × markup (from Settings)
- SKT, gramaj, category, optional price pool

### 3. Stock
- Products, batch list, summary
- Inline sell-price edit
- Filter by price pool
- Manual adjust / archive

### 4. Cash desk & expenses
- **Harcama:** expense type + amount + day
- **Kasa formulas (Nakit):**
  - Opening (from Settings / previous counted day) + Cash sales − Bank deposit − Cash expenses = **Calculated end**
  - Physical count entered on **Fiziki Kasa Sayımı**
  - Variance = **Count − Calculated** → Eksik / Fazla / Eşit (+ amount)
- **Veresiye:** Partners + Personnel + Student sales (do not add to drawer)
- **Toplam satış:** Cash sales + Veresiye
- Counted end (when saved) becomes the opening for the **next** day when that day is first created

### 5. Reports
Radio-style report types, for example:
- Sales (with payment, product, **price pool**)
- Products / current stock (product + pool)
- Suppliers, customers (veresiye), expenses  

Flow: choose type → fill parameters → **Generate report**.

### 6. Settings (Ayarlar)
- Default markup for goods-receipt suggestions
- Price pools (base price + basket count)
- **Opening cash** — compact control; saving also updates today’s cash-day opening when present

### 7. Dashboard (Özet)
- Day search, revenue / cost / profit
- Payment breakdown
- Expiry & low-stock alerts
- Day reset with stock restore (as in earlier versions)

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

Database: **SQLite** (local file; `*.db` is gitignored).  
EF migrations run on API startup (`Database.Migrate()`).

---

## Requirements

- Windows recommended (desktop batch launchers)
- [.NET SDK](https://dotnet.microsoft.com/download) matching the solution target (modern ASP.NET Core / .NET 10 tooling)
- Browser with camera permission for barcode camera mode
- For HTTPS camera: accept the local self-signed certificate once

---

## Installation

```bash
git clone https://github.com/pmp54zpkpd-hub/CanteenPOS-Barcode-Checkout-Smart-Stock-v3.git
cd CanteenPOS-Barcode-Checkout-Smart-Stock-v3
```

### Option A — Desktop launchers (recommended)

1. Double-click **`Baslat.bat`** (or a desktop shortcut).
2. Wait until the launcher reports the stack is ready.
3. Prefer: `https://127.0.0.1:7159/Pos`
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
| Card | Legacy data only | Not used for new sales |

---

## Cash variance quick reference

| Situation | Label | Color |
|-----------|-------|-------|
| Count &lt; Calculated | **Eksik** (short) | Red text |
| Count &gt; Calculated | **Fazla** (over) | Green text |
| Count = Calculated | **Eşit** | White / lit text |

Formula: **Physical count − Calculated end-of-day**.

---

## Project layout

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

Local-only (not in git): SQLite DB files, HTTPS certificate folders.

---

## Migrating from v1 or v2

1. Keep [v1](https://github.com/pmp54zpkpd-hub/CanteenPOS-Barcode-Checkout-Smart-Stock) and [v2](https://github.com/pmp54zpkpd-hub/CanteenPOS-Barcode-Checkout-Smart-Stock-v2) repos as historical / simpler editions.
2. Clone **this v3 repo** separately — it is a full project, not a branch inside v1/v2.
3. Do **not** casually reuse an older SQLite file unless you understand newer migrations (v3 adds `AppSettings.OpeningCash` and related cash/report refinements).
4. Prefer a fresh DB for evaluation, or back up any existing DB before pointing v3 at it.
5. After first launch, set **opening cash** once under **Ayarlar** if you are not carrying forward a previous counted day.

---

## License

MIT License — free to use, study, and adapt for your own canteen or kiosk automation.

---

## Credits

Built on the operational lessons of **v1** and the management suite of **v2**, refined into a clearer day-end cash and reporting experience while preserving barcode-first checkout.
