(function () {
  let selectedProductId = null;
  let selectedProductName = "";
  let detailRows = [];

  function money(n) { return (Number(n) || 0).toFixed(2) + " TL"; }
  function dateTimeTr(v) {
    if (!v) return "—";
    const d = new Date(v);
    return d.toLocaleDateString("tr-TR") + " " + d.toLocaleTimeString("tr-TR", { hour: "2-digit", minute: "2-digit" });
  }
  function qtyFmt(n) {
    const x = Number(n) || 0;
    return Number.isInteger(x) ? String(x) : x.toFixed(2);
  }
  function norm(s) {
    return String(s || "").toLocaleLowerCase("tr-TR");
  }

  function showListMobile() {
    document.getElementById("productListCol").classList.remove("d-none");
    document.getElementById("detailCol").classList.add("d-none");
  }
  function showDetailMobile() {
    if (window.matchMedia("(max-width: 991.98px)").matches) {
      document.getElementById("productListCol").classList.add("d-none");
      document.getElementById("detailCol").classList.remove("d-none");
    }
  }

  async function loadCategories() {
    try {
      const cats = await KantinApi.get("/Categories");
      const sel = document.getElementById("categoryFilter");
      const cur = sel.value;
      sel.innerHTML = `<option value="">Tüm kategoriler</option>` +
        cats.map(c => `<option value="${c.id}">${c.name}</option>`).join("");
      sel.value = cur;
    } catch { /* ignore */ }
  }

  async function loadProducts() {
    const q = (document.getElementById("searchQ")?.value || "").trim();
    const cat = document.getElementById("categoryFilter")?.value || "";
    const params = [];
    if (q) params.push(`q=${encodeURIComponent(q)}`);
    if (cat) params.push(`categoryId=${encodeURIComponent(cat)}`);
    const path = "/PriceLogs/products" + (params.length ? `?${params.join("&")}` : "");

    const rows = await KantinApi.get(path);
    const list = document.getElementById("productList");
    const hint = document.getElementById("searchHint");
    const countEl = document.getElementById("resultCount");
    list.innerHTML = "";
    countEl.textContent = rows.length ? `${rows.length} ürün` : "";

    if (q) {
      hint.textContent = `"${q}" için ${rows.length} ürün bulundu (ürün adı / barkod / tedarikçi).`;
    } else {
      hint.textContent = "Ürün adı veya tedarikçi yazıp Ara’ya bas.";
    }

    if (!rows.length) {
      list.innerHTML = `<div class="list-group-item text-muted">${q ? "Sonuç yok. Farklı ürün/tedarikçi dene." : "Kayıt yok. Giriş’ten mal al → burada görünür."}</div>`;
      return;
    }

    let lastCat = null;
    rows.forEach(r => {
      if (r.categoryName !== lastCat) {
        lastCat = r.categoryName;
        const h = document.createElement("div");
        h.className = "list-group-item bg-light small fw-semibold text-uppercase text-muted py-2";
        h.textContent = r.categoryName || "Genel";
        list.appendChild(h);
      }
      const a = document.createElement("button");
      a.type = "button";
      a.className = "list-group-item list-group-item-action text-start" +
        (String(r.productId) === String(selectedProductId) ? " active" : "");
      a.dataset.productId = r.productId;
      a.dataset.productName = r.productName;
      const last = r.lastPurchaseAt
        ? new Date(r.lastPurchaseAt).toLocaleDateString("tr-TR")
        : "—";
      const match = r.matchHint
        ? `<div class="small text-primary">Eşleşen tedarikçi: ${r.matchHint}</div>`
        : "";
      a.innerHTML = `
        <div class="fw-semibold">${r.productName}</div>
        <div class="small opacity-75">${r.productBarcode || "barkodsuz"} · ${r.logCount} kayıt</div>
        <div class="small">Son: ${last} · ${r.lastSupplierName} · ${money(r.lastTotalPaid)}</div>
        ${match}`;
      list.appendChild(a);
    });
  }

  function renderDetailRows(filterText) {
    const body = document.getElementById("logBody");
    body.innerHTML = "";
    const f = norm(filterText);
    const rows = !f
      ? detailRows
      : detailRows.filter(r =>
          norm(r.supplierName).includes(f) ||
          String(r.totalPaid ?? r.purchasePrice).includes(f) ||
          String(r.unitCost).includes(f) ||
          dateTimeTr(r.createdAt).includes(filterText)
        );

    if (!rows.length) {
      body.innerHTML = `<tr><td colspan="6" class="text-center text-muted py-4">Bu filtreye uygun log yok.</td></tr>`;
      return;
    }

    rows.forEach(r => {
      const tr = document.createElement("tr");
      if (f && norm(r.supplierName).includes(f)) tr.classList.add("table-warning");
      tr.innerHTML = `
        <td>${dateTimeTr(r.createdAt)}</td>
        <td class="fw-semibold">${r.supplierName || "—"}</td>
        <td>${qtyFmt(r.quantity)}</td>
        <td>${money(r.unitCost)}</td>
        <td class="fw-semibold">${money(r.totalPaid ?? r.purchasePrice)}</td>
        <td>
          <button type="button" class="btn btn-sm btn-outline-danger" data-del-log="${r.id}">Sil</button>
        </td>`;
      body.appendChild(tr);
    });
  }

  async function loadDetail(productId, productName) {
    selectedProductId = productId;
    selectedProductName = productName || "";
    document.getElementById("detailTitle").textContent = selectedProductName || `Ürün #${productId}`;
    document.getElementById("btnClearProductLogs").classList.remove("d-none");
    document.getElementById("detailFilterWrap").classList.remove("d-none");

    detailRows = await KantinApi.get(`/PriceLogs?productId=${productId}&take=1000`);
    const df = document.getElementById("detailFilter");
    renderDetailRows(df.value);

    showDetailMobile();
    document.querySelectorAll("#productList [data-product-id]").forEach(el => {
      el.classList.toggle("active", String(el.dataset.productId) === String(productId));
    });
  }

  document.getElementById("productList").addEventListener("click", (e) => {
    const btn = e.target.closest("[data-product-id]");
    if (!btn) return;
    document.getElementById("detailFilter").value = "";
    loadDetail(btn.dataset.productId, btn.dataset.productName).catch(err => alert(err.message));
  });

  document.getElementById("detailFilter").addEventListener("input", () => {
    renderDetailRows(document.getElementById("detailFilter").value);
  });

  document.getElementById("logBody").addEventListener("click", async (e) => {
    const btn = e.target.closest("[data-del-log]");
    if (!btn) return;
    if (!confirm("Bu alış kaydını silmek istiyor musun?")) return;
    try {
      await KantinApi.del(`/PriceLogs/${btn.getAttribute("data-del-log")}`);
      if (selectedProductId) await loadDetail(selectedProductId, selectedProductName);
      await loadProducts();
    } catch (err) {
      alert(err.message);
    }
  });

  document.getElementById("btnClearProductLogs").addEventListener("click", async () => {
    if (!selectedProductId) return;
    if (!confirm(`"${selectedProductName}" ürününün TÜM alış logları silinsin mi?`)) return;
    try {
      const res = await KantinApi.del(`/PriceLogs/by-product/${selectedProductId}`);
      alert(res.message || res.Message || "Silindi");
      selectedProductId = null;
      selectedProductName = "";
      detailRows = [];
      document.getElementById("detailTitle").textContent = "Ürün seç";
      document.getElementById("btnClearProductLogs").classList.add("d-none");
      document.getElementById("detailFilterWrap").classList.add("d-none");
      document.getElementById("logBody").innerHTML =
        `<tr><td colspan="6" class="text-center text-muted py-4">Soldan bir ürün seç.</td></tr>`;
      await loadProducts();
      if (window.matchMedia("(max-width: 991.98px)").matches) showListMobile();
    } catch (err) {
      alert(err.message);
    }
  });

  document.getElementById("btnBackList").addEventListener("click", showListMobile);

  function runSearch() {
    loadProducts().catch(err => alert(err.message));
  }

  let t = null;
  document.getElementById("searchQ").addEventListener("input", () => {
    clearTimeout(t);
    t = setTimeout(runSearch, 250);
  });
  document.getElementById("searchQ").addEventListener("keydown", (e) => {
    if (e.key === "Enter") {
      e.preventDefault();
      clearTimeout(t);
      runSearch();
    }
  });
  document.getElementById("btnSearch").addEventListener("click", runSearch);
  document.getElementById("btnClearSearch").addEventListener("click", () => {
    document.getElementById("searchQ").value = "";
    document.getElementById("detailFilter").value = "";
    runSearch();
  });
  document.getElementById("categoryFilter").addEventListener("change", runSearch);
  document.getElementById("btnRefresh").addEventListener("click", () => {
    Promise.all([loadCategories(), loadProducts()]).catch(err => alert(err.message));
  });

  if (window.matchMedia("(max-width: 991.98px)").matches) {
    document.getElementById("detailCol").classList.add("d-none");
  }

  Promise.all([loadCategories(), loadProducts()])
    .catch(err => alert("Geçmiş yüklenemedi: " + err.message));
})();
