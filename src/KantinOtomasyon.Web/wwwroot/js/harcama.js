(function () {
  function money(n) {
    return (Number(n) || 0).toLocaleString("tr-TR", { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + " TL";
  }

  function fmtDate(iso) {
    if (!iso) return "—";
    var p = String(iso).slice(0, 10).split("-");
    if (p.length !== 3) return iso;
    return p[2] + "." + p[1] + "." + p[0];
  }

  async function loadList() {
    var q = [];
    var d = document.getElementById("filterDate").value;
    var t = document.getElementById("filterType").value;
    if (d) q.push("date=" + encodeURIComponent(d));
    if (t) q.push("type=" + encodeURIComponent(t));
    var path = "/Expenses" + (q.length ? ("?" + q.join("&")) : "");
    var rows = await KantinApi.get(path);
    var body = document.getElementById("expBody");
    body.innerHTML = "";
    if (!rows.length) {
      body.innerHTML = '<tr><td colspan="5" class="text-center text-muted py-4">Kayıt yok</td></tr>';
      return;
    }
    rows.forEach(function (r) {
      var tr = document.createElement("tr");
      tr.innerHTML =
        "<td>" + fmtDate(r.date) + "</td>" +
        "<td>" + (r.expenseTypeLabel || r.expenseType) + "</td>" +
        "<td>" + (r.description || "—") + "</td>" +
        "<td class=\"fw-semibold\">" + money(r.amount) + "</td>" +
        '<td><button type="button" class="btn btn-sm btn-outline-danger" data-del="' + r.id + '">Sil</button></td>';
      body.appendChild(tr);
    });
  }

  document.getElementById("btnAddExp").addEventListener("click", async function () {
    var amount = parseFloat(document.getElementById("expAmount").value);
    if (!Number.isFinite(amount) || amount <= 0) {
      alert("Tutar gir.");
      return;
    }
    try {
      await KantinApi.post("/Expenses", {
        date: document.getElementById("expDate").value,
        expenseType: document.getElementById("expType").value,
        description: document.getElementById("expDesc").value,
        amount: amount
      });
      document.getElementById("expDesc").value = "";
      document.getElementById("expAmount").value = "";
      await loadList();
    } catch (err) {
      alert(err.message);
    }
  });

  document.getElementById("expBody").addEventListener("click", async function (e) {
    var btn = e.target.closest("[data-del]");
    if (!btn) return;
    if (!confirm("Bu harcamayı sil?")) return;
    try {
      await KantinApi.del("/Expenses/" + btn.getAttribute("data-del"));
      await loadList();
    } catch (err) {
      alert(err.message);
    }
  });

  document.getElementById("btnRefresh").addEventListener("click", function () {
    loadList().catch(function (e) { alert(e.message); });
  });
  document.getElementById("filterDate").addEventListener("change", function () {
    loadList().catch(function (e) { alert(e.message); });
  });
  document.getElementById("filterType").addEventListener("change", function () {
    loadList().catch(function (e) { alert(e.message); });
  });

  loadList().catch(function (e) { alert(e.message); });
})();
