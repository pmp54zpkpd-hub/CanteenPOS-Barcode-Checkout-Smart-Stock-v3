(function () {
  let poolMap = {};
  let allProducts = [];

  function money(n) { return (Number(n) || 0).toFixed(2) + " TL"; }
  function dateTr(v) {
    if (!v) return "—";
    return new Date(v).toLocaleDateString("tr-TR");
  }
  function isExpired(v) {
    if (!v) return false;
    const d = new Date(v);
    d.setHours(23, 59, 59, 999);
    return d < new Date();
  }

  function showTab(name) {
    ["Products", "Summary", "Batches"].forEach(t => {
      document.getElementById("panel" + t).classList.toggle("d-none", t !== name);
      document.getElementById("tab" + t).classList.toggle("active", t === name);
    });
  }

  async function loadPools() {
    try {
      const pools = await KantinApi.get("/PricePools");
      poolMap = {};
      const sel = document.getElementById("filterPool");
      if (sel) {
        const cur = sel.value;
        sel.innerHTML = '<option value="">Tüm fiyat havuzları</option>' +
          (pools || []).map(p => {
            poolMap[p.id] = p.name;
            return `<option value="${p.id}">${p.name}</option>`;
          }).join("");
        sel.value = cur || "";
      } else {
        (pools || []).forEach(p => { poolMap[p.id] = p.name; });
      }
    } catch { /* ignore */ }
  }

  function renderProducts(products, stockMap) {
    const filter = document.getElementById("filterPool")?.value || "";
    const body = document.getElementById("productsBody");
    body.innerHTML = "";
    const list = filter
      ? products.filter(p => String(p.pricePoolId || "") === String(filter))
      : products;
    if (!list.length) {
      body.innerHTML = `<tr><td colspan="8" class="text-center text-muted py-4">Ürün yok</td></tr>`;
      return;
    }
    list.forEach(p => {
      const qty = stockMap[p.id] ?? 0;
      const tr = document.createElement("tr");
      const isRecipe = !!p.isRecipeProduct;
      const poolName = p.pricePoolId && poolMap[p.pricePoolId] ? poolMap[p.pricePoolId] : "—";
      tr.innerHTML = `
        <td class="fw-semibold">${p.name}${isRecipe ? ' <span class="badge text-bg-secondary">reçete</span>' : ""}</td>
        <td>${p.barcode || "—"}</td>
        <td>${poolName}</td>
        <td>${p.gramaj || "—"}</td>
        <td style="min-width:8rem">
          <div class="input-group input-group-sm">
            <input type="number" class="form-control" min="0" step="0.01" value="${Number(p.price).toFixed(2)}"
              data-price-id="${p.id}" title="Satış fiyatı" />
            <button type="button" class="btn btn-outline-success" data-save-price="${p.id}">✓</button>
          </div>
        </td>
        <td>${isRecipe ? "—" : Number(qty)}</td>
        <td>
          ${isRecipe ? '<span class="text-muted small">hammadde stok</span>' : `
          <div class="btn-group btn-group-sm">
            <button type="button" class="btn btn-outline-success" data-adj="${p.id}" data-delta="1" title="Stok +1">+</button>
            <button type="button" class="btn btn-outline-success" data-adj="${p.id}" data-delta="10" title="Stok +10">+10</button>
            <button type="button" class="btn btn-outline-warning" data-adj="${p.id}" data-delta="-1" title="Stok -1">−</button>
            <button type="button" class="btn btn-outline-dark" data-adj-custom="${p.id}" title="Özel miktar">…</button>
          </div>`}
        </td>
        <td>
          <button type="button" class="btn btn-sm btn-outline-danger" data-del-product="${p.id}" data-name="${p.name}">Sil</button>
        </td>`;
      body.appendChild(tr);
    });
  }

  let stockMapCache = {};

  async function loadProducts() {
    const [products, summary] = await Promise.all([
      KantinApi.get("/Products"),
      KantinApi.get("/StockBatches/summary")
    ]);
    allProducts = products || [];
    stockMapCache = {};
    summary.forEach(s => { stockMapCache[s.productId] = s.totalQuantity; });
    renderProducts(allProducts, stockMapCache);
  }

  async function savePrice(productId) {
    const inp = document.querySelector(`[data-price-id="${productId}"]`);
    if (!inp) return;
    const price = parseFloat(inp.value);
    if (!Number.isFinite(price) || price < 0) {
      alert("Geçersiz fiyat");
      return;
    }
    const p = allProducts.find(x => x.id === productId);
    if (!p) return;
    await KantinApi.put(`/Products/${productId}`, {
      name: p.name,
      barcode: p.barcode,
      price,
      categoryId: p.categoryId,
      gramaj: p.gramaj || null,
      pricePoolId: p.pricePoolId || null,
      isStockTracking: p.isStockTracking !== false,
      isQuickSale: !!p.isQuickSale,
      isRecipeProduct: !!p.isRecipeProduct,
      buttonColor: p.buttonColor || "#198754"
    });
    p.price = price;
    alert("Fiyat güncellendi.");
  }

  async function loadSummary() {
    const rows = await KantinApi.get("/StockBatches/summary");
    const body = document.getElementById("summaryBody");
    body.innerHTML = "";
    if (!rows.length) {
      body.innerHTML = `<tr><td colspan="5" class="text-center text-muted py-4">Stok boş</td></tr>`;
      return;
    }
    rows.forEach(r => {
      const tr = document.createElement("tr");
      if (Number(r.totalQuantity) < 5) tr.classList.add("table-warning");
      tr.innerHTML = `
        <td class="fw-semibold">${r.productName}</td>
        <td>${Number(r.totalQuantity)}</td>
        <td>${r.batchCount}</td>
        <td>${money(r.avgPurchasePrice)}</td>
        <td>${dateTr(r.nearestExpiry)}</td>`;
      body.appendChild(tr);
    });
  }

  async function loadBatches() {
    const showZero = document.getElementById("chkShowZero").checked;
    const rows = await KantinApi.get(`/StockBatches?onlyActive=${!showZero}`);
    const body = document.getElementById("batchesBody");
    body.innerHTML = "";
    if (!rows.length) {
      body.innerHTML = `<tr><td colspan="8" class="text-center text-muted py-4">Parti yok</td></tr>`;
      return;
    }
    rows.forEach(r => {
      const expired = isExpired(r.expirationDate);
      const tr = document.createElement("tr");
      if (expired) tr.classList.add("table-danger");
      tr.innerHTML = `
        <td>${r.productName}</td>
        <td>${Number(r.quantity)}</td>
        <td>${r.gramaj || "—"}</td>
        <td>${money(r.purchasePrice)}</td>
        <td>${r.supplierName || "—"}</td>
        <td>${dateTr(r.expirationDate)}${expired ? ' <span class="badge text-bg-danger">SKT</span>' : ""}</td>
        <td>${dateTr(r.createdAt)}</td>
        <td><button type="button" class="btn btn-sm btn-outline-danger" data-del-batch="${r.id}">Sil</button></td>`;
      body.appendChild(tr);
    });
  }

  document.getElementById("productsBody").addEventListener("click", async (e) => {
    const saveBtn = e.target.closest("[data-save-price]");
    if (saveBtn) {
      try {
        await savePrice(parseInt(saveBtn.getAttribute("data-save-price"), 10));
      } catch (err) {
        alert(err.message);
      }
      return;
    }

    const adj = e.target.closest("[data-adj]");
    if (adj) {
      const id = parseInt(adj.getAttribute("data-adj"), 10);
      const delta = parseFloat(adj.getAttribute("data-delta"));
      try {
        await KantinApi.post("/StockBatches/adjust", { productId: id, quantityDelta: delta });
        await loadProducts();
        await loadSummary();
      } catch (err) {
        alert(err.message);
      }
      return;
    }

    const custom = e.target.closest("[data-adj-custom]");
    if (custom) {
      const id = parseInt(custom.getAttribute("data-adj-custom"), 10);
      const raw = prompt("Kaç birim ekle? (azaltmak için eksi yaz, örn: -5)", "10");
      if (raw === null) return;
      const delta = parseFloat(raw);
      if (!Number.isFinite(delta) || delta === 0) { alert("Geçersiz miktar"); return; }
      try {
        const res = await KantinApi.post("/StockBatches/adjust", {
          productId: id,
          quantityDelta: delta,
          note: "Elle düzenleme"
        });
        alert(res.message || res.Message || "Tamam");
        await loadProducts();
        await loadSummary();
      } catch (err) {
        alert(err.message);
      }
      return;
    }

    const btn = e.target.closest("[data-del-product]");
    if (!btn) return;
    const id = btn.getAttribute("data-del-product");
    const name = btn.getAttribute("data-name");
    if (!confirm(`"${name}" ürününü silmek istiyor musun? Stok da temizlenir.`)) return;
    try {
      const res = await KantinApi.del(`/Products/${id}`);
      alert(res.message || res.Message || "Silindi");
      await loadProducts();
      await loadSummary();
    } catch (err) {
      alert(err.message);
    }
  });

  document.getElementById("productsBody").addEventListener("keydown", async (e) => {
    if (e.key !== "Enter") return;
    const inp = e.target.closest("[data-price-id]");
    if (!inp) return;
    e.preventDefault();
    try {
      await savePrice(parseInt(inp.getAttribute("data-price-id"), 10));
    } catch (err) {
      alert(err.message);
    }
  });

  document.getElementById("batchesBody").addEventListener("click", async (e) => {
    const btn = e.target.closest("[data-del-batch]");
    if (!btn) return;
    const id = btn.getAttribute("data-del-batch");
    if (!confirm("Bu partiyi sil? (Fire / SKT)")) return;
    try {
      await KantinApi.del(`/StockBatches/${id}`);
      await loadBatches();
      await loadProducts();
      await loadSummary();
    } catch (err) {
      alert(err.message);
    }
  });

  document.getElementById("filterPool")?.addEventListener("change", () => {
    renderProducts(allProducts, stockMapCache);
  });

  document.getElementById("tabProducts").addEventListener("click", () => {
    showTab("Products");
    loadProducts().catch(err => alert(err.message));
  });
  document.getElementById("tabSummary").addEventListener("click", () => {
    showTab("Summary");
    loadSummary().catch(err => alert(err.message));
  });
  document.getElementById("tabBatches").addEventListener("click", () => {
    showTab("Batches");
    loadBatches().catch(err => alert(err.message));
  });
  document.getElementById("chkShowZero").addEventListener("change", () => {
    loadBatches().catch(err => alert(err.message));
  });

  loadPools().then(() => loadProducts()).catch(err => alert("Yüklenemedi: " + err.message));
})();
