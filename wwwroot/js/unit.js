// ── Column order ──────────────────────────────────────────────────────────────
const COLUMNS     = ['pcSet', 'monitor', 'keyboard', 'mouse', 'lan', 'avr', 'hdmi', 'powercord', 'room', 'building', 'status'];
const LOCKED_COLS = ['pcSet', 'room', 'building', 'status'];

// ── Runtime state ─────────────────────────────────────────────────────────────
let units         = [];   // populated by loadUnits()
let editMode      = false;
let pulloutMode   = false;
let activeCell    = null;
const pulledOut   = {};   // key: "rowIdx:col"  value: original tag string

// ── DOM refs ──────────────────────────────────────────────────────────────────
const tbody       = document.querySelector('table.units tbody');
const editGridBtn = document.getElementById('edit-grid-btn');
const pullOutBtn  = document.getElementById('pull-out-btn');
const searchInput = document.getElementById('searchInput');

// ── Helpers ───────────────────────────────────────────────────────────────────
function isPulledOut(rowIdx, col) {
  return Object.prototype.hasOwnProperty.call(pulledOut, `${rowIdx}:${col}`);
}

// Build cell text + status dot
function makeCellContent(val, status) {
  const frag = document.createDocumentFragment();
  frag.appendChild(document.createTextNode(val));
  const dot = document.createElement('span');
  dot.className = `status-dot ${status ? status.toLowerCase() : 'missing'}`;
  frag.appendChild(dot);
  return frag;
}

function makePlusIcon(rowIdx, col) {
  const span = document.createElement('span');
  span.className = 'plus-icon';
  span.textContent = '+';
  if (!editMode && !pulloutMode) {
    span.classList.add('clickable');
    span.addEventListener('click', e => {
      e.stopPropagation();
      openEditCell(span.closest('td'), rowIdx, col);
    });
  }
  return span;
}

// ── Map API row → local unit object ───────────────────────────────────────────
function apiRowToUnit(u) {
  return {
    id:               u.id,
    pcSet:            u.pc_set            ?? '',
    monitor:          u.monitor           ?? '',
    monitorStatus:    u.monitor_status    ?? '',
    keyboard:         u.keyboard          ?? '',
    keyboardStatus:   u.keyboard_status   ?? '',
    mouse:            u.mouse             ?? '',
    mouseStatus:      u.mouse_status      ?? '',
    lan:              u.lan               ?? '',
    lanStatus:        u.lan_status        ?? '',
    avr:              u.avr               ?? '',
    avrStatus:        u.avr_status        ?? '',
    hdmi:             u.hdmi              ?? '',
    hdmiStatus:       u.hdmi_status       ?? '',
    powercord:        u.powercord         ?? '',
    powercordStatus:  u.powercord_status  ?? '',
    room:             u.room              ?? '',
    building:         u.building          ?? '',
    status:           u.status            ?? '',
  };
}

// Return the status field for a given column
function colStatus(unit, col) {
  const map = {
    monitor:   unit.monitorStatus,
    keyboard:  unit.keyboardStatus,
    mouse:     unit.mouseStatus,
    lan:       unit.lanStatus,
    avr:       unit.avrStatus,
    hdmi:      unit.hdmiStatus,
    powercord: unit.powercordStatus,
  };
  return map[col] ?? '';
}

// ── Status dropdown ───────────────────────────────────────────────────────────
const STATUS_OPTIONS = ['', 'Active', 'Inactive', 'Defect', 'Stored'];

function applyStatusColor(select) {
  // Remove all status classes first
  select.classList.remove('status--active', 'status--inactive', 'status--defect', 'status--stored');
  if (select.value) {
    select.classList.add(`status--${select.value.toLowerCase()}`);
  }
}

function makeStatusDropdown(rowIdx, currentValue) {
  const select = document.createElement('select');
  select.style.cssText = `
    border: 1.5px solid #e5e7eb;
    border-radius: 999px;
    padding: 2px 8px;
    font-size: 11px;
    font-family: inherit;
    font-weight: 600;
    cursor: pointer;
    outline: none;
    width: auto;
    transition: border-color 0.15s;
  `;

  STATUS_OPTIONS.forEach(opt => {
    const option = document.createElement('option');
    option.value = opt;
    option.textContent = opt || '— select —';
    if ((currentValue || '') === opt) option.selected = true;
    select.appendChild(option);
  });

  applyStatusColor(select);

  select.addEventListener('change', async () => {
    units[rowIdx]['status'] = select.value;
    applyStatusColor(select);

    await fetch('/api/unit/update', {
      method:  'POST',
      headers: { 'Content-Type': 'application/json' },
      body:    JSON.stringify({
        unitId: units[rowIdx].id,
        column: 'status',
        value:  select.value,
      }),
    });
  });

  select.addEventListener('focus', () => {
    select.style.borderColor = '#4285f4';
  });
  select.addEventListener('blur', () => {
    select.style.borderColor = '#e5e7eb';
  });

  return select;
}

// ── Render ────────────────────────────────────────────────────────────────────
function renderTable(filter = '') {
  tbody.innerHTML = '';
  const q = filter.toLowerCase();

  units.forEach((row, rowIdx) => {
    const matches = COLUMNS.some(c => (row[c] || '').toLowerCase().includes(q));
    if (q && !matches) return;

    const tr = document.createElement('tr');
    tr.dataset.unitId  = row.id;
    tr.dataset.rowIdx  = rowIdx;

    COLUMNS.forEach(col => {
      const td = document.createElement('td');
      td.dataset.col    = col;
      td.dataset.rowIdx = rowIdx;

      const locked = LOCKED_COLS.includes(col);
      const pulled  = !locked && isPulledOut(rowIdx, col);
      const hasVal  = !!(row[col]);

      // Status column — always render dropdown regardless of value
      if (col === 'status') {
        td.style.overflow = 'visible';
        td.appendChild(makeStatusDropdown(rowIdx, row[col]));

      } else if (!locked && (pulled || !hasVal)) {
        td.classList.add('empty-cell');
        if (pulled) td.classList.add('pulled-out');
        td.appendChild(makePlusIcon(rowIdx, col));

      } else {
        if (col === 'pcSet') {
          td.textContent      = row[col];
          td.style.fontWeight = '500';
        } else if (col === 'room' || col === 'building') {
          td.textContent = row[col];
        } else {
          td.appendChild(makeCellContent(row[col], colStatus(row, col)));
        }

        if (!locked) {
          if (editMode) {
            td.setAttribute('draggable', 'true');
            td.classList.add('draggable');
            td.addEventListener('click', () => openEditCell(td, rowIdx, col));
            td.addEventListener('mousedown', () => { td.style.cursor = ''; });
            td.addEventListener('mouseup',   () => { td.style.cursor = ''; });
          } else if (pulloutMode) {
            td.classList.add('pullout-mode');
            td.addEventListener('click', () => doPullOut(rowIdx, col));
          }
        }
      }

      tr.appendChild(td);
    });

    tbody.appendChild(tr);
  });
}

// ── Inline edit ───────────────────────────────────────────────────────────────
function openEditCell(td, rowIdx, col) {
  if (activeCell && activeCell.td !== td) closeEditCell(false);

  activeCell = { td, rowIdx, col, dropdown: null };
  const currentVal = units[rowIdx][col] || '';

  td.classList.add('editing');
  td.classList.remove('draggable', 'empty-cell', 'pulled-out');
  td.innerHTML = '';
  td.style.color = '';

  const wrapper = document.createElement('div');
  wrapper.style.cssText = 'position:relative; width:100%;';

  const input = document.createElement('input');
  input.type  = 'text';
  input.value = currentVal;
  input.style.cssText = `
    width:100%; padding:4px 7px;
    border:1.5px solid #4285f4; border-radius:6px;
    font-size:12px; font-family:inherit; outline:none;
    box-sizing:border-box; background:#fff; display:block;
  `;

  const dropdown = document.createElement('div');
  dropdown.style.cssText = `
    position:fixed; min-width:160px; background:#fff;
    border:1px solid #ddd; border-radius:8px;
    box-shadow:0 4px 12px rgba(0,0,0,.12);
    z-index:9999; display:none; overflow:hidden;
  `;
  document.body.appendChild(dropdown);
  activeCell.dropdown = dropdown;

  function positionDropdown() {
    const r = input.getBoundingClientRect();
    dropdown.style.top   = (r.bottom + 4) + 'px';
    dropdown.style.left  = r.left + 'px';
    dropdown.style.width = r.width + 'px';
  }

  const dropLabel = document.createElement('div');
  dropLabel.textContent = 'Unused items';
  dropLabel.style.cssText =
    'font-size:10px;color:#888;padding:6px 10px 4px;border-bottom:1px solid #f0f0f0;white-space:nowrap;';
  dropdown.appendChild(dropLabel);

  function getUnusedPool(col) {
    const assigned = new Set(units.map(u => u[col]).filter(Boolean));
    const pool = [];
    Object.entries(pulledOut).forEach(([key, val]) => {
      const [, c] = key.split(':');
      if (c === col && val && !assigned.has(val)) pool.push(val);
    });
    return pool;
  }

  function updateSuggestions(query) {
    dropdown.querySelectorAll('.sugg-item').forEach(el => el.remove());
    const pool = getUnusedPool(col).filter(item =>
      item.toLowerCase().includes(query.toLowerCase())
    );

    if (pool.length === 0) {
      const empty = document.createElement('div');
      empty.className = 'sugg-item';
      empty.textContent = 'No unused items';
      empty.style.cssText = 'font-size:11px;color:#bbb;padding:8px 10px;white-space:nowrap;';
      dropdown.appendChild(empty);
    } else {
      pool.forEach(item => {
        const opt = document.createElement('div');
        opt.className   = 'sugg-item';
        opt.textContent = item;
        opt.style.cssText =
          'font-size:12px;padding:7px 10px;cursor:pointer;color:#222;white-space:nowrap;transition:background .1s;';
        opt.addEventListener('mouseenter', () => opt.style.background = '#f0f5ff');
        opt.addEventListener('mouseleave', () => opt.style.background = '');
        opt.addEventListener('mousedown', e => {
          e.preventDefault();
          commitValue(item, rowIdx, col);
        });
        dropdown.appendChild(opt);
      });
    }
    positionDropdown();
    dropdown.style.display = 'block';
  }

  input.addEventListener('input',   () => updateSuggestions(input.value));
  input.addEventListener('focus',   () => updateSuggestions(input.value));
  input.addEventListener('blur',    () => setTimeout(() => closeEditCell(false), 150));
  input.addEventListener('keydown', e => {
    if (e.key === 'Escape') closeEditCell(false);
    if (e.key === 'Enter')  closeEditCell(false);
  });

  wrapper.appendChild(input);
  td.appendChild(wrapper);
  input.focus();
  input.select();
  updateSuggestions(currentVal);
}

function commitValue(value, rowIdx, col) {
  const trimmed = value.trim();
  units[rowIdx][col] = trimmed;
  if (trimmed) delete pulledOut[`${rowIdx}:${col}`];
  if (activeCell && activeCell.dropdown) activeCell.dropdown.remove();
  activeCell = null;
  renderTable(searchInput.value);
}

function closeEditCell(save) {
  if (!activeCell) return;
  const { td, rowIdx, col, dropdown: dd } = activeCell;
  if (save) {
    const input = td.querySelector('input');
    if (input) {
      const trimmed = input.value.trim();
      units[rowIdx][col] = trimmed;
      if (trimmed) delete pulledOut[`${rowIdx}:${col}`];
    }
  }
  if (dd) dd.remove();
  activeCell = null;
  renderTable(searchInput.value);
}

// ── Pull out ──────────────────────────────────────────────────────────────────
function doPullOut(rowIdx, col) {
  showConfirm('Pull out?', async () => {
    pulledOut[`${rowIdx}:${col}`] = units[rowIdx][col];
    units[rowIdx][col] = '';
    renderTable(searchInput.value);

    const unitId = units[rowIdx].id;
    await fetch('/api/unit/pullout', {
      method:  'POST',
      headers: { 'Content-Type': 'application/json' },
      body:    JSON.stringify({ unitId, column: col }),
    });
  });
}

// ── Drag-and-drop swap ────────────────────────────────────────────────────────
let dragSrc      = null;
let dragSrcIdx   = null;
let dragColName  = null;

const table = document.querySelector('table.units');

table.addEventListener('dragstart', e => {
  const td = e.target.closest('td');
  if (!td || !editMode) return;
  dragSrc     = td;
  dragSrcIdx  = parseInt(td.dataset.rowIdx);
  dragColName = td.dataset.col;
  td.classList.add('dragging');
  document.body.style.cursor = 'grabbing';
});

table.addEventListener('dragend', e => {
  const td = e.target.closest('td');
  if (td) td.classList.remove('dragging');
  table.querySelectorAll('td').forEach(c => c.classList.remove('drag-over'));
  document.body.style.cursor = '';
});

table.addEventListener('dragover', e => {
  e.preventDefault();
  const td = e.target.closest('td');
  if (!td || !editMode || td === dragSrc) return;
  if (td.dataset.col !== dragColName) return;
  table.querySelectorAll('td').forEach(c => c.classList.remove('drag-over'));
  td.classList.add('drag-over');
});

table.addEventListener('drop', e => {
  e.preventDefault();
  const td = e.target.closest('td');
  if (!td || !editMode || td === dragSrc) return;
  if (td.dataset.col !== dragColName) return;

  const destIdx = parseInt(td.dataset.rowIdx);
  const col     = dragColName;

  showConfirm('Swap these values?', async () => {
    const tmp              = units[dragSrcIdx][col];
    units[dragSrcIdx][col] = units[destIdx][col];
    units[destIdx][col]    = tmp;

    const statusKey = col + 'Status';
    const tmpS                   = units[dragSrcIdx][statusKey];
    units[dragSrcIdx][statusKey] = units[destIdx][statusKey];
    units[destIdx][statusKey]    = tmpS;

    table.querySelectorAll('td').forEach(c => c.classList.remove('drag-over'));
    renderTable(searchInput.value);

    await fetch('/api/unit/swap', {
      method:  'POST',
      headers: { 'Content-Type': 'application/json' },
      body:    JSON.stringify({
        unitAId: units[dragSrcIdx].id,
        unitBId: units[destIdx].id,
        column:  col,
      }),
    });
  });
});

// ── Mode toggles ──────────────────────────────────────────────────────────────
editGridBtn.addEventListener('click', () => {
  editMode = !editMode;
  if (editMode) {
    pulloutMode = false;
    pullOutBtn.classList.remove('active-edit');
  }
  editGridBtn.classList.toggle('active-edit', editMode);
  if (!editMode && activeCell) closeEditCell(false);
  renderTable(searchInput.value);
});

pullOutBtn.addEventListener('click', () => {
  pulloutMode = !pulloutMode;
  if (pulloutMode) {
    editMode = false;
    editGridBtn.classList.remove('active-edit');
    if (activeCell) closeEditCell(false);
  }
  pullOutBtn.classList.toggle('active-edit', pulloutMode);
  renderTable(searchInput.value);
});

// ── Search ────────────────────────────────────────────────────────────────────
searchInput.addEventListener('input', () => {
  if (activeCell) closeEditCell(false);
  renderTable(searchInput.value);
});

// ── Click outside ─────────────────────────────────────────────────────────────
document.addEventListener('click', e => {
  if (activeCell && !activeCell.td.contains(e.target)) closeEditCell(false);
});

// ── Confirm dialog ────────────────────────────────────────────────────────────
const confirmOverlay = document.getElementById('confirm-overlay');
const confirmNo      = document.getElementById('confirm-no');
const confirmYes     = document.getElementById('confirm-yes');

function showConfirm(message, onConfirm) {
  document.getElementById('confirm-message').textContent = message;

  const cleanup = () => {
    confirmOverlay.classList.remove('active');
    confirmYes.removeEventListener('click', onYes);
    confirmNo.removeEventListener('click', onNo);
    confirmOverlay.removeEventListener('click', onOutside);
  };

  const onYes     = () => { cleanup(); onConfirm(); };
  const onNo      = () => cleanup();
  const onOutside = e => { if (e.target === confirmOverlay) cleanup(); };

  confirmYes.addEventListener('click', onYes);
  confirmNo.addEventListener('click', onNo);
  confirmOverlay.addEventListener('click', onOutside);
  confirmOverlay.classList.add('active');
}

// ── Load units from API ───────────────────────────────────────────────────────
async function loadUnits() {
  const response = await fetch('/api/unit/list');
  const data     = await response.json();
  units          = data.map(apiRowToUnit);
  renderTable();
}

// ── Init ──────────────────────────────────────────────────────────────────────
loadUnits();