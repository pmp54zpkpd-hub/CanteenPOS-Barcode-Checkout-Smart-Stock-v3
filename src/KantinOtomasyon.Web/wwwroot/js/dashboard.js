(function () {
  "use strict";

  function pad(n) {
    n = Number(n);
    return (n < 10 ? "0" : "") + n;
  }

  function todayKey() {
    var hero = document.querySelector(".ozet-hero");
    if (hero && hero.getAttribute("data-today-iso")) {
      return hero.getAttribute("data-today-iso");
    }
    var x = new Date();
    return x.getFullYear() + "-" + pad(x.getMonth() + 1) + "-" + pad(x.getDate());
  }

  function toKey(d) {
    if (d == null || d === "") return null;
    if (typeof d === "string") {
      var s = String(d).trim();
      var iso = /^(\d{4})-(\d{2})-(\d{2})/.exec(s);
      if (iso) return iso[1] + "-" + iso[2] + "-" + iso[3];
      var tr = /^(\d{1,2})[.\-\/](\d{1,2})[.\-\/](\d{4})$/.exec(s);
      if (tr) return tr[3] + "-" + pad(tr[2]) + "-" + pad(tr[1]);
      var compact = /^(\d{2})(\d{2})(\d{4})$/.exec(s.replace(/\s/g, ""));
      if (compact) return compact[3] + "-" + compact[2] + "-" + compact[1];
    }
    var x = d instanceof Date ? d : new Date(d);
    if (isNaN(+x)) return null;
    return x.getFullYear() + "-" + pad(x.getMonth() + 1) + "-" + pad(x.getDate());
  }

  function fromKey(key) {
    var p = String(key).split("-");
    return new Date(Number(p[0]), Number(p[1]) - 1, Number(p[2]));
  }

  function formatShort(key) {
    var d = fromKey(key);
    return pad(d.getDate()) + "." + pad(d.getMonth() + 1) + "." + d.getFullYear();
  }

  function formatLong(key, isToday) {
    var text = fromKey(key).toLocaleDateString("tr-TR", {
      weekday: "long",
      day: "numeric",
      month: "long",
      year: "numeric"
    });
    return isToday ? text + " (bugun)" : text;
  }

  function money(n) {
    return (Number(n) || 0).toLocaleString("tr-TR", {
      minimumFractionDigits: 2,
      maximumFractionDigits: 2
    }) + " TL";
  }

  function el(id) {
    return document.getElementById(id);
  }

  var selectedDate = todayKey();
  var loadSeq = 0;

  function setDateUi(key) {
    var k = toKey(key) || todayKey();
    selectedDate = k;
    var hint = el("ozetSelectedHint");
    if (hint) {
      hint.textContent = "Gosterilen: " + formatShort(selectedDate) +
        (selectedDate === todayKey() ? " (bugun)" : "");
    }
    var search = el("daySearch");
    if (search && document.activeElement !== search) {
      search.value = formatShort(selectedDate);
    }
  }

  function renderDays(rows) {
    var list = el("daysList");
    if (!list) return;
    list.innerHTML = "";
    var today = todayKey();
    var data = Array.isArray(rows) ? rows.slice() : [];
    if (!data.some(function (r) { return toKey(r.date) === today; })) {
      data.unshift({ date: today, saleCount: 0, revenue: 0, netProfit: 0 });
    }
    data.forEach(function (row) {
      var key = toKey(row.date);
      if (!key) return;
      var btn = document.createElement("button");
      btn.type = "button";
      btn.className = "list-group-item list-group-item-action day-item text-start" +
        (key === selectedDate ? " active" : "");
      btn.setAttribute("data-date", key);
      var label = fromKey(key).toLocaleDateString("tr-TR", {
        weekday: "short", day: "numeric", month: "short", year: "numeric"
      });
      var tag = key === today ? " · bugun" : "";
      btn.innerHTML =
        '<div class="fw-semibold">' + label + tag + "</div>" +
        '<div class="small text-muted">' + (row.saleCount || 0) + " satis · ciro " + money(row.revenue) + "</div>" +
        '<div class="small">Kazanc ' + money(row.netProfit) + "</div>";
      list.appendChild(btn);
    });
  }

  function fillList(id, rows, htmlFn, emptyText) {
    var box = el(id);
    if (!box) return;
    box.innerHTML = "";
    if (!rows || !rows.length) {
      box.innerHTML = '<li class="list-group-item text-muted">' + emptyText + "</li>";
      return;
    }
    rows.forEach(function (row) {
      var li = document.createElement("li");
      li.className = "list-group-item";
      li.innerHTML = htmlFn(row);
      box.appendChild(li);
    });
  }

  async function apiGet(path, tries) {
    tries = tries || 8;
    var lastErr = null;
    for (var i = 0; i < tries; i++) {
      try {
        return await KantinApi.get(path);
      } catch (err) {
        lastErr = err;
        await new Promise(function (r) { setTimeout(r, 700); });
      }
    }
    throw lastErr || new Error("API yanit vermedi");
  }

  async function loadSummary(seq) {
    var s = await apiGet("/Dashboard/summary?date=" + encodeURIComponent(selectedDate));
    if (seq !== loadSeq) return;
    setDateUi(s.date || selectedDate);
    if (el("ozetTitle")) el("ozetTitle").textContent = formatLong(selectedDate, !!s.isToday);
    if (el("ozetSub")) {
      el("ozetSub").textContent =
        (s.saleCount || 0) + " satis · nakit " + (s.cashCount || 0) +
        " · diger " + (s.otherCount || 0);
    }
    if (el("kpiRevenue")) el("kpiRevenue").textContent = money(s.revenue);
    if (el("kpiCash")) el("kpiCash").textContent = money(s.cashRevenue);
    if (el("kpiProfit")) el("kpiProfit").textContent = money(s.netProfit);
    if (el("kpiCost")) el("kpiCost").textContent = money(s.cost);
    if (el("kpiSaleCount")) el("kpiSaleCount").textContent = (s.saleCount || 0) + " satis";
    if (el("kpiCashCount")) el("kpiCashCount").textContent = (s.cashCount || 0) + " islem";
    var otherTotal = (Number(s.partnersRevenue) || 0) + (Number(s.personnelRevenue) || 0) + (Number(s.studentRevenue) || 0);
    if (el("kpiOther")) el("kpiOther").textContent = money(otherTotal);
    if (el("kpiOtherBreak")) el("kpiOtherBreak").textContent =
      "ortaklar " + money(s.partnersRevenue) +
      " · personel " + money(s.personnelRevenue) +
      " · ogrenci " + money(s.studentRevenue);
    if (el("kpiOtherCount")) el("kpiOtherCount").textContent = (s.otherCount || 0) + " islem";
    if (el("kpiCardLegacy")) {
      var card = Number(s.cardRevenue) || 0;
      el("kpiCardLegacy").textContent = card > 0 ? ("Eski kart: " + money(card)) : "";
    }
    if (el("kpiMargin")) el("kpiMargin").textContent = "Marj %" + Number(s.marginPercent || 0).toFixed(1);
    if (el("kpiAvg")) el("kpiAvg").textContent = "Ort. sepet " + money(s.avgTicket);
    if (el("kpiProfit")) {
      el("kpiProfit").style.color = (Number(s.netProfit) || 0) >= 0 ? "#0f766e" : "#b91c1c";
    }
    fillList("expiringList", s.expiringBatches, function (b) {
      var day = b.expirationDate ? new Date(b.expirationDate).toLocaleDateString("tr-TR") : "-";
      return "<strong>" + (b.productName || "") + "</strong> — " + b.quantity +
        " adet<br><small class=\"text-danger\">SKT: " + day + "</small>";
    }, "Kritik SKT yok");
    fillList("lowStockList", s.lowStock, function (b) {
      return "<strong>" + (b.productName || "") + "</strong> — kalan: " + b.totalQty;
    }, "Dusuk stok yok");
  }

  async function loadDays(seq) {
    var days = await apiGet("/Dashboard/days?take=90");
    if (seq !== loadSeq) return;
    renderDays(days);
  }

  async function loadAll() {
    var seq = ++loadSeq;
    // Once bugunu goster — "yukleniyor"da takilmasin
    renderDays([]);
    var summaryErr = null;
    var daysErr = null;
    try { await loadSummary(seq); } catch (e) { summaryErr = e; }
    if (seq !== loadSeq) return;
    try { await loadDays(seq); } catch (e) { daysErr = e; }
    if (summaryErr || daysErr) {
      var msg = ((summaryErr || daysErr).message) || "Baglanamadi";
      if (el("ozetSub")) el("ozetSub").textContent = msg;
      // Bugun listede kalsin; hata satirini da ekle
      renderDays([]);
      if (daysErr && el("daysList")) {
        var err = document.createElement("div");
        err.className = "list-group-item text-danger small";
        err.textContent = "Liste gecici alinamadi — Yenile’ye bas.";
        el("daysList").appendChild(err);
      }
    }
  }

  function goToSearchDate() {
    var raw = (el("daySearch") && el("daySearch").value) || "";
    var key = toKey(raw);
    if (!key) {
      alert("Tarih formati: 28.07.2026");
      return;
    }
    setDateUi(key);
    loadAll().catch(showErr);
  }

  async function reset(method, label) {
    if (!confirm(label + "\n\nTarih: " + formatShort(selectedDate))) return;
    var path = "/Dashboard/reset/day?date=" + encodeURIComponent(selectedDate);
    if (method) path += "&method=" + encodeURIComponent(method);
    var res = await KantinApi.post(path, {});
    alert(res.message || res.Message || "Sifirlandi");
    await loadAll();
  }

  function on(id, fn) {
    var node = el(id);
    if (node) node.addEventListener("click", fn);
  }

  function showErr(err) {
    if (el("ozetSub")) el("ozetSub").textContent = (err && err.message) || "Yuklenemedi";
    renderDays([]);
    console.error(err);
  }

  setDateUi(todayKey());
  renderDays([]); // aninda bugun satiri

  on("btnToday", function () {
    setDateUi(todayKey());
    loadAll().catch(showErr);
  });
  on("btnRefresh", function () { loadAll().catch(showErr); });
  on("btnDaySearch", function () { goToSearchDate(); });
  if (el("daySearch")) {
    el("daySearch").addEventListener("keydown", function (e) {
      if (e.key === "Enter") {
        e.preventDefault();
        goToSearchDate();
      }
    });
  }
  on("daysList", function (e) {
    var btn = e.target.closest("[data-date]");
    if (!btn) return;
    setDateUi(btn.getAttribute("data-date"));
    loadAll().catch(showErr);
  });
  on("btnResetToday", function () { reset(null, "Tum satislari sifirla?").catch(showErr); });
  on("btnResetProfit", function () { reset(null, "Kazanci sifirla?").catch(showErr); });
  on("btnResetCost", function () { reset(null, "Maliyeti sifirla?").catch(showErr); });
  on("btnResetCash", function () { reset("cash", "Nakiti sifirla?").catch(showErr); });
  // Kart sifirlama kaldirildi — eski kart kayitlari ozet meta'da gorunur

  loadAll().catch(showErr);
})();
