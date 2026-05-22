// ── State ─────────────────────────────────────────────────────────────────────
let allTables    = [];
let moveRowId    = null;
let selectedTable = null;

// ── Boot ──────────────────────────────────────────────────────────────────────
document.addEventListener("DOMContentLoaded", () => {
  fetchRows();
  fetchTables();
});

// ── Load rows from DB ─────────────────────────────────────────────────────────
async function fetchRows() {
  try {
    const res  = await fetch("/api/import/rows");
    const rows = await res.json();
    const tbody = document.getElementById("tableBody");
    tbody.innerHTML = "";
    rows.forEach(r => tbody.appendChild(buildRow(r)));
  } catch (e) {
    console.error("fetchRows error", e);
  }
}

document.getElementById("clearBtn").addEventListener("click", async () => {
  if (!confirm("Clear all rows from import table?")) return;

  try {
    const res = await fetch("/api/import/clear", {
      method: "DELETE"
    });

    const result = await res.json();

    if (!res.ok) throw new Error(result.message);

    document.getElementById("tableBody").innerHTML = "";
    alert(result.message);

  } catch (e) {
    alert("Clear failed: " + e.message);
  }
});

// ── Load available target tables ──────────────────────────────────────────────
async function fetchTables() {
  try {
    const res = await fetch("/api/import/tables");
    allTables = await res.json();
  } catch (e) {
    console.error("fetchTables error", e);
  }
}

// ── Build a read-only <tr> ────────────────────────────────────────────────────
function buildRow(r) {
  const tr = document.createElement("tr");
  tr.dataset.id = r.id;
  tr.innerHTML = `
    <td>${esc(r.tag)}</td>
    <td>${esc(r.type)}</td>
    <td>${esc(r.serial_no)}</td>
    <td>${esc(r.status)}</td>
    <td>${esc(r.building)}</td>
    <td>${esc(r.room)}</td>
    <td>${esc(r.from)}</td>
    <td class="action-cell">
      <button class="btn-edit"   onclick="startEdit(this)">Edit</button>
      <button class="btn-move"   onclick="openMove(${r.id})">Move</button>
      <button class="btn-delete" onclick="deleteRow(${r.id}, this)">Delete</button>
    </td>
  `;
  return tr;
}

// ── Inline edit ───────────────────────────────────────────────────────────────
const FIELD_KEYS = ["tag","type","serial_no","status","building","room","from"];

function startEdit(btn) {
  const tr  = btn.closest("tr");
  const tds = tr.querySelectorAll("td:not(.action-cell)");

  tds.forEach((td, i) => {
    td.innerHTML =
      `<input class="inline-edit" data-key="${FIELD_KEYS[i]}" value="${esc(td.textContent.trim())}">`;
  });

  tr.querySelector(".action-cell").innerHTML = `
    <button class="btn-save"        onclick="saveEdit(this)">Save</button>
    <button class="btn-cancel-edit" onclick="fetchRows()">Cancel</button>
  `;
}

async function saveEdit(btn) {
  const tr     = btn.closest("tr");
  const id     = tr.dataset.id;
  const inputs = tr.querySelectorAll("input.inline-edit");
  const body   = {};
  inputs.forEach(inp => { body[inp.dataset.key] = inp.value; });

  try {
    const res = await fetch(`/api/import/rows/${id}`, {
      method:  "PUT",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        tag:      body.tag,
        type:     body.type,
        serialNo: body.serial_no,
        status:   body.status,
        building: body.building,
        room:     body.room,
        from:     body.from
      })
    });
    if (!res.ok) throw new Error((await res.json()).message);
    await fetchRows();
  } catch (e) {
    alert("Save failed: " + e.message);
  }
}

// ── Delete ────────────────────────────────────────────────────────────────────
async function deleteRow(id, btn) {
  if (!confirm("Delete this row from import?")) return;
  try {
    const res = await fetch(`/api/import/rows/${id}`, { method: "DELETE" });
    if (!res.ok) throw new Error((await res.json()).message);
    btn.closest("tr").remove();
  } catch (e) {
    alert("Delete failed: " + e.message);
  }
}

// ── Move modal ────────────────────────────────────────────────────────────────
function openMove(id) {
  moveRowId     = id;
  selectedTable = null;
  document.getElementById("tableSearch").value       = "";
  document.getElementById("tableDropdown").style.display = "none";
  document.getElementById("moveModal").style.display = "flex";
}

document.getElementById("cancelMove").addEventListener("click", () => {
  document.getElementById("moveModal").style.display = "none";
});

// Close modal on overlay click
document.getElementById("moveModal").addEventListener("click", function (e) {
  if (e.target === this) this.style.display = "none";
});

document.getElementById("tableSearch").addEventListener("input", function () {
  const q  = this.value.trim().toLowerCase();
  const ul = document.getElementById("tableDropdown");
  ul.innerHTML = "";
  selectedTable = null;

  if (!q) { ul.style.display = "none"; return; }

  const matches = allTables.filter(t =>
    t.display_name.toLowerCase().includes(q) || t.type.toLowerCase().includes(q)
  );

  matches.forEach(t => {
    const li = document.createElement("li");
    li.textContent = t.display_name;
    li.addEventListener("click", () => {
      selectedTable = t.type;
      document.getElementById("tableSearch").value = t.display_name;
      ul.style.display = "none";
    });
    ul.appendChild(li);
  });

  // Show "create new" option only if typed name has no exact match
  const exactMatch = allTables.some(
    t => t.type.toLowerCase() === q || t.display_name.toLowerCase() === q
  );

  if (!exactMatch) {
    const raw = this.value.trim();
    const li  = document.createElement("li");
    li.className   = "new-opt";
    li.textContent = `+ Create new table "${raw}"`;
    li.addEventListener("click", () => {
      selectedTable = raw;
      document.getElementById("tableSearch").value = raw;
      ul.style.display = "none";
    });
    ul.appendChild(li);
  }

  ul.style.display = "block";
});

document.getElementById("confirmMove").addEventListener("click", async () => {
  const typed  = document.getElementById("tableSearch").value.trim();
  const target = selectedTable || typed;

  if (!target) { alert("Please select or type a table name."); return; }

  try {
    const res    = await fetch(`/api/import/move/${moveRowId}`, {
      method:  "POST",
      headers: { "Content-Type": "application/json" },
      body:    JSON.stringify({ targetTable: target })
    });
    const result = await res.json();
    if (!res.ok) throw new Error(result.message);

    document.getElementById("moveModal").style.display = "none";
    document.querySelector(`tr[data-id="${moveRowId}"]`)?.remove();
    alert(result.message);
    await fetchTables(); // refresh list in case a new table was created
  } catch (e) {
    alert("Move failed: " + e.message);
  }
});

// ── Upload ────────────────────────────────────────────────────────────────────
document.getElementById("uploadBtn").addEventListener("click", () => {
  document.getElementById("csvFile").click();
});

document.getElementById("csvFile").addEventListener("change", async function () {
  const file = this.files[0];
  if (!file) return;

  const formData = new FormData();
  formData.append("file", file);

  try {
    const res = await fetch("/api/import/upload", { method: "POST", body: formData });
    const result = await res.json();
    if (!res.ok) throw new Error(result.message);
    alert("CSV uploaded successfully!");
    await fetchRows();
  } catch (e) {
    alert("Upload failed: " + e.message);
  }
  this.value = ""; // reset so same file can be re-uploaded
});

// ── Util ──────────────────────────────────────────────────────────────────────
function esc(str) {
  return String(str ?? "")
    .replace(/&/g,"&amp;").replace(/</g,"&lt;")
    .replace(/>/g,"&gt;").replace(/"/g,"&quot;");
}
