(function () {
  var root = document.querySelector("[data-today-iso]");
  var todayTr = root?.getAttribute("data-today-tr") || "";

    var HINTS = {
    sales: "Tarih aralığında satış satırları. Ödeme, ürün veya ürün havuzu ile daraltılabilir.",
    products: "Ürün bazında hazır stok, stoğa eklenen, satılan adet/TL. Ürün havuzu ile filtre.",
    stock: "Şu anki stok durumu (tarih gerekmez). Ürün havuzu ile filtre.",
    suppliers: "Alış / mal girişleri — tedarikçi bazında.",
    customers: "Veresiye satışlar (ortaklar / personel / öğrenci) ve açıklama.",
    expenses: "Harcama kayıtları (kasa / banka / ortaklar / personel)."
  };

  var cache = { products: null, suppliers: null, pools: null };

  function pad(n) { return String(Number(n)).padStart(2, "0"); }

  function money(n) {
    return (Number(n) || 0).toLocaleString("tr-TR", {
      minimumFractionDigits: 2, maximumFractionDigits: 2
    }) + " TL";
  }

  function toIso(d) {
    if (!d) return null;
    var s = String(d).trim();
    var iso = /^(\d{4})-(\d{2})-(\d{2})/.exec(s);
    if (iso) return iso[1] + "-" + iso[2] + "-" + iso[3];
    var tr = /^(\d{1,2})[.\-\/](\d{1,2})[.\-\/](\d{4})$/.exec(s);
    if (tr) return tr[3] + "-" + pad(tr[2]) + "-" + pad(tr[1]);
    return null;
  }

  function selectedType() {
    var el = document.querySelector('input[name="reportType"]:checked');
    return el ? el.value : "sales";
  }

  async function loadProducts() {
    if (cache.products) return cache.products;
    cache.products = await KantinApi.get("/Products");
    return cache.products;
  }
  async function loadSuppliers() {
    if (cache.suppliers) return cache.suppliers;
    cache.suppliers = await KantinApi.get("/Suppliers");
    return cache.suppliers;
  }
  async function loadPools() {
    if (cache.pools) return cache.pools;
    try { cache.pools = await KantinApi.get("/PricePools?onlyActive=true"); }
    catch { cache.pools = []; }
    return cache.pools;
  }

  function row(label, html) {
    return "<tr><th>" + label + "</th><td>" + html + "</td></tr>";
  }

  function inputText(id, ph, val) {
    return '<input type="text" class="form-control form-control-sm" id="' + id +
      '" placeholder="' + (ph || "") + '" value="' + (val || "") + '" />';
  }
  function selectHtml(id, optionsHtml) {
    return '<select class="form-select form-select-sm" id="' + id + '">' + optionsHtml + "</select>";
  }

  async function renderParams() {
    var type = selectedType();
    document.getElementById("typeHint").textContent = HINTS[type] || "";
    var body = document.getElementById("paramBody");
    var html = "";

    if (type !== "stock") {
      html += row("Başlangıç tarihi (gg.aa.yyyy)", inputText("pf_from", "01.07.2026", todayTr));
      html += row("Bitiş tarihi (gg.aa.yyyy)", inputText("pf_to", "30.07.2026", todayTr));
    }

    if (type === "sales" || type === "products" || type === "stock") {
      if (type === "sales") {
        html += row("Ödeme tipi", selectHtml("pf_pay",
          '<option value="">Tümü</option>' +
          '<option value="Cash">Nakit</option>' +
          '<option value="Partners">Ortaklar</option>' +
          '<option value="Personnel">Personel</option>' +
          '<option value="Student">Öğrenci</option>' +
          '<option value="Card">Kart (eski)</option>'));
      }
      var products = await loadProducts();
      html += row("Ürün", selectHtml("pf_product",
        '<option value="">Tümü</option>' +
        (products || []).map(function (p) {
          return '<option value="' + p.id + '">' + p.name + "</option>";
        }).join("")));
      var pools = await loadPools();
      html += row("Ürün havuzu", selectHtml("pf_pool",
        '<option value="">Tümü</option>' +
        (pools || []).map(function (p) {
          return '<option value="' + p.id + '">' + (p.label || p.name) + "</option>";
        }).join("")));
    }

    if (type === "suppliers") {
      var suppliers = await loadSuppliers();
      html += row("Tedarikçi", selectHtml("pf_supplier",
        '<option value="">Tümü</option>' +
        (suppliers || []).map(function (s) {
          return '<option value="' + s.id + '">' + s.name + "</option>";
        }).join("")));
    }

    if (type === "customers") {
      html += row("Veresiye tipi", selectHtml("pf_pay",
        '<option value="">Tümü</option>' +
        '<option value="Partners">Ortaklar</option>' +
        '<option value="Personnel">Personel</option>' +
        '<option value="Student">Öğrenci</option>'));
      html += row("Müşteri / açıklama (içerir)", inputText("pf_note", "İsim veya not", ""));
    }

    if (type === "expenses") {
      html += row("Harcama tipi", selectHtml("pf_pay",
        '<option value="">Tümü</option>' +
        '<option value="Cash">Kasa</option>' +
        '<option value="Bank">Banka</option>' +
        '<option value="Partners">Ortaklar</option>' +
        '<option value="Personnel">Personel</option>'));
    }

    if (!html) html = row("—", "Ek parametre yok");
    body.innerHTML = html;
  }

  function val(id) {
    var el = document.getElementById(id);
    return el ? String(el.value || "").trim() : "";
  }

  function cell(v) {
    if (v == null || v === "") return "—";
    if (typeof v === "number") {
      // Para gibi büyük ondalık alanlar için heuristik değil: adet vs tutar API'den ayrı
      return String(v);
    }
    return String(v);
  }

  function formatCell(key, v) {
    var moneyKeys = {
      unitPrice: 1, lineTotal: 1, soldAmount: 1, sellPrice: 1,
      unitCost: 1, gross: 1, discount: 1, net: 1, total: 1, amount: 1
    };
    if (moneyKeys[key]) return money(v);
    if (typeof v === "number") return Number(v).toLocaleString("tr-TR");
    return cell(v);
  }

  function rowObjectValues(row, columns) {
    // API returns anonymous objects — use Object.values in order
    return Object.values(row);
  }

  function rowObjectKeys(row) {
    return Object.keys(row);
  }

  async function run() {
    var type = selectedType();
    var q = ["type=" + encodeURIComponent(type)];

    if (type !== "stock") {
      var fromIso = toIso(val("pf_from"));
      var toIsoDate = toIso(val("pf_to"));
      if (!fromIso || !toIsoDate) {
        alert("Tarih aralığı: gg.aa.yyyy");
        return;
      }
      q.push("from=" + encodeURIComponent(fromIso));
      q.push("to=" + encodeURIComponent(toIsoDate));
    }

    var pay = val("pf_pay");
    if (pay) {
      if (type === "expenses") q.push("paymentMethod=" + encodeURIComponent(pay));
      else q.push("paymentMethod=" + encodeURIComponent(pay));
    }
    // expenses uses paymentMethod param as expense type in API — mapped as paymentMethod query; fix API to accept expenseType
    if (type === "expenses" && pay) {
      // ReportsController ExpenseReportAsync uses paymentMethod param name from Run() — it's the 6th param paymentMethod
      // For expenses we pass it as paymentMethod in Run which maps to expenseType... looking at Run():
      // ExpenseReportAsync(period, date, from, to, paymentMethod) — yes uses paymentMethod as expense type string. OK.
    }

    var product = val("pf_product");
    if (product) q.push("productId=" + encodeURIComponent(product));
    var supplier = val("pf_supplier");
    if (supplier) q.push("supplierId=" + encodeURIComponent(supplier));
    var pool = val("pf_pool");
    if (pool) q.push("pricePoolId=" + encodeURIComponent(pool));
    var note = val("pf_note");
    if (note) q.push("customerNote=" + encodeURIComponent(note));

    var data = await KantinApi.get("/Reports/run?" + q.join("&"));
    document.getElementById("resultPanel").classList.remove("d-none");
    document.getElementById("resultTitle").textContent = data.title || "Sonuç";
    document.getElementById("reportLabel").textContent = data.label || "";

    var sum = data.summary || {};
    var sumParts = [];
    if (sum.saleCount != null) sumParts.push(sum.saleCount + " satış");
    if (sum.lineCount != null) sumParts.push(sum.lineCount + " satır");
    if (sum.productCount != null) sumParts.push(sum.productCount + " ürün");
    if (sum.batchCount != null) sumParts.push(sum.batchCount + " giriş");
    if (sum.count != null) sumParts.push(sum.count + " kayıt");
    if (sum.total != null) sumParts.push("toplam " + money(sum.total));
    if (sum.soldAmount != null) sumParts.push("satış " + money(sum.soldAmount));
    if (sum.netTotal != null) sumParts.push("net alış " + money(sum.netTotal));
    if (sum.totalQty != null) sumParts.push("stok " + Number(sum.totalQty).toLocaleString("tr-TR"));
    document.getElementById("resultSummary").textContent = sumParts.join(" · ");

    var cols = data.columns || [];
    var head = document.getElementById("resultHead");
    head.innerHTML = "<tr>" + cols.map(function (c) { return "<th>" + c + "</th>"; }).join("") + "</tr>";

    var body = document.getElementById("reportBody");
    body.innerHTML = "";
    var rows = data.rows || [];
    if (!rows.length) {
      body.innerHTML = '<tr><td colspan="' + Math.max(cols.length, 1) +
        '" class="text-center text-muted py-4">Kayıt yok</td></tr>';
      return;
    }

    rows.forEach(function (r) {
      var keys = rowObjectKeys(r);
      var tr = document.createElement("tr");
      tr.innerHTML = keys.map(function (k) {
        return "<td>" + formatCell(k, r[k]) + "</td>";
      }).join("");
      body.appendChild(tr);
    });

    document.getElementById("resultPanel").scrollIntoView({ behavior: "smooth", block: "start" });
  }

  document.querySelectorAll('input[name="reportType"]').forEach(function (r) {
    r.addEventListener("change", function () {
      renderParams().catch(function (e) { alert(e.message); });
    });
  });
  document.getElementById("btnRunReport").addEventListener("click", function () {
    run().catch(function (e) { alert(e.message); });
  });

  renderParams().catch(function (e) { console.warn(e); });
})();
