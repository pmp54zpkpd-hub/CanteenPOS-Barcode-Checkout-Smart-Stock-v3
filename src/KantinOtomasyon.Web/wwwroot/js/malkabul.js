(function () {
  let selectedProduct = null;
  let lastScan = "";
  let lastScanAt = 0;
  let html5QrCode = null;
  let camRunning = false;

  function money(n) { return (Number(n) || 0).toFixed(2) + " TL"; }

  async function refreshSuggestion() {
    const casePrice = parseFloat(document.getElementById("casePrice").value) || 0;
    const qty = parseFloat(document.getElementById("qty").value) || 0;
    if (qty <= 0) return;
    try {
      const s = await KantinApi.get(`/Pricing/suggest?casePrice=${casePrice}&qty=${qty}`);
      document.getElementById("unitCost").textContent = money(s.unitCost);
      document.getElementById("suggestedPrice").textContent = money(s.suggestedSellPrice);
      const sell = document.getElementById("sellPrice");
      if (!sell.dataset.touched) sell.value = Number(s.suggestedSellPrice).toFixed(2);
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
    try {
      const cats = await KantinApi.get("/Categories");
      const sel = document.getElementById("categoryId");
      if (!sel) return;
      sel.innerHTML = cats.map(c =>
        `<option value="${c.id}" ${String(c.id) === String(selectId || cats[0]?.id) ? "selected" : ""}>${c.name}</option>`
      ).join("") || `<option value="1">Genel</option>`;
    } catch { /* ignore */ }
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
      box.innerHTML = `<strong>Önceki alışlar:</strong><br>${lines.join("<br>")}`;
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
      document.getElementById("productInfo").textContent = `Mevcut: ${p.name} · satış ${money(p.price)} — stok adedi ekle`;
      document.getElementById("sellPrice").value = Number(p.price).toFixed(2);
      document.getElementById("sellPrice").dataset.touched = "";
      if (p.categoryId) await loadCategories(p.categoryId);
      await showLastPurchases(p.id);
    } else {
      selectedProduct = null;
      document.getElementById("productId").value = "";
      document.getElementById("productName").value = "";
      document.getElementById("productInfo").textContent = `Yeni barkod: ${code} — aşağıya ürün adını yaz`;
      document.getElementById("sellPrice").value = "";
      document.getElementById("sellPrice").dataset.touched = "";
      document.getElementById("lastPurchaseBox")?.classList.add("d-none");
      document.getElementById("productName").focus();
    }
  }

  async function startCamera() {
    if (camRunning) return;
    const status = document.getElementById("camStatus");
    const box = document.getElementById("intakeReader");
    box.style.minHeight = "240px";

    if (typeof Html5Qrcode === "undefined") {
      status.textContent = "Kamera kütüphanesi yüklenemedi (internet gerekli).";
      return;
    }

    try {
      html5QrCode = new Html5Qrcode("intakeReader");
      await html5QrCode.start(
        { facingMode: "user" },
        { fps: 10, qrbox: { width: 250, height: 150 } },
        (text) => {
          const now = Date.now();
          if (text === lastScan && now - lastScanAt < 1800) return;
          lastScan = text;
          lastScanAt = now;
          selectByCode(text).catch(err => alert(err.message));
        },
        () => {}
      );
      camRunning = true;
      document.getElementById("btnStartCam").classList.add("d-none");
      document.getElementById("btnStopCam").classList.remove("d-none");
      status.textContent = "Kamera açık — barkodu tut";
    } catch (err) {
      console.error(err);
      status.textContent = "Kamera açılamadı: " + (err?.message || err) + " (HTTPS veya localhost gerekir; izni ver)";
      box.style.minHeight = "0";
    }
  }

  async function stopCamera() {
    if (!html5QrCode || !camRunning) return;
    try { await html5QrCode.stop(); await html5QrCode.clear(); } catch { /* ignore */ }
    camRunning = false;
    html5QrCode = null;
    document.getElementById("intakeReader").style.minHeight = "0";
    document.getElementById("btnStartCam").classList.remove("d-none");
    document.getElementById("btnStopCam").classList.add("d-none");
    document.getElementById("camStatus").textContent = "";
  }

  document.getElementById("btnStartCam").addEventListener("click", () => startCamera());
  document.getElementById("btnStopCam").addEventListener("click", () => stopCamera());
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
  document.getElementById("casePrice").addEventListener("input", refreshSuggestion);
  document.getElementById("qty").addEventListener("input", refreshSuggestion);
  document.getElementById("sellPrice").addEventListener("input", () => {
    document.getElementById("sellPrice").dataset.touched = "1";
  });

  document.getElementById("btnSaveIntake").addEventListener("click", async () => {
    const barcode = document.getElementById("productBarcode").value || document.getElementById("barcodeInput").value.trim();
    const name = document.getElementById("productName").value.trim();
    if (!barcode) { alert("Önce barkod okut / yaz."); return; }
    if (!name) { alert("Ürün adı gerekli."); return; }

    const qty = parseFloat(document.getElementById("qty").value) || 0;
    const casePrice = parseFloat(document.getElementById("casePrice").value) || 0;
    if (qty <= 0) { alert("Adet 0'dan büyük olmalı."); return; }
    if (casePrice <= 0) { alert("Toplam alış tutarı 0'dan büyük olmalı (kâr hesabı için)."); return; }

    const unitPurchase = casePrice / qty;
    const sellPrice = parseFloat(document.getElementById("sellPrice").value);
    if (!Number.isFinite(sellPrice) || sellPrice < 0) { alert("Satış fiyatı gir."); return; }

    const exp = document.getElementById("expirationDate").value;
    const supplierName = document.getElementById("supplierName").value.trim();
    if (!supplierName) { alert("Tedarikçi zorunlu (örn: Migros). Geçmişte kimden aldığını görmek için."); return; }

    try {
      let productId = parseInt(document.getElementById("productId").value, 10);
      const categoryId = await resolveCategoryId();

      if (!productId) {
        const created = await KantinApi.post("/Products", {
          name,
          barcode,
          price: sellPrice,
          categoryId,
          isStockTracking: true,
          isQuickSale: false,
          buttonColor: "#198754"
        });
        productId = created.id;
        selectedProduct = created;
        document.getElementById("productId").value = productId;
      } else {
        await KantinApi.put(`/Products/${productId}`, {
          name,
          barcode,
          price: sellPrice,
          categoryId,
          isStockTracking: selectedProduct?.isStockTracking !== false,
          isQuickSale: false,
          isRecipeProduct: !!selectedProduct?.isRecipeProduct,
          buttonColor: selectedProduct?.buttonColor || "#198754"
        });
      }

      const saved = await KantinApi.post("/StockBatches", {
        productId,
        quantity: qty,
        purchasePrice: unitPurchase,
        expirationDate: exp ? new Date(exp).toISOString() : null,
        supplierName,
        overrideSellPrice: sellPrice,
        updateProductPrice: true
      });

      alert(`Kaydedildi.\n${supplierName} · ${casePrice.toFixed(2)} TL toplam · ${qty} adet\nGeçmiş menüsünden her zaman bakabilirsin.`);
      selectedProduct = null;
      document.getElementById("productId").value = "";
      document.getElementById("productBarcode").value = "";
      document.getElementById("barcodeInput").value = "";
      document.getElementById("productName").value = "";
      document.getElementById("productInfo").textContent = "Önce barkodu okut / yaz";
      document.getElementById("lastPurchaseBox")?.classList.add("d-none");
      document.getElementById("casePrice").value = "0";
      document.getElementById("qty").value = "1";
      document.getElementById("expirationDate").value = "";
      document.getElementById("sellPrice").value = "";
      // tedarikçi kalsın — peş peşe aynı yerden alım kolay olsun
      document.getElementById("barcodeInput").focus();
      refreshSuggestion();
      void saved;
    } catch (err) {
      alert("Kayıt hatası: " + err.message);
    }
  });

  loadSuppliers();
  loadCategories();
  refreshSuggestion();
})();
