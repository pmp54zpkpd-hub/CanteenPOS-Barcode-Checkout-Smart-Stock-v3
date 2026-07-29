(function () {
  let selectedDate = toInputDate(new Date());

  function money(n) {
    return (Number(n) || 0).toLocaleString("tr-TR", { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + " TL";
  }

  function toInputDate(d) {
    const x = d instanceof Date ? d : new Date(d);
    const y = x.getFullYear();
    const m = String(x.getMonth() + 1).padStart(2, "0");
    const day = String(x.getDate()).padStart(2, "0");
    return `${y}-${m}-${day}`;
  }

  function parseInputDate(s) {
    const [y, m, d] = String(s).split("-").map(Number);
    return new Date(y, m - 1, d);
  }

  function shiftDay(delta) {
    const d = parseInputDate(selectedDate);
    d.setDate(d.getDate() + delta);
    selectedDate = toInputDate(d);
    document.getElementById("dayPicker").value = selectedDate;
    return loadAll();
  }

  async function loadDays() {
    const days = await KantinApi.get("/Dashboard/days?take=90");
    const list = document.getElementById("daysList");
    list.innerHTML = "";
    if (!days.length) {
      list.innerHTML = `<div class="list-group-item text-muted">Henüz satış günü yok.</div>`;
      return;
    }
    days.forEach(row => {
      const key = toInputDate(row.date);
      const btn = document.createElement("button");
      btn.type = "button";
      btn.className = "list-group-item list-group-item-action day-item text-start" +
        (key === selectedDate ? " active" : "");
      btn.dataset.date = key;
      const label = parseInputDate(key).toLocaleDateString("tr-TR", {
        weekday: "short", day: "numeric", month: "short", year: "numeric"
      });
      btn.innerHTML = `
        <div class="fw-semibold">${label}</div>
        <div class="small text-muted">${row.saleCount} satış · ciro ${money(row.revenue)}</div>
        <div class="small">Kazanç ${money(row.netProfit)}</div>`;
      list.appendChild(btn);
    });
  }

  async function loadSummary() {
    const s = await KantinApi.get(`/Dashboard/summary?date=${encodeURIComponent(selectedDate)}`);
    const d = s.date ? new Date(s.date) : parseInputDate(selectedDate);
    document.getElementById("ozetDate").textContent = d.toLocaleDateString("tr-TR", {
      weekday: "long", year: "numeric", month: "long", day: "numeric"
    }) + (s.isToday ? " (bugün)" : "");
    document.getElementById("ozetSub").textContent =
      `${s.saleCount || 0} satış · nakit ${s.cashCount || 0} · kart ${s.cardCount || 0}`;

    document.getElementById("kpiRevenue").textContent = money(s.revenue);
    document.getElementById("kpiCash").textContent = money(s.cashRevenue);
    document.getElementById("kpiCard").textContent = money(s.cardRevenue);
    document.getElementById("kpiProfit").textContent = money(s.netProfit);
    document.getElementById("kpiCost").textContent = money(s.cost);
    document.getElementById("kpiSaleCount").textContent = `${s.saleCount || 0} satış`;
    document.getElementById("kpiCashCount").textContent = `${s.cashCount || 0} işlem`;
    document.getElementById("kpiCardCount").textContent = `${s.cardCount || 0} işlem`;
    document.getElementById("kpiMargin").textContent = `Marj %${Number(s.marginPercent || 0).toFixed(1)}`;
    document.getElementById("kpiAvg").textContent = `Ort. sepet ${money(s.avgTicket)}`;
    document.getElementById("kpiProfit").style.color =
      (Number(s.netProfit) || 0) >= 0 ? "#0f766e" : "#b91c1c";

    const exp = document.getElementById("expiringList");
    exp.innerHTML = "";
    if (!s.expiringBatches || !s.expiringBatches.length) {
      exp.innerHTML = `<li class="list-group-item text-muted">Kritik SKT yok</li>`;
    } else {
      s.expiringBatches.forEach(b => {
        const li = document.createElement("li");
        li.className = "list-group-item";
        const day = b.expirationDate ? new Date(b.expirationDate).toLocaleDateString("tr-TR") : "-";
        li.innerHTML = `<strong>${b.productName}</strong> — ${b.quantity} adet<br><small class="text-danger">SKT: ${day}</small>`;
        exp.appendChild(li);
      });
    }

    const low = document.getElementById("lowStockList");
    low.innerHTML = "";
    if (!s.lowStock || !s.lowStock.length) {
      low.innerHTML = `<li class="list-group-item text-muted">Düşük stok yok</li>`;
    } else {
      s.lowStock.forEach(b => {
        const li = document.createElement("li");
        li.className = "list-group-item";
        li.innerHTML = `<strong>${b.productName}</strong> — kalan: ${b.totalQty}`;
        low.appendChild(li);
      });
    }
  }

  async function loadAll() {
    document.getElementById("dayPicker").value = selectedDate;
    await Promise.all([loadSummary(), loadDays()]);
  }

  async function reset(method, label) {
    const nice = parseInputDate(selectedDate).toLocaleDateString("tr-TR");
    if (!confirm(`${label}\n\nTarih: ${nice}\nSeçili günün satışları silinir; düşülen stok geri eklenir.`)) return;
    try {
      let path = `/Dashboard/reset/day?date=${encodeURIComponent(selectedDate)}`;
      if (method) path += `&method=${encodeURIComponent(method)}`;
      const res = await KantinApi.post(path, {});
      alert(res.message || res.Message || "Sıfırlandı");
      await loadAll();
    } catch (err) {
      alert(err.message);
    }
  }

  document.getElementById("dayPicker").value = selectedDate;
  document.getElementById("dayPicker").addEventListener("change", () => {
    selectedDate = document.getElementById("dayPicker").value || toInputDate(new Date());
    loadAll().catch(err => alert(err.message));
  });
  document.getElementById("btnPrevDay").addEventListener("click", () => shiftDay(-1).catch(err => alert(err.message)));
  document.getElementById("btnNextDay").addEventListener("click", () => shiftDay(1).catch(err => alert(err.message)));
  document.getElementById("btnToday").addEventListener("click", () => {
    selectedDate = toInputDate(new Date());
    loadAll().catch(err => alert(err.message));
  });
  document.getElementById("btnRefresh").addEventListener("click", () => loadAll().catch(err => alert(err.message)));

  document.getElementById("daysList").addEventListener("click", (e) => {
    const btn = e.target.closest("[data-date]");
    if (!btn) return;
    selectedDate = btn.dataset.date;
    loadAll().catch(err => alert(err.message));
  });

  document.getElementById("btnResetToday").addEventListener("click", () =>
    reset(null, "Seçili günün TÜM satışlarını (ciro + nakit + kart + kazanç) sıfırla?"));
  document.getElementById("btnResetProfit").addEventListener("click", () =>
    reset(null, "Kazanç / ciroyu sıfırlamak için seçili günün tüm satışlarını sil?"));
  document.getElementById("btnResetCost").addEventListener("click", () =>
    reset(null, "Maliyet satışlardan geldiği için seçili günün tüm satışları silinecek."));
  document.getElementById("btnResetCash").addEventListener("click", () =>
    reset("cash", "Seçili günün sadece NAKİT satışlarını sıfırla?"));
  document.getElementById("btnResetCard").addEventListener("click", () =>
    reset("card", "Seçili günün sadece KART satışlarını sıfırla?"));

  loadAll().catch(err => {
    document.getElementById("kpiRevenue").textContent = "Hata";
    alert("Özet yüklenemedi: " + err.message);
  });
})();
