(function () {
  function pad(n) { return String(Number(n)).padStart(2, "0"); }

  function todayKey() {
    var el = document.querySelector("[data-today-iso]");
    if (el && el.getAttribute("data-today-iso")) return el.getAttribute("data-today-iso");
    var x = new Date();
    return x.getFullYear() + "-" + pad(x.getMonth() + 1) + "-" + pad(x.getDate());
  }

  function toKey(d) {
    if (d == null || d === "") return null;
    var s = String(d).trim();
    var iso = /^(\d{4})-(\d{2})-(\d{2})/.exec(s);
    if (iso) return iso[1] + "-" + iso[2] + "-" + iso[3];
    var tr = /^(\d{1,2})[.\-\/](\d{1,2})[.\-\/](\d{4})$/.exec(s);
    if (tr) return tr[3] + "-" + pad(tr[2]) + "-" + pad(tr[1]);
    return null;
  }

  function formatTr(key) {
    var p = key.split("-");
    return p[2] + "." + p[1] + "." + p[0];
  }

  function moneyNum(n) {
    return (Number(n) || 0).toLocaleString("tr-TR", {
      minimumFractionDigits: 2, maximumFractionDigits: 2
    });
  }

  function setText(id, text) {
    var el = document.getElementById(id);
    if (el) el.textContent = text;
  }

  // variance = sayım − hesaplanan → >0 Fazla, <0 Eksik, 0 Eşit
  function setStatus(variance, hasCounted) {
    var el = document.getElementById("vStatus");
    var amt = document.getElementById("vStatusAmt");
    var tl = document.getElementById("vStatusTl");
    var wrap = document.getElementById("vStatusAmtWrap");
    if (!el || !amt || !tl || !wrap) return;
    el.classList.remove("is-eksik", "is-fazla", "is-esit");
    amt.classList.remove("is-eksik", "is-fazla", "is-esit");
    wrap.classList.remove("is-eksik", "is-fazla", "is-esit");
    if (!hasCounted) {
      el.textContent = "";
      amt.textContent = "";
      tl.textContent = "";
      return;
    }
    var v = Number(variance);
    tl.textContent = "TL";
    if (v === 0) {
      el.textContent = "Eşit";
      el.classList.add("is-esit");
      amt.textContent = "0,00";
      wrap.classList.add("is-esit");
    } else if (v < 0) {
      el.textContent = "Eksik";
      el.classList.add("is-eksik");
      amt.textContent = moneyNum(Math.abs(v));
      amt.classList.add("is-eksik");
      wrap.classList.add("is-eksik");
    } else {
      el.textContent = "Fazla";
      el.classList.add("is-fazla");
      amt.textContent = moneyNum(Math.abs(v));
      amt.classList.add("is-fazla");
      wrap.classList.add("is-fazla");
    }
  }

  function syncHeights() {
    var nakit = document.querySelector(".kasa-cell-nakit .kasa-table");
    var toplam = document.querySelector(".kasa-cell-toplam .kasa-table");
    var veresiye = document.querySelector(".kasa-cell-veresiye .kasa-table");
    var hint = document.querySelector(".kasa-cell-hint .kasa-hint-table");
    if (nakit && toplam) {
      toplam.style.minHeight = "";
      var h1 = nakit.getBoundingClientRect().height;
      if (h1 > 0) toplam.style.minHeight = Math.ceil(h1) + "px";
    }
    if (veresiye && hint) {
      hint.style.minHeight = "";
      var h2 = veresiye.getBoundingClientRect().height;
      if (h2 > 0) hint.style.minHeight = Math.ceil(h2) + "px";
    }
  }

  var selectedDate = todayKey();

  function setHint() {
    var h = document.getElementById("kasaHint");
    if (h) h.textContent = "Gösterilen: " + formatTr(selectedDate) +
      (selectedDate === todayKey() ? " (bugün)" : "");
    var search = document.getElementById("daySearch");
    if (search && document.activeElement !== search) search.value = formatTr(selectedDate);
  }

  async function load() {
    setHint();
    var s = await KantinApi.get("/CashDays?date=" + encodeURIComponent(selectedDate));

    setText("vOpening", moneyNum(s.openingCash));
    setText("vCashSales", moneyNum(s.cashSales));
    setText("vCashSales2", moneyNum(s.cashSales));
    setText("vCashExp", moneyNum(s.cashExpense));
    setText("vEnd", moneyNum(s.endCash));
    setStatus(s.variance, s.countedEndCash != null);

    setText("vPartnersSales", moneyNum(s.partnersSales));
    setText("vPersonnelSales", moneyNum(s.personnelSales));
    setText("vStudentSales", moneyNum(s.studentSales));
    setText("vVeresiye", moneyNum(s.veresiyeSales));
    setText("vVeresiye2", moneyNum(s.veresiyeSales));
    setText("vTotalSales", moneyNum(s.totalSales));

    document.getElementById("inpBank").value = Number(s.bankDeposit || 0).toFixed(2);
    document.getElementById("inpCounted").value =
      s.countedEndCash != null ? Number(s.countedEndCash).toFixed(2) : "";
    requestAnimationFrame(syncHeights);
  }

  function goSearch() {
    var key = toKey(document.getElementById("daySearch").value);
    if (!key) {
      alert("Tarih: 28.07.2026");
      return;
    }
    selectedDate = key;
    load().catch(function (e) { alert(e.message); });
  }

  document.getElementById("btnDaySearch").addEventListener("click", goSearch);
  document.getElementById("daySearch").addEventListener("keydown", function (e) {
    if (e.key === "Enter") { e.preventDefault(); goSearch(); }
  });
  document.getElementById("btnToday").addEventListener("click", function () {
    selectedDate = todayKey();
    load().catch(function (e) { alert(e.message); });
  });
  document.getElementById("btnRefresh").addEventListener("click", function () {
    load().catch(function (e) { alert(e.message); });
  });
  document.getElementById("btnSaveKasa").addEventListener("click", async function () {
    try {
      var countedRaw = document.getElementById("inpCounted").value;
      var body = {
        date: selectedDate,
        bankDeposit: parseFloat(document.getElementById("inpBank").value) || 0
      };
      if (countedRaw !== "" && countedRaw != null) {
        body.countedEndCash = parseFloat(countedRaw) || 0;
      } else {
        body.clearCounted = true;
      }
      await KantinApi.put("/CashDays", body);
      await load();
      alert("Kasa kaydedildi.");
    } catch (err) {
      alert(err.message);
    }
  });

  load().catch(function (e) { alert(e.message); });
  window.addEventListener("resize", syncHeights);
})();
