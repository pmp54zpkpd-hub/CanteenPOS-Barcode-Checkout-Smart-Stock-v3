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

  function money(n) {
    return (Number(n) || 0).toLocaleString("tr-TR", {
      minimumFractionDigits: 2, maximumFractionDigits: 2
    }) + " TL";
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
    document.getElementById("vOpening").textContent = money(s.openingCash);
    document.getElementById("vSales").textContent = money(s.salesTotal);
    document.getElementById("vSalesBreak").textContent =
      "nakit " + money(s.cashSales) +
      (s.cardSales ? (" · kart(eski) " + money(s.cardSales)) : "");
    document.getElementById("vBank").textContent = money(s.bankDeposit);
    document.getElementById("vEnd").textContent = money(s.endCash);
    document.getElementById("vNetEnd").textContent = money(s.netEndCash);
    document.getElementById("vCashExp").textContent = money(s.cashExpense);
    document.getElementById("vPartners").textContent = money(s.partners);
    document.getElementById("vPersonnel").textContent = money(s.personnel);
    document.getElementById("vCounted").textContent =
      s.countedEndCash != null ? money(s.countedEndCash) : "—";
    document.getElementById("vStatus").textContent = s.cashStatus || "—";
    document.getElementById("vNonCashSales").textContent =
      "ortaklar " + money(s.partnersSales) +
      " · personel " + money(s.personnelSales) +
      " · öğrenci " + money(s.studentSales);

    document.getElementById("inpOpening").value = Number(s.openingCash || 0).toFixed(2);
    document.getElementById("inpBank").value = Number(s.bankDeposit || 0).toFixed(2);
    document.getElementById("inpCounted").value =
      s.countedEndCash != null ? Number(s.countedEndCash).toFixed(2) : "";
    document.getElementById("inpNote").value = s.surplusNote || "";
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
        openingCash: parseFloat(document.getElementById("inpOpening").value) || 0,
        bankDeposit: parseFloat(document.getElementById("inpBank").value) || 0,
        surplusNote: document.getElementById("inpNote").value || ""
      };
      if (countedRaw !== "" && countedRaw != null) {
        body.countedEndCash = parseFloat(countedRaw) || 0;
      }
      await KantinApi.put("/CashDays", body);
      await load();
      alert("Kasa kaydedildi.");
    } catch (err) {
      alert(err.message);
    }
  });

  load().catch(function (e) { alert(e.message); });
})();
