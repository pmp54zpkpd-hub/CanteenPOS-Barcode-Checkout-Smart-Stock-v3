(function () {
  var root = document.querySelector("[data-today-iso]");
  var todayIso = root?.getAttribute("data-today-iso") || "";
  var todayTr = root?.getAttribute("data-today-tr") || "";
  var monthTr = root?.getAttribute("data-month-tr") || "";
  var yearTr = root?.getAttribute("data-year-tr") || "";

  var currentTemplate = null;
  var poolsCache = null;

  var TEMPLATES = {
    "product-day": {
      title: "Ürün — günlük",
      desc: "Seçilen güne ait ürün stok / satış özeti.",
      period: "day",
      fields: [
        { id: "date", label: "Tarih (gg.aa.yyyy)", type: "text", placeholder: "28.07.2026", defaultValue: todayTr, required: true }
      ]
    },
    "product-month": {
      title: "Ürün — aylık",
      desc: "Seçilen aya ait ürün stok / satış özeti.",
      period: "month",
      fields: [
        { id: "date", label: "Ay (aa.yyyy)", type: "text", placeholder: "07.2026", defaultValue: monthTr, required: true }
      ]
    },
    "product-year": {
      title: "Ürün — yıllık",
      desc: "Seçilen yıla ait ürün stok / satış özeti.",
      period: "year",
      fields: [
        { id: "date", label: "Yıl", type: "text", placeholder: "2026", defaultValue: yearTr, required: true }
      ]
    },
    "product-pool": {
      title: "Ürün — fiyat havuzu",
      desc: "Günlük ürün raporu; isteğe bağlı fiyat havuzu filtresi.",
      period: "day",
      fields: [
        { id: "date", label: "Tarih (gg.aa.yyyy)", type: "text", placeholder: "28.07.2026", defaultValue: todayTr, required: true },
        { id: "poolId", label: "Fiyat havuzu", type: "pool", required: false }
      ]
    }
  };

  function pad(n) { return String(Number(n)).padStart(2, "0"); }

  function money(n) {
    return (Number(n) || 0).toLocaleString("tr-TR", {
      minimumFractionDigits: 2, maximumFractionDigits: 2
    }) + " TL";
  }

  function toKey(d, period) {
    if (!d) return null;
    var s = String(d).trim();
    if (period === "year" && /^\d{4}$/.test(s)) return s + "-01-01";
    var iso = /^(\d{4})-(\d{2})-(\d{2})/.exec(s);
    if (iso) return iso[1] + "-" + iso[2] + "-" + iso[3];
    var tr = /^(\d{1,2})[.\-\/](\d{1,2})[.\-\/](\d{4})$/.exec(s);
    if (tr) return tr[3] + "-" + pad(tr[2]) + "-" + pad(tr[1]);
    var my = /^(\d{1,2})[.\-\/](\d{4})$/.exec(s);
    if (my) return my[2] + "-" + pad(my[1]) + "-01";
    if (period === "year" && /^\d{4}$/.test(s)) return s + "-01-01";
    return null;
  }

  function showStep(name) {
    ["Templates", "Params", "Result"].forEach(function (s) {
      var el = document.getElementById("step" + s);
      if (el) el.classList.toggle("d-none", s !== name);
    });
  }

  async function loadPools() {
    if (poolsCache) return poolsCache;
    try {
      poolsCache = await KantinApi.get("/PricePools?onlyActive=true");
    } catch {
      poolsCache = [];
    }
    return poolsCache;
  }

  async function openTemplate(id) {
    currentTemplate = TEMPLATES[id];
    if (!currentTemplate) return;
    document.getElementById("paramTitle").textContent = currentTemplate.title;
    document.getElementById("paramDesc").textContent = currentTemplate.desc;
    var box = document.getElementById("paramFields");
    box.innerHTML = "";

    for (var i = 0; i < currentTemplate.fields.length; i++) {
      var f = currentTemplate.fields[i];
      var col = document.createElement("div");
      col.className = "col-12 col-md-6";
      if (f.type === "pool") {
        var pools = await loadPools();
        var opts = '<option value="">Tümü</option>' +
          (pools || []).map(function (p) {
            return '<option value="' + p.id + '">' + (p.label || p.name) + "</option>";
          }).join("");
        col.innerHTML =
          '<label class="form-label">' + f.label + (f.required ? ' <span class="text-danger">*</span>' : "") + "</label>" +
          '<select class="form-select form-select-lg" id="pf_' + f.id + '">' + opts + "</select>";
      } else {
        col.innerHTML =
          '<label class="form-label">' + f.label + (f.required ? ' <span class="text-danger">*</span>' : "") + "</label>" +
          '<input type="text" class="form-control form-control-lg" id="pf_' + f.id + '" ' +
          'placeholder="' + (f.placeholder || "") + '" value="' + (f.defaultValue || "") + '" />';
      }
      box.appendChild(col);
    }
    showStep("Params");
  }

  async function runReport() {
    if (!currentTemplate) return;
    var dateRaw = document.getElementById("pf_date")?.value || "";
    var key = toKey(dateRaw, currentTemplate.period);
    if (!key) {
      alert(currentTemplate.period === "month" ? "Ay: 07.2026" :
        currentTemplate.period === "year" ? "Yıl: 2026" : "Tarih: 28.07.2026");
      return;
    }
    var poolEl = document.getElementById("pf_poolId");
    var poolId = poolEl && poolEl.value ? String(poolEl.value) : "";

    var data = await KantinApi.get(
      "/Reports/products?period=" + encodeURIComponent(currentTemplate.period) +
      "&date=" + encodeURIComponent(key)
    );

    document.getElementById("resultTitle").textContent = currentTemplate.title;
    document.getElementById("reportLabel").textContent = data.label || "";
    var body = document.getElementById("reportBody");
    body.innerHTML = "";
    var rows = data.rows || [];

    if (poolId) {
      try {
        var products = await KantinApi.get("/Products");
        var ids = {};
        (products || []).forEach(function (p) {
          if (String(p.pricePoolId) === String(poolId)) ids[p.id] = true;
        });
        rows = rows.filter(function (r) { return ids[r.id]; });
      } catch { /* keep unfiltered */ }
    }

    if (!rows.length) {
      body.innerHTML = '<tr><td colspan="6" class="text-center text-muted py-4">Kayıt yok</td></tr>';
    } else {
      rows.forEach(function (r) {
        var tr = document.createElement("tr");
        tr.innerHTML =
          "<td class=\"fw-semibold\">" + (r.name || "—") + "</td>" +
          "<td>" + (r.pricePool || "—") + "</td>" +
          "<td>" + Number(r.readyQty || 0) + "</td>" +
          "<td>" + Number(r.addedQty || 0) + "</td>" +
          "<td>" + Number(r.soldQty || 0) + "</td>" +
          "<td>" + money(r.soldAmount) + "</td>";
        body.appendChild(tr);
      });
    }
    showStep("Result");
  }

  document.getElementById("templateGrid").addEventListener("click", function (e) {
    var btn = e.target.closest("[data-template]");
    if (!btn) return;
    openTemplate(btn.getAttribute("data-template")).catch(function (err) { alert(err.message); });
  });
  document.getElementById("btnBackTemplates").addEventListener("click", function () {
    showStep("Templates");
  });
  document.getElementById("btnBackParams").addEventListener("click", function () {
    showStep("Params");
  });
  document.getElementById("btnNewReport").addEventListener("click", function () {
    showStep("Templates");
  });
  document.getElementById("btnRunReport").addEventListener("click", function () {
    runReport().catch(function (e) { alert(e.message); });
  });
})();
