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
  delete: { bg: "#FDECEA", text: "#D93025" },
  update: { bg: "#E8F0FE", text: "#1A73E8" },
  insert: { bg: "#E6F4EA", text: "#188038" },
  edit:   { bg: "#E8F0FE", text: "#1A73E8" },
  approve: { bg: "#DFF7F4", text: "#115E59" },
  return:{ bg: "#DFF7F4", text: "#115E59" },
  release: { bg: "#DFF7F4", text: "#115E59" }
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

function showStatsUnavailable() {
  [
    'total_peripheral_value',
    'operational_value',
    'non-operational_value',
    'defect_value'
  ].forEach(id => {
    const value = document.getElementById(id);
    value.textContent = 'N/A';
    value.title = 'Unable to load inventory statistics';
  });

  document.getElementById('percentage').textContent = 'N/A';
}

async function loadStats() {
  const data = await apiFetch('/Dashboard/GetStats');
  if (!data) {
    showStatsUnavailable();
    return;
  }

  const stats = {
    total: Number(data.total),
    operational: Number(data.operational),
    nonOperational: Number(data.nonOperational),
    defectsToday: Number(data.defectsToday)
  };

  if (Object.values(stats).some(value => !Number.isFinite(value))) {
    showStatsUnavailable();
    return;
  }

  document.getElementById('total_peripheral_value').textContent = stats.total;
  document.getElementById('operational_value').textContent      = stats.operational;
  document.getElementById('non-operational_value').textContent  = stats.nonOperational;
  document.getElementById('defect_value').textContent           = stats.defectsToday;

  const uptime = stats.total > 0
    ? ((stats.operational / stats.total) * 100).toFixed(1)
    : 0;

  document.getElementById("percentage").textContent = uptime + "%";
}

// ─────────────────────────────────────────────
// 2. ACTIVITY LOG
// ─────────────────────────────────────────────

function formatDescription(description) {
  if (!description) return '';
  // Bold the first word (the tag/name), gray out the rest
  const spaceIndex = description.indexOf(' ');
  if (spaceIndex === -1) return `<strong style="color:#282828;">${description}</strong>`;
  
  const first = description.substring(0, spaceIndex);
  const rest  = description.substring(spaceIndex);
  
  return `<span style="color:#282828;">${first}</span><span style="color:#9ca3af;">${rest}</span>`;
}

async function loadActivityLog() {
  const data = await apiFetch('/Dashboard/GetActivityLog');
  if (!data || data.length === 0) return;

  const container = document.getElementById("activity-log-data");
  container.innerHTML = "";

  let lastDate = null;

  data.forEach(item => {
    // ── Date separator whenever date changes ─────────────────────────────
    if (item.date !== lastDate) {
      lastDate = item.date;
      const sep = document.createElement("div");
      sep.id = "activity-log-header";
      sep.style.cssText = "display:flex; justify-content:center; background:#FFFFFF; padding:5px; font-family:var(--fontp); font-size:13px; color:#000000; border-bottom:1px solid #e8e8e8;";
      sep.innerHTML = `<span>${item.day}</span><span style="margin:0 4px;">-</span><span>${item.date}</span>`;
      container.appendChild(sep);
    }

    // ── Activity row ──────────────────────────────────────────────────────
    const color = getStatusColor(item.action);
    const row   = document.createElement("div");
    row.className = "activity-log-data";
    row.innerHTML = `
      <div id="table-hr">
        <div class="activity-log-data-js">
          <span class="activity-log-data-js-time">${item.time}</span>
          <span class="activity-log-data-js-dot" style="background:${color.text};"></span>
          <span class="activity-log-data-js-tagunit">${formatDescription(item.description)}</span>
        </div>
        <span class="activity-log-data-js-status"
              style="background:${color.bg}; color:${color.text};">
          ${item.action}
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
let defectReportData = [];

function renderDefectReportRows(data) {
  const tbody = document.getElementById('defect-report-table');

  if (!data.length) {
    tbody.innerHTML = `<tr><td colspan="9" style="text-align:center;color:#888;">No defect reports found.</td></tr>`;
    return;
  }

  tbody.innerHTML = data.map(row => `
    <tr>
      <td>${escapeHtml(row.type)}</td>
      <td style="text-align:center">${row.unit_no ?? dash}</td>
      <td>${row.tag ? escapeHtml(row.tag) : dash}</td>
      <td>${escapeHtml(row.issue)}</td>
      <td>${row.building ? escapeHtml(row.building) : dash}</td>
      <td>${row.room ? escapeHtml(row.room) : dash}</td>
      <td>${row.date}</td>
      <td>${row.time}</td>
      <td><span class="badge badge-defective">${row.status}</span></td>
    </tr>
  `).join('');
}

async function loadDefectReport() {
  const tbody = document.getElementById('defect-report-table');
  tbody.innerHTML = `<tr><td colspan="9" style="text-align:center;color:#888;">Loading...</td></tr>`;

  try {
    const res  = await fetch('/Defect/defect-report');
    const data = await res.json();

    defectReportData = data ?? [];
    renderDefectReportRows(defectReportData);

  } catch (err) {
    tbody.innerHTML = `<tr><td colspan="9" style="text-align:center;color:red;">Failed to load defect report.</td></tr>`;
    console.error('Defect report fetch error:', err);
  }
}

document.getElementById('defect-search-input').addEventListener('input', function () {
  const q = this.value.trim().toLowerCase();

  if (!q) { renderDefectReportRows(defectReportData); return; }

  const filtered = defectReportData.filter(row =>
    (row.type     ?? '').toLowerCase().includes(q) ||
    (row.tag      ?? '').toLowerCase().includes(q) ||
    (row.issue    ?? '').toLowerCase().includes(q) ||
    (row.building ?? '').toLowerCase().includes(q) ||
    (row.room     ?? '').toLowerCase().includes(q) ||
    String(row.unit_no ?? '').toLowerCase().includes(q)
  );

  renderDefectReportRows(filtered);
});

function escapeHtml(str) {
  return String(str)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

// ─────────────────────────────────────────────
// 4. BORROW SYSTEM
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
// 5. YEAR & SECTION MANAGER
// ─────────────────────────────────────────────

let yandData        = [];
let pendingDeleteId = null;
let transferTarget  = null; // { id: number|null, name: string, isNew: boolean }

async function loadYands() {
  const data = await apiFetch('/Yand/GetAll');
  yandData = data ?? [];
  renderYandTable();
}

function renderYandTable() {
  const tbody = document.getElementById('yand-tbody');
  if (!yandData.length) {
    tbody.innerHTML = `<tr><td colspan="4" class="yand-empty">No year &amp; sections found.</td></tr>`;
    return;
  }
  tbody.innerHTML = yandData.map((row, i) => `
    <tr>
      <td>${i + 1}</td>
      <td>${escapeHtml(row.yearandsection)}</td>
      <td><span class="yand-count">${row.studentCount}</span></td>
      <td>
        <div class="yand-row-actions">
          <button class="yand-edit-btn" onclick="openEditForm(${row.id}, '${escapeHtml(row.yearandsection).replace(/'/g, "\\'")}')">Edit</button>
          <button class="yand-del-btn"  onclick="openDeleteModal(${row.id})">Delete</button>
        </div>
      </td>
    </tr>
  `).join('');
}

// ── Add / Edit form ──

document.getElementById('yand-add-btn').addEventListener('click', () => {
  document.getElementById('yand-edit-id').value = '';
  document.getElementById('yand-input').value   = '';
  document.getElementById('yand-form').style.display = 'flex';
  document.getElementById('yand-input').focus();
});

function openEditForm(id, name) {
  document.getElementById('yand-edit-id').value = id;
  document.getElementById('yand-input').value   = name;
  document.getElementById('yand-form').style.display = 'flex';
  document.getElementById('yand-input').focus();
}

document.getElementById('yand-cancel-btn').addEventListener('click', closeYandForm);

function closeYandForm() {
  document.getElementById('yand-form').style.display = 'none';
  removeYandErr();
}

document.getElementById('yand-save-btn').addEventListener('click', async () => {
  const id    = document.getElementById('yand-edit-id').value;
  const value = document.getElementById('yand-input').value.trim();

  if (!value) { showYandErr('Please enter a name.'); return; }

  const isEdit = !!id;
  const url    = isEdit ? '/Yand/Edit' : '/Yand/Create';
  const body   = isEdit ? { id: parseInt(id), yearandsection: value }
                        : { yearandsection: value };

  try {
    const res = await fetch(url, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body)
    });

    if (res.status === 409) { showYandErr('Already exists.'); return; }
    if (!res.ok)            { showYandErr('Error saving.'); return; }

    closeYandForm();
    await loadYands();
    showNotification('SUCCESS!', 'Year & Section saved.');
  } catch {
    showYandErr('Request failed.');
  }
});

// ── Delete modal ──

function openDeleteModal(id) {
  pendingDeleteId = id;
  transferTarget  = null;

  const row = yandData.find(r => r.id === id);

  document.getElementById('yand-modal-msg').textContent =
    `You are about to delete "${row?.yearandsection}".` +
    (row?.studentCount > 0
      ? ` ${row.studentCount} student(s) must be transferred before deleting.`
      : ' This section has no students.');

  const transferWrap = document.getElementById('yand-transfer-wrap');

  if (row?.studentCount > 0) {
    document.getElementById('yand-search-input').value = '';
    document.getElementById('yand-search-hint').textContent = '';
    document.getElementById('yand-search-hint').style.color = '#185FA5';
    document.getElementById('yand-search-dropdown').style.display = 'none';
    transferWrap.style.display = 'block';
  } else {
    transferWrap.style.display = 'none';
  }

  document.getElementById('yand-modal-backdrop').style.display = 'flex';
}

function renderSearchDropdown(query) {
  const others   = yandData.filter(r => r.id !== pendingDeleteId);
  const q        = query.trim().toLowerCase();
  const filtered = q ? others.filter(r => r.yearandsection.toLowerCase().includes(q)) : others;
  const dd       = document.getElementById('yand-search-dropdown');

  dd.innerHTML = '';

  filtered.forEach(r => {
    const item = document.createElement('div');
    item.className   = 'yand-dd-item';
    item.textContent = r.yearandsection;
    item.addEventListener('click', () => selectTransferTarget(r.id, r.yearandsection, false));
    dd.appendChild(item);
  });

  // "Create new" when typed text doesn't exactly match any existing
  const exactMatch = others.some(r => r.yearandsection.toLowerCase() === q);
  if (q && !exactMatch) {
    const item = document.createElement('div');
    item.className   = 'yand-dd-item yand-dd-new';
    item.textContent = `+ Create "${query.trim()}"`;
    item.addEventListener('click', () => selectTransferTarget(null, query.trim(), true));
    dd.appendChild(item);
  }

  if (!dd.children.length) {
    dd.innerHTML = `<div class="yand-dd-empty">No sections found.</div>`;
  }

  dd.style.display = 'block';
}

function selectTransferTarget(id, name, isNew) {
  transferTarget = { id, name, isNew };
  document.getElementById('yand-search-input').value      = name;
  document.getElementById('yand-search-dropdown').style.display = 'none';
  document.getElementById('yand-search-hint').style.color = '#185FA5';
  document.getElementById('yand-search-hint').textContent = isNew
    ? `Will create new section "${name}" and transfer students to it.`
    : `Students will be transferred to "${name}".`;
}

document.getElementById('yand-search-input').addEventListener('input', function () {
  transferTarget = null;
  document.getElementById('yand-search-hint').textContent = '';
  renderSearchDropdown(this.value);
});

document.getElementById('yand-search-input').addEventListener('focus', function () {
  renderSearchDropdown(this.value);
});

document.addEventListener('click', function (e) {
  const wrap = document.getElementById('yand-search-wrap');
  if (wrap && !wrap.contains(e.target)) {
    document.getElementById('yand-search-dropdown').style.display = 'none';
  }
});

document.getElementById('yand-cancel-delete').addEventListener('click', () => {
  document.getElementById('yand-modal-backdrop').style.display = 'none';
  pendingDeleteId = null;
  transferTarget  = null;
});

document.getElementById('yand-confirm-delete').addEventListener('click', async () => {
  if (!pendingDeleteId) return;

  const row = yandData.find(r => r.id === pendingDeleteId);

  // students exist but no target chosen yet
  if (row?.studentCount > 0 && !transferTarget) {
    document.getElementById('yand-search-hint').textContent = 'Please select or create a transfer section.';
    document.getElementById('yand-search-hint').style.color = '#D93025';
    return;
  }

  let transferToId = null;

  // create new section first if needed
  if (transferTarget?.isNew) {
    try {
      const res = await fetch('/Yand/Create', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ yearandsection: transferTarget.name })
      });
      if (!res.ok) { showNotification('FAILED!', 'Failed to create new section.'); return; }
      const created = await res.json();
      transferToId  = created.id;
    } catch (err) {
      console.error('Failed to create section:', err);
      showNotification('FAILED!', 'Failed to create new section.');
      return;
    }
  } else if (transferTarget) {
    transferToId = transferTarget.id;
  }

  try {
    const res = await fetch('/Yand/Delete', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ id: pendingDeleteId, transferToId })
    });

    if (!res.ok) { showNotification('FAILED!', 'Failed to delete Year & Section.'); return; }

    document.getElementById('yand-modal-backdrop').style.display = 'none';
    pendingDeleteId = null;
    transferTarget  = null;
    await loadYands();
    showNotification('DELETED!', 'Year & Section was removed.');
  } catch (err) {
    console.error('Failed to delete:', err);
    showNotification('FAILED!', 'Failed to remove Year & Section.');
  }
});

// ── Form helpers ──

function showYandErr(msg) {
  removeYandErr();
  const err = document.createElement('p');
  err.className   = 'yand-err';
  err.textContent = msg;
  document.getElementById('yand-form').after(err);
}

function removeYandErr() {
  document.querySelector('.yand-err')?.remove();
}

// ─────────────────────────────────────────────
// INIT
// ─────────────────────────────────────────────
window.addEventListener("DOMContentLoaded", () => {
  Promise.all([
    loadStats(),
    loadActivityLog(),
    loadYands(),
    loadPendingRequests(),
    loadPendingReturns()
  ]).then(() => {
    hideSkeleton();
  }).catch(() => {
    hideSkeleton();
  }).finally(() => {
    hideSkeleton();
  });
});


function hideSkeleton() {
  const skeleton = document.getElementById('skeleton-overlay');
  if (skeleton) {
    skeleton.style.opacity = '0';
    skeleton.style.transition = 'opacity 0.3s ease';
    setTimeout(() => skeleton.remove(), 300);
  }
}

function showNotification(title, message, duration = 3000) {
  const card = document.createElement('div');
  card.className = 'notification-card';
  card.innerHTML = `
    <span class="corner tl"></span>
    <span class="corner tr"></span>
    <span class="corner bl"></span>
    <span class="corner br"></span>
    <p class="notif-title">${title}</p>
    <hr>
    <p class="notif-message">${message}</p>
  `;

  document.body.appendChild(card);
  repositionNotifs();

  // force reflow then slide in
  requestAnimationFrame(() => {
    requestAnimationFrame(() => card.classList.add('show'));
  });

  function dismiss() {
    card.classList.remove('show');
    card.classList.add('hide');
    card.addEventListener('transitionend', () => {
      card.remove();
      repositionNotifs();
    }, { once: true });
  }

  card.addEventListener('click', dismiss);
  setTimeout(dismiss, duration);
}

function repositionNotifs() {
  const cards = document.querySelectorAll('.notification-card');
  let offset = 70;
  cards.forEach(c => {
    c.style.top = offset + 'px';
    offset += c.offsetHeight + 10;
  });
}
