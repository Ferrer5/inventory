// ── Column order ──────────────────────────────────────────────────────────────
const COLUMNS     = ['pcSet', 'monitor', 'keyboard', 'mouse', 'lan', 'avr', 'hdmi', 'powercord', 'room', 'building', 'action'];
const LOCKED_COLS = ['pcSet', 'room', 'building', 'action'];

// ── Runtime state ─────────────────────────────────────────────────────────────
let units       = [];
let editMode    = false;
let pulloutMode = false;

// ── DOM refs ──────────────────────────────────────────────────────────────────
const tbody       = document.querySelector('table.units tbody');
const editGridBtn = document.getElementById('edit-grid-btn');
const pullOutBtn  = document.getElementById('pull-out-btn');
const searchInput = document.getElementById('searchInput');

// ── Map API row → local unit object ───────────────────────────────────────────
function apiRowToUnit(u) {
  return {
    id:               u.id,
    locId:            u.loc_id            ?? null,
    periId:           u.peri_id           ?? null,
    pcSet:            u.tag               ?? '',
    monitor:          u.monitor           ?? '',
    monitorId:        u.monitor_id        ?? null,
    monitorStatus:    u.monitor_status    ?? '',
    keyboard:         u.keyboard          ?? '',
    keyboardId:       u.keyboard_id       ?? null,
    keyboardStatus:   u.keyboard_status   ?? '',
    mouse:            u.mouse             ?? '',
    mouseId:          u.mouse_id          ?? null,
    mouseStatus:      u.mouse_status      ?? '',
    lan:              u.lan               ?? '',
    lanId:            u.lan_id            ?? null,
    lanStatus:        u.lan_status        ?? '',
    avr:              u.avr               ?? '',
    avrId:            u.avr_id            ?? null,
    avrStatus:        u.avr_status        ?? '',
    hdmi:             u.hdmi              ?? '',
    hdmiId:           u.hdmi_id           ?? null,
    hdmiStatus:       u.hdmi_status       ?? '',
    powercord:        u.powercord         ?? '',
    powercordId:      u.powercord_id      ?? null,
    powercordStatus:  u.powercord_status  ?? '',
    room:             u.room              ?? '',
    building:         u.building          ?? '',
    status:           u.status            ?? '',
  };
}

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

function colItemId(unit, col) {
  const map = {
    monitor:   unit.monitorId,
    keyboard:  unit.keyboardId,
    mouse:     unit.mouseId,
    lan:       unit.lanId,
    avr:       unit.avrId,
    hdmi:      unit.hdmiId,
    powercord: unit.powercordId,
  };
  return map[col] ?? null;
}

// ── Helpers ───────────────────────────────────────────────────────────────────
function makeCellContent(val, status) {
  const frag = document.createDocumentFragment();
  frag.appendChild(document.createTextNode(val));
  const dot = document.createElement('span');
  dot.className = `status-dot ${status ? status.toLowerCase() : 'missing'}`;
  frag.appendChild(dot);
  return frag;
}

function makePlusIcon() {
  const span = document.createElement('span');
  span.className = 'plus-icon clickable';
  span.textContent = '+';
  return span;
}

// ── Defect detection ──────────────────────────────────────────────────────────
function rowHasDefect(unit) {
  return ['monitorStatus','keyboardStatus','mouseStatus',
          'lanStatus','avrStatus','hdmiStatus','powercordStatus']
    .some(k => (unit[k] || '').toLowerCase() === 'defect');
}

// ── Color map ─────────────────────────────────────────────────────────────────
const colorMap = {
  Active:   { bg: '#E3FED7', color: '#639922', hoverBg: '#d1fabd' },
  Inactive: { bg: '#E9ECFF', color: '#313552', hoverBg: '#d6daff' },
  Defect:   { bg: '#FFEFED', color: '#B03020', hoverBg: '#ffd9d5' },
};

// ── Action cell: status badge/dropdown + delete ───────────────────────────────
function makeActionCell(rowIdx) {
  const wrapper = document.createElement('div');
  wrapper.style.cssText = 'display:flex; align-items:center; gap:8px;';

  const unit     = units[rowIdx];
  const isDefect = rowHasDefect(unit);
  const curStatus = isDefect ? 'Defect' : (unit.status || 'Inactive');
  const c = colorMap[curStatus] || colorMap['Inactive'];

  const statusBtn = document.createElement('div');
  statusBtn.style.cssText = `
    border-radius:999px; padding:5px 12px;
    font-size:11px; font-weight:600;
    background:${c.bg}; color:${c.color};
    cursor:${isDefect ? 'default' : 'pointer'};
    user-select:none; display:inline-flex; align-items:center; gap:5px;
    white-space:nowrap;
  `;

  if (isDefect) {
    const dot = document.createElement('span');
    dot.style.cssText = 'width:7px;height:7px;border-radius:50%;background:#B03020;display:inline-block;';
    statusBtn.appendChild(dot);
    statusBtn.appendChild(document.createTextNode('Defect'));
  } else {
    statusBtn.appendChild(document.createTextNode(curStatus));
    const arrow = document.createElement('span');
    arrow.innerHTML = `<svg width="9" height="9" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round"><polyline points="6 9 12 15 18 9"/></svg>`;
    statusBtn.appendChild(arrow);

    const dropdown = document.createElement('div');
    dropdown.classList.add('custom-status-dropdown');
    dropdown.style.cssText = `
      display:none; position:fixed; background:white;
      border:1px solid #e5e7eb; border-radius:10px;
      box-shadow:0 4px 16px rgba(0,0,0,0.12);
      z-index:9999; overflow:hidden; min-width:110px;
    `;
    document.body.appendChild(dropdown);

    ['Active', 'Inactive'].forEach(opt => {
      const oc   = colorMap[opt];
      const item = document.createElement('div');
      item.textContent = opt;
      item.style.cssText = `
        padding:9px 16px; font-size:12px; font-weight:600;
        cursor:pointer; color:${oc.color}; background:white; transition:background 0.15s;
      `;
      item.addEventListener('mouseenter', () => item.style.background = oc.hoverBg);
      item.addEventListener('mouseleave', () => item.style.background = 'white');
      item.addEventListener('mousedown', async e => {
        e.stopPropagation();
        units[rowIdx].status = opt;
        dropdown.style.display = 'none';
        await fetch('/api/unit/update', {
          method: 'POST', headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ unitId: units[rowIdx].id, column: 'status', value: opt }),
        });
        renderTable(searchInput.value);
      });
      dropdown.appendChild(item);
    });

    statusBtn.addEventListener('click', e => {
      e.stopPropagation();
      const isOpen = dropdown.style.display === 'block';
      document.querySelectorAll('.custom-status-dropdown').forEach(d => d.style.display = 'none');
      if (!isOpen) {
        const rect = statusBtn.getBoundingClientRect();
        dropdown.style.top  = (rect.bottom + 4) + 'px';
        dropdown.style.left = rect.left + 'px';
        dropdown.style.display = 'block';
      }
    });
    document.addEventListener('click', () => dropdown.style.display = 'none');
  }

  // Delete button
  const delBtn = document.createElement('button');
  delBtn.textContent = 'Delete';
  delBtn.style.cssText = `
    padding:5px 12px; border-radius:8px; border:none;
    background:#fee2e2; color:#dc2626; font-size:11px; font-weight:600;
    cursor:pointer; white-space:nowrap; transition:background 0.15s;
  `;
  delBtn.addEventListener('mouseenter', () => delBtn.style.background = '#fecaca');
  delBtn.addEventListener('mouseleave', () => delBtn.style.background = '#fee2e2');
  delBtn.addEventListener('click', e => {
    e.stopPropagation();
    showConfirm('Delete this unit? This will also remove its location and peripherals.', async () => {
      const res = await fetch(`/api/unit/delete/${units[rowIdx].id}`, { method: 'DELETE' });
      if (!res.ok) { alert('Failed to delete unit.'); return; }
      await loadUnits();
    });
  });

  wrapper.appendChild(statusBtn);
  wrapper.appendChild(delBtn);
  return wrapper;
}

// ── Inline grid search (add / replace in cell) ────────────────────────────────
function openInlineSearch(td, rowIdx, col, isReplace) {
  td.innerHTML  = '';
  td.style.overflow = 'visible';
  td.style.padding  = '0 4px';
  td.classList.add('editing');

  const input = document.createElement('input');
  input.type  = 'text';
  input.style.cssText = `
    width:100%; padding:4px 7px;
    border:1.5px solid #4285f4; border-radius:6px;
    font-size:12px; font-family:inherit; outline:none;
    box-sizing:border-box; background:#fff; display:block;
  `;

  const list = document.createElement('div');
  list.style.cssText = `
    position:fixed; background:#fff; border:1px solid #ddd; border-radius:8px;
    box-shadow:0 4px 12px rgba(0,0,0,.12); z-index:10000;
    display:none; overflow:hidden; max-height:160px; overflow-y:auto;
  `;
  document.body.appendChild(list);

  function positionList() {
    const r = input.getBoundingClientRect();
    list.style.top   = (r.bottom + 2) + 'px';
    list.style.left  = r.left + 'px';
    list.style.width = Math.max(r.width, 140) + 'px';
  }

  async function fetchAndRender(q) {
    try {
      const res   = await fetch(`/api/unitsearch/available/${col}?q=${encodeURIComponent(q)}`);
      const items = await res.json();
      list.innerHTML = '';
      if (items.length === 0) {
        list.innerHTML = '<div style="padding:8px 10px;font-size:11px;color:#bbb;">No inactive items</div>';
      } else {
        items.forEach(item => {
          const opt = document.createElement('div');
          opt.textContent   = item.tag;
          opt.style.cssText = 'padding:7px 10px;font-size:12px;cursor:pointer;color:#222;transition:background .1s;';
          opt.addEventListener('mouseenter', () => opt.style.background = '#f0f5ff');
          opt.addEventListener('mouseleave', () => opt.style.background = '');
          opt.addEventListener('mousedown', async e => {
            e.preventDefault();
            list.remove();
            const url     = isReplace ? '/api/unit/replaceitem' : '/api/unit/assignitem';
            const payload = isReplace
              ? { unitId: units[rowIdx].id, column: col, oldItemId: colItemId(units[rowIdx], col), newItemId: item.id }
              : { unitId: units[rowIdx].id, column: col, itemId: item.id };
            const res2 = await fetch(url, {
              method: 'POST', headers: { 'Content-Type': 'application/json' },
              body: JSON.stringify(payload),
            });
            if (!res2.ok) alert(isReplace ? 'Failed to replace item.' : 'Failed to assign item.');
            await loadUnits();
          });
          list.appendChild(opt);
        });
      }
      positionList(); list.style.display = 'block';
    } catch { list.style.display = 'none'; }
  }

  input.addEventListener('focus',   () => fetchAndRender(input.value));
  input.addEventListener('input',   () => fetchAndRender(input.value));
  input.addEventListener('blur',    () => setTimeout(() => { list.remove(); renderTable(searchInput.value); }, 160));
  input.addEventListener('keydown', e => { if (e.key === 'Escape') { list.remove(); renderTable(searchInput.value); } });

  td.appendChild(input);
  input.focus();
  fetchAndRender('');
}

// ── Inline tag edit (PC Set) ──────────────────────────────────────────────────
function openEditTag(rowIdx, td) {
  const current = units[rowIdx].pcSet || '';
  td.innerHTML  = '';
  td.style.overflow = 'visible';
  td.style.padding  = '0 6px';

  const input = document.createElement('input');
  input.type  = 'text';
  input.value = current;
  input.style.cssText = `
    width:100%; padding:4px 7px;
    border:1.5px solid #4285f4; border-radius:6px;
    font-size:12px; font-family:inherit; outline:none;
    box-sizing:border-box; background:#fff;
  `;

  async function commit() {
    const val = input.value.trim();
    if (val === current) { renderTable(searchInput.value); return; }
    units[rowIdx].pcSet = val;
    renderTable(searchInput.value);
    await fetch('/api/unit/updatetag', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ unitId: units[rowIdx].id, tag: val }),
    });
  }

  input.addEventListener('blur',    () => setTimeout(commit, 100));
  input.addEventListener('keydown', e => {
    if (e.key === 'Enter')  input.blur();
    if (e.key === 'Escape') renderTable(searchInput.value);
  });

  td.appendChild(input);
  input.focus(); input.select();
}

// ── Inline location edit (building / room) ────────────────────────────────────
function openInlineLocation(td, rowIdx, col) {
  td.innerHTML  = '';
  td.style.overflow = 'visible';
  td.style.padding  = '0 4px';
  td.classList.add('editing');

  const input = document.createElement('input');
  input.type        = 'text';
  input.value       = units[rowIdx][col] || '';
  input.placeholder = 'Search or create...';
  input.style.cssText = `
    width:100%; padding:4px 7px;
    border:1.5px solid #4285f4; border-radius:6px;
    font-size:12px; font-family:inherit; outline:none;
    box-sizing:border-box; background:#fff; display:block;
  `;

  const hint = document.createElement('div');
  hint.style.cssText = 'font-size:10px;color:#4285f4;padding:2px 4px;display:none;';
  hint.textContent   = `Will be created as new ${col}`;

  const list = document.createElement('div');
  list.style.cssText = `
    position:fixed; background:#fff; border:1px solid #ddd; border-radius:8px;
    box-shadow:0 4px 12px rgba(0,0,0,.12); z-index:10000;
    display:none; overflow:hidden; max-height:160px; overflow-y:auto;
  `;
  document.body.appendChild(list);

  let chosen = null;
  let debounce = null;

  function positionList() {
    const r = input.getBoundingClientRect();
    list.style.top   = (r.bottom + 2) + 'px';
    list.style.left  = r.left + 'px';
    list.style.width = Math.max(r.width, 140) + 'px';
  }

  async function fetchAndRender(q) {
    try {
      const res   = await fetch(`/api/unitsearch/available/${col}?q=${encodeURIComponent(q)}`);
      const items = await res.json();
      list.innerHTML = '';
      if (items.length === 0) {
        list.style.display = 'none';
        hint.style.display = q ? 'block' : 'none';
      } else {
        hint.style.display = 'none';
        items.forEach(item => {
          const opt = document.createElement('div');
          opt.textContent   = item.tag;
          opt.style.cssText = 'padding:7px 10px;font-size:12px;cursor:pointer;color:#222;transition:background .1s;';
          opt.addEventListener('mouseenter', () => opt.style.background = '#f0f5ff');
          opt.addEventListener('mouseleave', () => opt.style.background = '');
          opt.addEventListener('mousedown', e => {
            e.preventDefault();
            chosen = item; input.value = item.tag;
            hint.style.display = 'none'; list.style.display = 'none';
          });
          list.appendChild(opt);
        });
        positionList(); list.style.display = 'block';
      }
    } catch { list.style.display = 'none'; }
  }

  async function commit() {
    const typed = input.value.trim();
    list.remove();
    if (!typed) { renderTable(searchInput.value); return; }
    const res = await fetch('/api/unit/updatelocation', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        unitId: units[rowIdx].id, column: col,
        existingId: chosen ? chosen.id : null,
        newName:    chosen ? null       : typed,
      }),
    });
    if (!res.ok) alert(`Failed to update ${col}.`);
    await loadUnits();
  }

  input.addEventListener('focus',   () => fetchAndRender(input.value));
  input.addEventListener('input',   () => {
    chosen = null;
    clearTimeout(debounce);
    debounce = setTimeout(() => fetchAndRender(input.value), 200);
  });
  input.addEventListener('blur',    () => setTimeout(commit, 160));
  input.addEventListener('keydown', e => {
    if (e.key === 'Enter')  input.blur();
    if (e.key === 'Escape') { list.remove(); renderTable(searchInput.value); }
  });

  td.appendChild(input);
  td.appendChild(hint);
  input.focus(); input.select();
  fetchAndRender(input.value);
}

// ── Pull out ──────────────────────────────────────────────────────────────────
function doPullOut(rowIdx, col) {
  showConfirm('Pull out this item?', async () => {
    const itemId = colItemId(units[rowIdx], col);
    const res = await fetch('/api/unit/pullout', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ unitId: units[rowIdx].id, column: col, itemId }),
    });
    if (!res.ok) { alert('Failed to pull out item.'); return; }
    await loadUnits();
  });
}

// ── Render ────────────────────────────────────────────────────────────────────
function renderTable(filter = '') {
  tbody.innerHTML = '';
  const q = filter.toLowerCase();

  units.forEach((row, rowIdx) => {
    const searchable = [...COLUMNS.filter(c => c !== 'action'), 'status'];
    const matches    = searchable.some(c => (row[c] || '').toLowerCase().includes(q));
    if (q && !matches) return;

    const tr = document.createElement('tr');
    tr.dataset.unitId = row.id;
    tr.dataset.rowIdx = rowIdx;
    if (rowHasDefect(row)) tr.style.background = '#fff8f8';

    COLUMNS.forEach(col => {
      const td = document.createElement('td');
      td.dataset.col    = col;
      td.dataset.rowIdx = rowIdx;

      const locked = LOCKED_COLS.includes(col);
      const hasVal = !!(row[col]);

      if (col === 'action') {
        td.style.overflow   = 'visible';
        td.style.whiteSpace = 'nowrap';
        td.appendChild(makeActionCell(rowIdx));

      } else if (col === 'pcSet') {
        td.textContent      = row[col] || '–';
        td.style.fontWeight = '500';
        if (!row[col]) td.style.color = '#ccc';
        if (editMode) {
          td.classList.add('draggable'); td.style.cursor = 'pointer';
          td.addEventListener('click', () => openEditTag(rowIdx, td));
        }

      } else if (col === 'room' || col === 'building') {
        td.textContent = row[col] || '–';
        if (!row[col]) td.style.color = '#ccc';
        if (editMode) {
          td.classList.add('draggable'); td.style.cursor = 'pointer';
          td.addEventListener('click', () => openInlineLocation(td, rowIdx, col));
        }

      } else if (!locked && !hasVal) {
        td.classList.add('empty-cell');
        td.textContent  = '–';
        td.style.color  = '#ccc';
        if (pulloutMode) {
          td.textContent = '';
          const plus = makePlusIcon();
          plus.addEventListener('click', e => { e.stopPropagation(); openInlineSearch(td, rowIdx, col, false); });
          td.appendChild(plus);
        }

      } else if (!locked) {
        td.appendChild(makeCellContent(row[col], colStatus(row, col)));
        if (editMode) {
          td.classList.add('draggable'); td.style.cursor = 'pointer';
          td.addEventListener('click', () => openInlineSearch(td, rowIdx, col, true));
        } else if (pulloutMode) {
          td.classList.add('pullout-mode');
          td.addEventListener('click', () => doPullOut(rowIdx, col));
        }
      }

      tr.appendChild(td);
    });

    tbody.appendChild(tr);
  });
}

// ── Mode toggles ──────────────────────────────────────────────────────────────
editGridBtn.addEventListener('click', () => {
  editMode = !editMode;
  if (editMode) { pulloutMode = false; pullOutBtn.classList.remove('active-edit'); }
  editGridBtn.classList.toggle('active-edit', editMode);
  renderTable(searchInput.value);
});

pullOutBtn.addEventListener('click', () => {
  pulloutMode = !pulloutMode;
  if (pulloutMode) { editMode = false; editGridBtn.classList.remove('active-edit'); }
  pullOutBtn.classList.toggle('active-edit', pulloutMode);
  renderTable(searchInput.value);
});

searchInput.addEventListener('input', () => renderTable(searchInput.value));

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

// ── Load ──────────────────────────────────────────────────────────────────────
async function loadUnits() {
  const response = await fetch('/api/unit/list');
  const data     = await response.json();
  units          = data.map(apiRowToUnit);
  renderTable(searchInput.value);
}

loadUnits();