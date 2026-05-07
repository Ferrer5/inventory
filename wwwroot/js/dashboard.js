// ─────────────────────────────────────────────
// DATE HEADER
// ─────────────────────────────────────────────

const today = new Date();
document.getElementById("current-date").textContent =
  today.toLocaleDateString('en-US', { year: 'numeric', month: 'long', day: 'numeric' });

// ─────────────────────────────────────────────
// STATUS COLORS
// ─────────────────────────────────────────────

const statusColors = {
  defect:      { bg: "#FDF1EF", text: "#B03020" },
  info:        { bg: "#E6F1FB", text: "#185FA5" },
  new:         { bg: "#E3FED7", text: "#639922" },
  borrow:      { bg: "#E6FFF8", text: "#0A7A5A" },
  offline:     { bg: "#ECEDF5", text: "#313552" },
  operational: { bg: "#E3FED7", text: "#639922" },
  good:        { bg: "#E3FED7", text: "#639922" },
  working:     { bg: "#E3FED7", text: "#639922" },
};

function getStatusColor(status) {
  return statusColors[status?.toLowerCase()] ?? { bg: "#F0F0F0", text: "#333" };
}

// ─────────────────────────────────────────────
// HELPER — generic fetch with error fallback
// ─────────────────────────────────────────────

async function apiFetch(url) {
  try {
    const res = await fetch(url);
    if (!res.ok) throw new Error(`HTTP ${res.status}`);
    return await res.json();
  } catch (err) {
    console.error(`Failed to fetch ${url}:`, err);
    return null;
  }
}

async function apiPost(url, body) {
  try {
    const res = await fetch(url, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body)
    });
    if (!res.ok) throw new Error(`HTTP ${res.status}`);
    return await res.json();
  } catch (err) {
    console.error(`Failed to POST ${url}:`, err);
    return null;
  }
}

// ─────────────────────────────────────────────
// 1. STAT CARDS
// ─────────────────────────────────────────────

async function loadStats() {
  const data = await apiFetch('/Dashboard/GetStats');
  if (!data) return;

  document.getElementById('total_peripheral_value').textContent = data.total;
  document.getElementById('operational_value').textContent      = data.operational;
  document.getElementById('non-operational_value').textContent  = data.nonOperational;
  document.getElementById('defect_value').textContent           = data.defectsToday;

  const uptime = data.total > 0
    ? ((data.operational / data.total) * 100).toFixed(1)
    : 0;

  document.getElementById("percentage").textContent = uptime + "%";
}

// ─────────────────────────────────────────────
// 2. ACTIVITY LOG
// ─────────────────────────────────────────────

async function loadActivityLog() {
  const data = await apiFetch('/Dashboard/GetActivityLog');
  if (!data || data.length === 0) return;

  document.getElementById("activity-log-day").textContent  = data[0].day;
  document.getElementById("activity-log-date").textContent = data[0].date;

  const container = document.getElementById("activity-log-data");
  container.innerHTML = "";

  data.forEach(item => {
    const color = getStatusColor(item.status);
    const row   = document.createElement("div");
    row.className = "activity-log-data";
    row.style.cssText = "display:flex; justify-content:space-between; align-items:center;";
    row.innerHTML = `
      <div id="table-hr">
        <div class="activity-log-data-js">
          <span class="activity-log-data-js-time">${item.time}</span>
          <span class="activity-log-data-js-dot"></span>
          <span class="activity-log-data-js-tagunit">${item.unit}</span>
          <span class="activity-log-data-js-line">-</span>
          <span class="activity-log-data-js-tagunit">${item.tag}</span>
        </div>
        <span class="activity-log-data-js-status"
              style="background:${color.bg}; color:${color.text};">
          ${item.status}
        </span>
      </div>
    `;
    container.appendChild(row);
  });
}

// ─────────────────────────────────────────────
// 3. DEFECT REPORT
// ─────────────────────────────────────────────

const dash = '<span style="color:#aaa;font-size:0.75rem">-</span>';

async function loadDefectReport() {
  const tbody = document.getElementById('defect-report-table');
  tbody.innerHTML = `<tr><td colspan="9" style="text-align:center;color:#888;">Loading...</td></tr>`;

  try {
    const res  = await fetch('/Defect/defect-report');
    const data = await res.json();

    if (!data.length) {
      tbody.innerHTML = `<tr><td colspan="9" style="text-align:center;color:#888;">No defect reports found.</td></tr>`;
      return;
    }

    tbody.innerHTML = data.map(row => `
      <tr>
        <td style="text-align:center">${row.unit_no ?? dash}</td>
        <td>${escapeHtml(row.type)}</td>
        <td>${row.tag ? escapeHtml(row.tag) : dash}</td>
        <td>${escapeHtml(row.issue)}</td>
        <td>${row.building ? escapeHtml(row.building) : dash}</td>
        <td>${row.room ? escapeHtml(row.room) : dash}</td>
        <td>${row.date}</td>
        <td>${row.time}</td>
        <td><span class="badge badge-defective">${row.status}</span></td>
      </tr>
    `).join('');

  } catch (err) {
    tbody.innerHTML = `<tr><td colspan="9" style="text-align:center;color:red;">Failed to load defect report.</td></tr>`;
    console.error('Defect report fetch error:', err);
  }
}

function escapeHtml(str) {
  return String(str)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

// ─────────────────────────────────────────────
// 4. ITEM MAPPING
// ─────────────────────────────────────────────

function renderRoomTable(roomKey, items) {
  const tbody = document.getElementById("table-body");
  tbody.innerHTML = "";

  const data = items[roomKey] || [];

  if (data.length === 0) {
    tbody.innerHTML = `<tr><td colspan="4" style="text-align:center; color:#ccc; padding:20px;">No items</td></tr>`;
    return;
  }

  data.forEach(item => {
    const row = document.createElement("tr");
    row.innerHTML = `
      <td>${item.no}</td>
      <td>${item.category}</td>
      <td>${item.tag}</td>
      <td>${item.serial}</td>
    `;
    tbody.appendChild(row);
  });
}

async function loadInventory(buildingId, buildingName) {
  document.getElementById("building-name").textContent = buildingName;

  const data = await apiFetch(`/Dashboard/GetInventory?buildingId=${buildingId}`);
  if (!data) return;

  const header = document.getElementById("item_mapping_header");
  header.innerHTML = "";

  const tabs = [{ key: "all", label: "All" }, ...data.rooms];

  tabs.forEach((tab, index) => {
    const p      = document.createElement("p");
    p.textContent = tab.label;
    p.className   = "room_label";
    if (index === 0) p.classList.add("active-room");
    p.style.cursor = "pointer";

    p.addEventListener("click", () => {
      document.querySelectorAll("#item_mapping_header p").forEach(l => l.classList.remove("active-room"));
      p.classList.add("active-room");
      renderRoomTable(tab.key, data.items);
    });

    header.appendChild(p);
  });

  renderRoomTable("all", data.items);
}

async function loadBuildings() {
  const buildings = await apiFetch('/Dashboard/GetBuildings');
  if (!buildings || buildings.length === 0) return;

  const dropdown = document.getElementById("building-dropdown");
  const arrowBtn = document.querySelector("#item_mapping img:last-child");
  dropdown.innerHTML = "";

  buildings.forEach(building => {
    const option   = document.createElement("p");
    option.textContent = building.name;
    option.addEventListener("click", () => {
      loadInventory(building.id, building.name);
      dropdown.classList.remove("open");
      arrowBtn.classList.remove("flipped");
    });
    dropdown.appendChild(option);
  });

  arrowBtn.addEventListener("click", () => {
    dropdown.classList.toggle("open");
    arrowBtn.classList.toggle("flipped");
  });

  document.addEventListener("click", (e) => {
    if (!document.getElementById("item-mapping-panel").contains(e.target)) {
      dropdown.classList.remove("open");
      arrowBtn.classList.remove("flipped");
    }
  });

  loadInventory(buildings[0].id, buildings[0].name);
}

// ─────────────────────────────────────────────
// 5. BORROW SYSTEM
// ─────────────────────────────────────────────

function renderRequestTable(data) {
  const tbody = document.getElementById("pending_request");
  tbody.innerHTML = "";

  if (!data || data.length === 0) {
    tbody.innerHTML = `<tr><td colspan="3" style="text-align:center;color:#ccc;">No pending requests</td></tr>`;
    return;
  }

  data.forEach(item => {
    const row = document.createElement("tr");
    row.innerHTML = `
      <td>${item.displayName}</td>
      <td>${item.item}</td>
      <td>${item.date}</td>
    `;
    tbody.appendChild(row);
  });
}

function renderReturnTable(data) {
  const tbody = document.getElementById("pending_return");
  tbody.innerHTML = "";

  if (!data || data.length === 0) {
    tbody.innerHTML = `<tr><td colspan="3" style="text-align:center;color:#ccc;">No pending returns</td></tr>`;
    return;
  }

  data.forEach(item => {
    const row = document.createElement("tr");
    row.innerHTML = `
      <td>${item.displayName}</td>
      <td>${item.item}</td>
      <td>${item.date}</td>
    `;
    tbody.appendChild(row);
  });
}

async function loadPendingRequests() {
  const data = await apiFetch('/Dashboard/GetPendingRequests');
  renderRequestTable(data);
}

async function loadPendingReturns() {
  const data = await apiFetch('/Dashboard/GetPendingReturns');
  renderReturnTable(data);
}

// ─────────────────────────────────────────────
// BORROW PANEL TOGGLE
// ─────────────────────────────────────────────

const toggleBtns   = document.querySelectorAll(".toggle-btn");
const requestPanel = document.getElementById("request");
const returnPanel  = document.getElementById("return");
const slider       = document.querySelector("#button-container-swithcher .slider");

returnPanel.style.display = "none";

toggleBtns.forEach((btn, index) => {
  btn.addEventListener("click", () => {
    toggleBtns.forEach(b => b.classList.remove("active"));
    btn.classList.add("active");
    slider.style.transform     = index === 0 ? "translateX(0%)" : "translateX(100%)";
    requestPanel.style.display = index === 0 ? "block" : "none";
    returnPanel.style.display  = index === 0 ? "none"  : "block";
  });
});

// ─────────────────────────────────────────────
// ACTIVITY LOG / DEFECT REPORT TAB TOGGLE
// ─────────────────────────────────────────────

const tabButtons = document.querySelectorAll("#main-content-category button");
const activityEl = document.querySelector(".activity-log");
const defectEl   = document.querySelector(".defect-report");

defectEl.style.display = "none";

tabButtons.forEach(btn => {
  btn.addEventListener("click", () => {
    tabButtons.forEach(b => b.classList.remove("active"));
    btn.classList.add("active");

    if (btn.textContent.trim() === "Activity log") {
      activityEl.style.display = "block";
      defectEl.style.display   = "none";
    } else {
      activityEl.style.display = "none";
      defectEl.style.display   = "block";
      loadDefectReport();
    }
  });
});

// ─────────────────────────────────────────────
// INIT
// ─────────────────────────────────────────────

window.addEventListener("DOMContentLoaded", () => {
  loadStats();
  loadActivityLog();
  loadBuildings();
  loadPendingRequests();
  loadPendingReturns();
});