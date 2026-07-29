(function () {
  const cart = [];
  let productsById = {};

  const beep = (() => {
    let ctx;
    return () => {
      try {
        ctx = ctx || new (window.AudioContext || window.webkitAudioContext)();
        const o = ctx.createOscillator();
        const g = ctx.createGain();
        o.connect(g);
        g.connect(ctx.destination);
        o.frequency.value = 880;
        g.gain.value = 0.05;
        o.start();
        setTimeout(() => o.stop(), 120);
      } catch { /* ignore */ }
    };
  })();

  function money(n) { return (Number(n) || 0).toFixed(2) + " TL"; }
  function getTotal() { return cart.reduce((s, i) => s + i.quantity * i.unitPrice, 0); }

  function renderCart() {
    const body = document.getElementById("cartBody");
    body.innerHTML = "";
    if (!cart.length) {
      body.innerHTML = `<tr><td colspan="4" class="text-center text-muted py-3">Sepet boş</td></tr>`;
    } else {
      cart.forEach((item, idx) => {
        const name = productsById[item.productId]?.name || `#${item.productId}`;
        const tr = document.createElement("tr");
        tr.innerHTML = `
          <td><div class="fw-semibold">${name}</div><small class="text-muted">${money(item.unitPrice)} / adet</small></td>
          <td>
            <div class="btn-group btn-group-sm">
              <button class="btn btn-outline-secondary cart-qty-btn" data-act="dec" data-i="${idx}">−</button>
              <button class="btn btn-light disabled">${item.quantity}</button>
              <button class="btn btn-outline-secondary cart-qty-btn" data-act="inc" data-i="${idx}">+</button>
            </div>
          </td>
          <td>${money(item.quantity * item.unitPrice)}</td>
          <td><button class="btn btn-sm btn-outline-danger" data-act="rm" data-i="${idx}">Sil</button></td>`;
        body.appendChild(tr);
      });
    }
    document.getElementById("totalAmount").textContent = money(getTotal());
    calcChange();
  }

  function calcChange() {
    const total = getTotal();
    const given = parseFloat(document.getElementById("givenAmount").value) || 0;
    document.getElementById("changeAmount").textContent = money(Math.max(0, given - total));
  }

  function addProduct(product, qty = 1) {
    if (!product) return;
    const existing = cart.find(c => c.productId === product.id);
    if (existing) existing.quantity += qty;
    else cart.push({ productId: product.id, quantity: qty, unitPrice: Number(product.price) || 0 });
    renderCart();
    document.getElementById("lastAdded").textContent = `Eklendi: ${product.name} · ${money(product.price)}`;
  }

  async function resolveProduct(code) {
    code = String(code).trim();
    if (!code) return null;

    // Önce barkod (ID ile çakışmasın)
    const byBc = Object.values(productsById).find(p => p.barcode && String(p.barcode) === code);
    if (byBc) return byBc;

    const list = await KantinApi.get(`/Products?barcode=${encodeURIComponent(code)}`);
    if (list && list.length) {
      // API barkodu bulamazsa ID'ye düşebilir; gerçek barkod eşleşmesini tercih et
      const exact = list.find(p => p.barcode && String(p.barcode) === code) || list[0];
      if (exact.barcode && String(exact.barcode) === code) {
        productsById[exact.id] = exact;
        return exact;
      }
      // Sadece ID ile geldiyse ve kullanıcı sayı girdiyse ID kabul
      if (list.length === 1 && String(list[0].id) === code) {
        productsById[list[0].id] = list[0];
        return list[0];
      }
      if (exact.barcode) {
        productsById[exact.id] = exact;
        return exact;
      }
    }
    return null;
  }

  async function addByCode(code) {
    const product = await resolveProduct(String(code).trim());
    if (!product) {
      alert("Ürün bulunamadı. Önce Giriş’ten barkod + stok kaydı yap.");
      return;
    }
    addProduct(product, 1);
  }

  document.getElementById("cartBody").addEventListener("click", (e) => {
    const btn = e.target.closest("[data-act]");
    if (!btn) return;
    const i = Number(btn.dataset.i);
    const act = btn.dataset.act;
    if (act === "inc") cart[i].quantity += 1;
    if (act === "dec") cart[i].quantity = Math.max(1, cart[i].quantity - 1);
    if (act === "rm") cart.splice(i, 1);
    renderCart();
  });

  document.getElementById("givenAmount").addEventListener("input", calcChange);
  document.getElementById("btnAddManual").addEventListener("click", () => {
    const v = document.getElementById("manualBarcode").value;
    if (!v) return;
    addByCode(v).then(() => { document.getElementById("manualBarcode").value = ""; });
  });
  document.getElementById("manualBarcode").addEventListener("keydown", (e) => {
    if (e.key === "Enter") {
      e.preventDefault();
      document.getElementById("btnAddManual").click();
    }
  });

  async function completeSale(paymentMethod, label) {
    if (!cart.length) { alert("Sepet boş!"); return; }
    const total = getTotal();
    let given = parseFloat(document.getElementById("givenAmount").value) || 0;
    let paymentNote = null;

    if (paymentMethod === 0) {
      if (given <= 0) { alert("Müşterinin verdiği parayı gir."); document.getElementById("givenAmount").focus(); return; }
      if (given < total) { alert("Alınan para yetersiz!"); return; }
    } else {
      paymentNote = (prompt(label + " — kısa açıklama:") || "").trim();
      if (!paymentNote) { alert("Açıklama zorunlu."); return; }
      given = total;
    }

    try {
      const result = await KantinApi.post("/Sales", {
        totalAmount: total,
        givenAmount: given,
        paymentMethod,
        paymentNote,
        saleItems: cart.map(c => ({ productId: c.productId, quantity: c.quantity, unitPrice: c.unitPrice }))
      });
      const change = paymentMethod === 0 ? (given - total) : 0;
      let detail = `\nToplam: ${money(total)}\nÖdeme: ${label}`;
      if (paymentMethod === 0) detail += `\nAlınan: ${money(given)}\nPara üstü: ${money(change)}`;
      else detail += `\nAçıklama: ${paymentNote}`;
      alert((result.Message || result.message || "Satış tamam") + detail);
      cart.length = 0;
      document.getElementById("givenAmount").value = "0";
      renderCart();
      document.getElementById("lastAdded").textContent = "Barkod → ürün + fiyat sepete gelir";
    } catch (err) {
      alert("Satış hatası: " + err.message);
    }
  }

  document.getElementById("btnCash").addEventListener("click", () => completeSale(0, "Nakit"));
  document.getElementById("btnPartners").addEventListener("click", () => completeSale(2, "Ortaklar"));
  document.getElementById("btnPersonnel").addEventListener("click", () => completeSale(3, "Personel"));
  document.getElementById("btnStudent").addEventListener("click", () => completeSale(4, "Öğrenci (ön ödemeli)"));

  const beepScan = () => { try { beep(); } catch { /* ignore */ } };

  if (!window.KantinCamera) {
    const st = document.getElementById("scanStatus");
    if (st) st.textContent = "Kamera scripti yuklenemedi. Ctrl+F5 yap veya Baslat'i bekle.";
    document.getElementById("btnStartCam")?.addEventListener("click", () => {
      alert("Kamera hazir degil. Sayfayi Ctrl+F5 ile yenile.\nAdres: https://127.0.0.1:7159/Pos");
    });
  } else {
    KantinCamera.create({
      elementId: "reader",
      statusEl: document.getElementById("scanStatus"),
      boxEl: document.getElementById("reader"),
      startBtn: document.getElementById("btnStartCam"),
      stopBtn: document.getElementById("btnStopCam"),
      debounceMs: 1500,
      onScan: (text) => {
        beepScan();
        addByCode(text).catch(err => alert(err.message));
      }
    });
  }

  // Ürün önbelleği (hızlı buton yok)
  KantinApi.get("/Products").then(products => {
    products.forEach(p => { productsById[p.id] = p; });
  }).catch(() => {});

  renderCart();
})();
