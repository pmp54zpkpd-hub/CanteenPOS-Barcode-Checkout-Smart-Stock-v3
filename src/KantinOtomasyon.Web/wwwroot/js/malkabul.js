(function () {
  let selectedProduct = null;

  function money(n) { return (Number(n) || 0).toFixed(2) + " TL"; }

  function isPackMode() {
    return !!document.getElementById("usePackMode")?.checked;
  }

  function getMarkup() {
    let m = parseFloat(document.getElementById("priceMarkup")?.value);
    if (!Number.isFinite(m) || m <= 0) m = 1.5;
    return m;
  }

  function getPacks() {
    const v = parseFloat(document.getElementById("purchasePacks")?.value);
    return Number.isFinite(v) && v > 0 ? v : 0;
  }

  function getUnitsPerPack() {
    const v = parseFloat(document.getElementById("unitsPerPack")?.value);
    return Number.isFinite(v) && v > 0 ? v : 0;
  }

  function getReadyQty() {
    if (isPackMode()) {
      const packs = getPacks();
      const units = getUnitsPerPack();
      if (packs > 0 && units > 0) return packs * units;
      return 0;
    }
    const v = parseFloat(document.getElementById("readyQtyInput")?.value);
    return Number.isFinite(v) && v > 0 ? v : 0;
  }

  /** API’ye: paket yoksa packs=adet, units=1 */
  function getPacksForSave() {
    if (isPackMode()) return getPacks();
    return getReadyQty();
  }

  function getUnitsForSave() {
    if (isPackMode()) return getUnitsPerPack();
    return 1;
  }

  function getGross() {
    return parseFloat(document.getElementById("casePrice")?.value) || 0;
  }

  function getDiscount() {
    const d = parseFloat(document.getElementById("discountAmount")?.value) || 0;
    return d < 0 ? 0 : d;
  }

  function getNetPurchase() {
    return Math.max(0, getGross() - getDiscount());
  }

  function syncPackUi() {
    const pack = isPackMode();
    document.getElementById("packBox")?.classList.toggle("d-none", !pack);
    document.getElementById("simpleQtyBox")?.classList.toggle("d-none", pack);
  }

  function updateDerivedLabels() {
    const ready = getReadyQty();
    const net = getNetPurchase();
    const elReady = document.getElementById("readyQty");
    if (elReady) elReady.value = ready > 0 ? String(ready) : "—";
    const elNet = document.getElementById("netPurchase");
    if (elNet) elNet.textContent = money(net);

    const sell = parseFloat(document.getElementById("sellPrice")?.value) || 0;
    const planned = document.getElementById("plannedSalesTotal");
    if (planned) planned.textContent = money(ready * sell);

    const markup = getMarkup();
    const unit = ready > 0 ? net / ready : 0;
    const elMargin = document.getElementById("marginCost");
    if (elMargin) elMargin.textContent = money(unit * markup);
  }

  async function loadDefaultMarkup() {
    const el = document.getElementById("priceMarkup");
    if (!el) return;
    try {
      const s = await KantinApi.get("/Settings");
      const m = Number(s.defaultMarkup);
      if (Number.isFinite(m) && m > 0) el.value = String(m);
    } catch { /* keep 1.5 */ }
  }

  async function loadPricePools(preferId) {
    const sel = document.getElementById("pricePoolId");
    if (!sel) return;
    try {
      const pools = await KantinApi.get("/PricePools?onlyActive=true");
      const list = Array.isArray(pools) ? pools : [];
      sel.innerHTML = '<option value="">— Yok —</option>' + list.map(p =>
        `<option value="${p.id}">${p.label || p.name}</option>`
      ).join("");
      if (preferId) sel.value = String(preferId);
    } catch {
      sel.innerHTML = '<option value="">— Yok —</option>';
    }
  }

  async function refreshSuggestion() {
    updateDerivedLabels();
    const ready = getReadyQty();
    const net = getNetPurchase();
    if (ready <= 0) return;
    const markup = getMarkup();
    try {
      const s = await KantinApi.get(
        `/Pricing/suggest?casePrice=${encodeURIComponent(net)}&qty=${encodeURIComponent(ready)}&markup=${encodeURIComponent(markup)}`
      );
      document.getElementById("unitCost").textContent = money(s.unitCost);
      document.getElementById("suggestedPrice").textContent = money(s.suggestedSellPrice);
      const marginEl = document.getElementById("marginCost");
      if (marginEl) marginEl.textContent = money(s.rawSellPrice ?? (s.unitCost * markup));
      const sell = document.getElementById("sellPrice");
      if (!sell.dataset.touched) sell.value = Number(s.suggestedSellPrice).toFixed(2);
      updateDerivedLabels();
    } catch (err) { console.warn(err); }
  }

  async function loadSuppliers() {
    try {
      const suppliers = await KantinApi.get("/Suppliers");
      document.getElementById("supplierList").innerHTML =
        suppliers.map(s => `<option value="${s.name}"></option>`).join("");
    } catch { /* ignore */ }
  }

  async function loadCategories(selectId) {
    const sel = document.getElementById("categoryId");
    const hint = document.getElementById("categoryHint");
    if (!sel) return;
    try {
      const cats = await KantinApi.get("/Categories");
      const list = Array.isArray(cats) ? cats : [];
      if (!list.length) {
        sel.innerHTML = `<option value="1">Genel</option>`;
        return;
      }
      const prefer = selectId || list[0].id;
      sel.innerHTML = list.map(c =>
        `<option value="${c.id}" ${String(c.id) === String(prefer) ? "selected" : ""}>${c.name}</option>`
      ).join("");
      if (hint) hint.textContent = "";
    } catch {
      sel.innerHTML = `<option value="1">Genel</option>`;
    }
  }

  async function resolveCategoryId() {
    const newName = (document.getElementById("categoryNew")?.value || "").trim();
    if (newName) {
      const created = await KantinApi.post("/Categories", { name: newName });
      document.getElementById("categoryNew").value = "";
      await loadCategories(created.id);
      return created.id;
    }
    return parseInt(document.getElementById("categoryId")?.value, 10) || 1;
  }

  async function findProduct(code) {
    const list = await KantinApi.get(`/Products?barcode=${encodeURIComponent(code)}`);
    if (list && list.length) return list[0];
    const id = parseInt(code, 10);
    if (!Number.isNaN(id)) {
      try { return await KantinApi.get(`/Products/${id}`); } catch { /* ignore */ }
    }
    return null;
  }

  async function showLastPurchases(productId) {
    const box = document.getElementById("lastPurchaseBox");
    if (!box || !productId) {
      if (box) box.classList.add("d-none");
      return;
    }
    try {
      const logs = await KantinApi.get(`/PriceLogs?productId=${productId}&take=5`);
      if (!logs.length) {
        box.classList.add("d-none");
        return;
      }
      const lines = logs.map(l => {
        const d = new Date(l.createdAt).toLocaleDateString("tr-TR");
        const total = Number(l.totalPaid ?? l.purchasePrice).toFixed(2);
        return `${d} · ${l.supplierName || "—"} · ${total} TL`;
      });
      box.innerHTML = `<strong>Önceki alışlar:</strong> ${lines.join(" · ")}`;
      box.classList.remove("d-none");
    } catch {
      box.classList.add("d-none");
    }
  }

  async function selectByCode(code) {
    code = String(code).trim();
    if (!code) return;

    document.getElementById("productBarcode").value = code;
    document.getElementById("barcodeInput").value = code;

    const p = await findProduct(code);
    if (p) {
      selectedProduct = p;
      document.getElementById("productId").value = p.id;
      document.getElementById("productName").value = p.name || "";
      document.getElementById("productInfo").textContent = `Mevcut: ${p.name} · satış ${money(p.price)}`;
      document.getElementById("sellPrice").value = Number(p.price).toFixed(2);
      document.getElementById("sellPrice").dataset.touched = "";
      document.getElementById("gramaj").value = p.gramaj || "";
      if (p.categoryId) await loadCategories(p.categoryId);
      await loadPricePools(p.pricePoolId || "");
      await showLastPurchases(p.id);
      updateDerivedLabels();
    } else {
      selectedProduct = null;
      document.getElementById("productId").value = "";
      document.getElementById("productName").value = "";
      document.getElementById("productInfo").textContent = `Yeni barkod: ${code} — ürün adını yaz`;
      document.getElementById("sellPrice").value = "";
      document.getElementById("sellPrice").dataset.touched = "";
      document.getElementById("gramaj").value = "";
      document.getElementById("lastPurchaseBox")?.classList.add("d-none");
      await loadPricePools();
      document.getElementById("productName").focus();
    }
  }

  if (!window.KantinCamera) {
    const st = document.getElementById("camStatus");
    if (st) st.textContent = "Kamera scripti yuklenemedi. Ctrl+F5 yap.";
    document.getElementById("btnStartCam")?.addEventListener("click", () => {
      alert("Kamera hazir degil. Ctrl+F5 ile yenile.\nAdres: https://127.0.0.1:7159/MalKabul");
    });
  } else {
    KantinCamera.create({
      elementId: "intakeReader",
      statusEl: document.getElementById("camStatus"),
      boxEl: document.getElementById("intakeReader"),
      startBtn: document.getElementById("btnStartCam"),
      stopBtn: document.getElementById("btnStopCam"),
      debounceMs: 1800,
      onScan: (text) => {
        selectByCode(text).catch(err => alert(err.message));
      }
    });
  }

  document.getElementById("btnFindProduct").addEventListener("click", () => {
    const v = document.getElementById("barcodeInput").value;
    if (v) selectByCode(v).catch(err => alert(err.message));
  });
  document.getElementById("barcodeInput").addEventListener("keydown", (e) => {
    if (e.key === "Enter") {
      e.preventDefault();
      document.getElementById("btnFindProduct").click();
    }
  });

  document.getElementById("usePackMode")?.addEventListener("change", () => {
    syncPackUi();
    refreshSuggestion();
  });

  ["casePrice", "purchasePacks", "unitsPerPack", "discountAmount", "readyQtyInput"].forEach(id => {
    document.getElementById(id)?.addEventListener("input", refreshSuggestion);
  });
  document.getElementById("priceMarkup")?.addEventListener("input", () => {
    const sell = document.getElementById("sellPrice");
    if (sell) sell.dataset.touched = "";
    refreshSuggestion();
  });
  document.getElementById("sellPrice").addEventListener("input", () => {
    document.getElementById("sellPrice").dataset.touched = "1";
    updateDerivedLabels();
  });

  document.getElementById("btnSaveIntake").addEventListener("click", async () => {
    const barcode = document.getElementById("productBarcode").value || document.getElementById("barcodeInput").value.trim();
    const name = document.getElementById("productName").value.trim();
    if (!barcode) { alert("Önce barkod okut / yaz."); return; }
    if (!name) { alert("Ürün adı gerekli."); return; }

    if (isPackMode()) {
      if (getPacks() <= 0) { alert("Alış paket 0'dan büyük olmalı."); return; }
      if (getUnitsPerPack() <= 0) { alert("1 paketten birim 0'dan büyük olmalı."); return; }
    }

    const packs = getPacksForSave();
    const units = getUnitsForSave();
    const ready = getReadyQty();
    const gross = getGross();
    const discount = getDiscount();
    const net = getNetPurchase();

    if (ready <= 0) { alert("Stoğa giren adet 0'dan büyük olmalı."); return; }
    if (gross <= 0) { alert("Toplam alış tutarı 0'dan büyük olmalı."); return; }
    if (discount > gross) { alert("İndirim toplam alıştan büyük olamaz."); return; }
    if (net <= 0) { alert("İndirim sonrası alış 0'dan büyük olmalı."); return; }

    const unitPurchase = net / ready;
    const sellPrice = parseFloat(document.getElementById("sellPrice").value);
    if (!Number.isFinite(sellPrice) || sellPrice < 0) { alert("Satış fiyatı gir."); return; }

    const exp = document.getElementById("expirationDate").value;
    const gramaj = (document.getElementById("gramaj")?.value || "").trim();
    const supplierName = document.getElementById("supplierName").value.trim();
    if (!supplierName) { alert("Tedarikçi zorunlu (örn: Migros)."); return; }

    const poolRaw = document.getElementById("pricePoolId")?.value;
    const pricePoolId = poolRaw ? parseInt(poolRaw, 10) : null;

    try {
      let productId = parseInt(document.getElementById("productId").value, 10);
      const categoryId = await resolveCategoryId();

      const productBody = {
        name,
        barcode,
        price: sellPrice,
        categoryId,
        gramaj: gramaj || null,
        pricePoolId: pricePoolId || null,
        isStockTracking: true,
        isQuickSale: false,
        buttonColor: "#198754"
      };

      if (!productId) {
        const created = await KantinApi.post("/Products", productBody);
        productId = created.id;
        selectedProduct = created;
        document.getElementById("productId").value = productId;
      } else {
        await KantinApi.put(`/Products/${productId}`, {
          ...productBody,
          gramaj: gramaj || selectedProduct?.gramaj || null,
          isStockTracking: selectedProduct?.isStockTracking !== false,
          isRecipeProduct: !!selectedProduct?.isRecipeProduct,
          buttonColor: selectedProduct?.buttonColor || "#198754"
        });
      }

      const saved = await KantinApi.post("/StockBatches", {
        productId,
        quantity: ready,
        purchasePrice: unitPurchase,
        expirationDate: exp ? new Date(exp).toISOString() : null,
        supplierName,
        overrideSellPrice: sellPrice,
        updateProductPrice: true,
        gramaj: gramaj || null,
        purchasePacks: packs,
        unitsPerPack: units,
        grossPurchaseTotal: gross,
        discountAmount: discount,
        pricePoolId: pricePoolId || null
      });

      alert(`Kaydedildi.\n${supplierName} · net ${net.toFixed(2)} TL · ${ready} adet`);
      selectedProduct = null;
      document.getElementById("productId").value = "";
      document.getElementById("productBarcode").value = "";
      document.getElementById("barcodeInput").value = "";
      document.getElementById("productName").value = "";
      document.getElementById("productInfo").textContent = "Önce barkodu okut / yaz";
      document.getElementById("lastPurchaseBox")?.classList.add("d-none");
      document.getElementById("casePrice").value = "0";
      document.getElementById("discountAmount").value = "0";
      document.getElementById("purchasePacks").value = "1";
      document.getElementById("unitsPerPack").value = "1";
      document.getElementById("readyQtyInput").value = "1";
      document.getElementById("usePackMode").checked = false;
      syncPackUi();
      document.getElementById("expirationDate").value = "";
      document.getElementById("sellPrice").value = "";
      document.getElementById("gramaj").value = "";
      document.getElementById("barcodeInput").focus();
      refreshSuggestion();
      void saved;
    } catch (err) {
      alert("Kayıt hatası: " + err.message);
    }
  });

  syncPackUi();
  loadDefaultMarkup().then(refreshSuggestion);
  loadSuppliers();
  loadCategories();
  loadPricePools();
  refreshSuggestion();
})();
