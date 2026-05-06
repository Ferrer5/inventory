// ── Column order ──────────────────────────────────────────────────────────────
const COLUMNS     = ['pcSet', 'monitor', 'keyboard', 'mouse', 'lan', 'avr', 'hdmi', 'powercord', 'room', 'building', 'status'];
const LOCKED_COLS = ['pcSet', 'room', 'building', 'status'];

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
    pcSet:            u.tag               ?? '',   // unit.tag → PC Set column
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

// ── Status dropdown ───────────────────────────────────────────────────────────
const STATUS_OPTIONS = ['Active', 'Inactive', 'Defect'];

function makeStatusDropdown(rowIdx, currentValue) {
  const wrapper = document.createElement('div');
  wrapper.style.cssText = 'position:relative; display:inline-block;';

  const selected = document.createElement('div');
  selected.style.cssText = `
    border: 1.5px solid #e5e7eb;
    border-radius: 999px;
    padding: 9px 12px;
    font-size: 11px;
    font-weight: 600;
    cursor: pointer;
    user-select: none;
    display: inline-flex;
    align-items: center;
    gap: 6px;
  `;

  const dropdown = document.createElement('div');
  dropdown.style.cssText = `
    display: none;
    position: fixed;
    background: white;
    border: 1px solid #e5e7eb;
    border-radius: 10px;
    box-shadow: 0 4px 16px rgba(0,0,0,0.12);
    z-index: 9999;
    overflow: hidden;
    min-width: 120px;
  `;

  const colorMap = {
    Active:   { bg: '#E3FED7', color: '#639922', hoverBg: '#d1fabd' },
    Inactive: { bg: '#E9ECFF', color: '#313552', hoverBg: '#d6daff' },
    Defect:   { bg: '#FFEFED', color: '#B03020', hoverBg: '#ffd9d5' },
  };

  function applyStyle(val) {
    const c = colorMap[val] || { bg: '#f3f4f6', color: '#6b7280' };
    selected.style.background  = c.bg;
    selected.style.color       = c.color;
    selected.style.borderColor = c.bg;
    if (selected.firstChild && selected.firstChild.nodeType === 3) {
      selected.firstChild.textContent = val;
    } else {
      selected.insertBefore(document.createTextNode(val), selected.firstChild);
    }
  }

  const arrow = document.createElement('span');
  arrow.innerHTML = `<svg width="10" height="10" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round"><polyline points="6 9 12 15 18 9"/></svg>`;
  arrow.style.cssText = 'display:inline-flex; align-items:center;';
  selected.appendChild(arrow);

  applyStyle(currentValue || 'Inactive');

  STATUS_OPTIONS.forEach(opt => {
    const item = document.createElement('div');
    const c = colorMap[opt] || {};
    item.textContent = opt;
    item.style.cssText = `
      padding: 9px 16px; font-size: 12px; font-weight: 600;
      cursor: pointer; color: ${c.color || '#333'};
      background: white; transition: background 0.15s;
    `;
    item.addEventListener('mouseenter', () => item.style.background = c.hoverBg || '#f5f5f5');
    item.addEventListener('mouseleave', () => item.style.background = 'white');
    item.addEventListener('mousedown', async (e) => {
      e.stopPropagation();
      units[rowIdx].status = opt;
      applyStyle(opt);
      dropdown.style.display = 'none';
      await fetch('/api/unit/update', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ unitId: units[rowIdx].id, column: 'status', value: opt }),
      });
    });
    dropdown.appendChild(item);
  });

  document.body.appendChild(dropdown);

  selected.addEventListener('click', (e) => {
    e.stopPropagation();
    const isOpen = dropdown.style.display === 'block';
    document.querySelectorAll('.custom-status-dropdown').forEach(d => d.style.display = 'none');
    if (!isOpen) {
      const rect = selected.getBoundingClientRect();
      dropdown.style.top  = (rect.bottom + 4) + 'px';
      dropdown.style.left = rect.left + 'px';
      dropdown.style.display = 'block';
    }
  });

  dropdown.classList.add('custom-status-dropdown');
  document.addEventListener('click', () => dropdown.style.display = 'none');

  wrapper.appendChild(selected);
  return wrapper;
}

// ── Search dropdown (shared by add & replace) ─────────────────────────────────
// Returns a wrapper div containing input + floating dropdown list
// onSelect(item) called with { id, tag } when user picks one
function makeSearchDropdown(placeholder, col, onSelect) {
  const wrapper = document.createElement('div');
  wrapper.style.cssText = 'position:relative; width:100%;';

  const input = document.createElement('input');
  input.type        = 'text';
  input.placeholder = placeholder;
  input.className   = 'popup-input';
  input.style.marginBottom = '0';

  const list = document.createElement('div');
  list.style.cssText = `
    position:fixed; background:#fff;
    border:1px solid #ddd; border-radius:8px;
    box-shadow:0 4px 12px rgba(0,0,0,.12);
    z-index:10000; display:none; overflow:hidden;
    max-height:180px; overflow-y:auto;
  `;
  document.body.appendChild(list);

  let debounce = null;
  let selectedItem = null;

  function positionList() {
    const r = input.getBoundingClientRect();
    list.style.top   = (r.bottom + 4) + 'px';
    list.style.left  = r.left + 'px';
    list.style.width = r.width + 'px';
  }

  async function fetchOptions(q) {
    try {
      const res   = await fetch(`/api/unitsearch/available/${col}?q=${encodeURIComponent(q)}`);
      const items = await res.json();           // expects [{id, tag}, ...]
      renderList(items);
    } catch {
      list.innerHTML = '<div style="padding:8px 12px;font-size:12px;color:#aaa;">Failed to load</div>';
      positionList();
      list.style.display = 'block';
    }
  }

  function renderList(items) {
    list.innerHTML = '';
    if (items.length === 0) {
      list.innerHTML = '<div style="padding:8px 12px;font-size:12px;color:#aaa;">No inactive items found</div>';
    } else {
      items.forEach(item => {
        const opt = document.createElement('div');
        opt.textContent  = item.tag;
        opt.style.cssText = 'padding:8px 12px;font-size:12px;cursor:pointer;color:#222;transition:background .1s;';
        opt.addEventListener('mouseenter', () => opt.style.background = '#f0f5ff');
        opt.addEventListener('mouseleave', () => opt.style.background = '');
        opt.addEventListener('mousedown', e => {
          e.preventDefault();
          selectedItem   = item;
          input.value    = item.tag;
          list.style.display = 'none';
          onSelect(item);
        });
        list.appendChild(opt);
      });
    }
    positionList();
    list.style.display = 'block';
  }

  input.addEventListener('focus', () => {
    fetchOptions(input.value);
  });
  input.addEventListener('input', () => {
    selectedItem = null;
    clearTimeout(debounce);
    debounce = setTimeout(() => fetchOptions(input.value), 200);
  });
  input.addEventListener('blur', () => {
    setTimeout(() => list.style.display = 'none', 160);
  });

  // expose cleanup
  wrapper._destroyList = () => list.remove();
  wrapper._getSelected = () => selectedItem;

  wrapper.appendChild(input);
  return wrapper;
}

// ── Add item popup (pull-out mode + icon) ─────────────────────────────────────
function openAddPopup(rowIdx, col) {
  // Remove any existing add popup
  const existing = document.getElementById('add-item-overlay');
  if (existing) existing.remove();

  let chosen = null;

  const overlay = document.createElement('div');
  overlay.id = 'add-item-overlay';
  overlay.className = 'popup-overlay active';

  const colLabel = col.charAt(0).toUpperCase() + col.slice(1);

  overlay.innerHTML = `
    <div class="popup-box" style="width:340px;">
      <div class="popup-header popup-dark">
        <div class="popup-icon">
          <svg viewBox="0 0 24 24" fill="none" stroke="#fff" stroke-width="2"
               stroke-linecap="round" stroke-linejoin="round" width="18" height="18">
            <path d="M12 5v14M5 12h14"/>
          </svg>
        </div>
        <p class="popup-title">Add ${colLabel}</p>
      </div>
      <div class="popup-body" id="add-search-mount" style="padding-bottom:8px;"></div>
      <div class="popup-actions">
        <button class="popup-btn cancel" id="add-cancel-btn">Cancel</button>
        <button class="popup-btn dark"   id="add-confirm-btn">Add</button>
      </div>
    </div>
  `;

  document.body.appendChild(overlay);

  const mount        = document.getElementById('add-search-mount');
  const searchWidget = makeSearchDropdown(`Search inactive ${colLabel}...`, col, item => {
    chosen = item;
  });
  mount.appendChild(searchWidget);

  document.getElementById('add-cancel-btn').addEventListener('click', () => {
    searchWidget._destroyList();
    overlay.remove();
  });

  overlay.addEventListener('click', e => {
    if (e.target === overlay) {
      searchWidget._destroyList();
      overlay.remove();
    }
  });

  document.getElementById('add-confirm-btn').addEventListener('click', async () => {
    chosen = searchWidget._getSelected();
    if (!chosen) { alert('Please select an item from the list.'); return; }

    // Call API: assign item to unit, mark item active
    const res = await fetch('/api/unit/assignitem', {
      method:  'POST',
      headers: { 'Content-Type': 'application/json' },
      body:    JSON.stringify({
        unitId: units[rowIdx].id,
        column: col,
        itemId: chosen.id,
      }),
    });

    if (!res.ok) { alert('Failed to assign item.'); return; }

    searchWidget._destroyList();
    overlay.remove();
    await loadUnits();
  });
}

// ── Replace item popup (edit mode click on existing cell) ─────────────────────
function openReplacePopup(rowIdx, col) {
  const existing = document.getElementById('replace-item-overlay');
  if (existing) existing.remove();

  const currentTag = units[rowIdx][col];
  const currentId  = colItemId(units[rowIdx], col);
  let chosen = null;

  const overlay = document.createElement('div');
  overlay.id = 'replace-item-overlay';
  overlay.className = 'popup-overlay active';

  const colLabel = col.charAt(0).toUpperCase() + col.slice(1);

  overlay.innerHTML = `
    <div class="popup-box" style="width:340px;">
      <div class="popup-header" style="background:#1a56a0;">
        <div class="popup-icon">
          <svg viewBox="0 0 24 24" fill="none" stroke="#fff" stroke-width="2"
               stroke-linecap="round" stroke-linejoin="round" width="18" height="18">
            <path d="M4 4h6v6H4zM14 4h6v6h-6zM4 14h6v6H4zM14 14h6v6h-6z"/>
          </svg>
        </div>
        <p class="popup-title">Replace ${colLabel}</p>
      </div>
      <div class="popup-body" style="padding-bottom:4px;">
        <p style="font-size:11px;color:#888;margin-bottom:6px;">
          Current: <strong style="color:#282828;">${currentTag || '—'}</strong>
          &nbsp;→&nbsp; will become <strong style="color:#9ca3af;">Inactive</strong>
        </p>
        <div id="replace-search-mount"></div>
      </div>
      <div class="popup-actions">
        <button class="popup-btn cancel" id="replace-cancel-btn">Cancel</button>
        <button class="popup-btn dark"   id="replace-confirm-btn">Replace</button>
      </div>
    </div>
  `;

  document.body.appendChild(overlay);

  const mount        = document.getElementById('replace-search-mount');
  const searchWidget = makeSearchDropdown(`Search inactive ${colLabel}...`, col, item => {
    chosen = item;
  });
  mount.appendChild(searchWidget);

  document.getElementById('replace-cancel-btn').addEventListener('click', () => {
    searchWidget._destroyList();
    overlay.remove();
  });

  overlay.addEventListener('click', e => {
    if (e.target === overlay) {
      searchWidget._destroyList();
      overlay.remove();
    }
  });

  document.getElementById('replace-confirm-btn').addEventListener('click', async () => {
    chosen = searchWidget._getSelected();
    if (!chosen) { alert('Please select a replacement item from the list.'); return; }

    // Call API: replace item (old → inactive, new → active)
    const res = await fetch('/api/unit/replaceitem', {
      method:  'POST',
      headers: { 'Content-Type': 'application/json' },
      body:    JSON.stringify({
        unitId:    units[rowIdx].id,
        column:    col,
        oldItemId: currentId,
        newItemId: chosen.id,
      }),
    });

    if (!res.ok) { alert('Failed to replace item.'); return; }

    searchWidget._destroyList();
    overlay.remove();
    await loadUnits();
  });
}

// ── Edit PC Set tag inline ────────────────────────────────────────────────────
function openEditTag(rowIdx, td) {
  const current = units[rowIdx].pcSet || '';

  td.innerHTML = '';
  td.style.overflow = 'visible';
  td.style.padding  = '0 6px';

  const input = document.createElement('input');
  input.type      = 'text';
  input.value     = current;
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
      method:  'POST',
      headers: { 'Content-Type': 'application/json' },
      body:    JSON.stringify({ unitId: units[rowIdx].id, tag: val }),
    });
  }

  input.addEventListener('blur',    () => setTimeout(commit, 100));
  input.addEventListener('keydown', e => {
    if (e.key === 'Enter')  { input.blur(); }
    if (e.key === 'Escape') { renderTable(searchInput.value); }
  });

  td.appendChild(input);
  input.focus();
  input.select();
}

// ── Edit building / room with search + create ─────────────────────────────────
function openEditLocation(rowIdx, col, td) {
  const existing = document.getElementById('location-edit-overlay');
  if (existing) existing.remove();

  const current  = units[rowIdx][col] || '';
  const colLabel = col.charAt(0).toUpperCase() + col.slice(1);
  let chosen     = null;   // { id, tag } if picked from list; null if free-typed

  const overlay = document.createElement('div');
  overlay.id        = 'location-edit-overlay';
  overlay.className = 'popup-overlay active';

  overlay.innerHTML = `
    <div class="popup-box" style="width:320px;">
      <div class="popup-header popup-dark">
        <div class="popup-icon">
          <svg viewBox="0 0 24 24" fill="none" stroke="#fff" stroke-width="2"
               stroke-linecap="round" stroke-linejoin="round" width="18" height="18">
            <path d="M12 2C8.13 2 5 5.13 5 9c0 5.25 7 13 7 13s7-7.75 7-13c0-3.87-3.13-7-7-7z"/>
            <circle cx="12" cy="9" r="2.5"/>
          </svg>
        </div>
        <p class="popup-title">Edit ${colLabel}</p>
      </div>
      <div class="popup-body" style="padding-bottom:4px;">
        <p style="font-size:11px;color:#888;margin-bottom:8px;">
          Current: <strong style="color:#282828;">${current || '—'}</strong>
        </p>
        <div id="location-search-mount"></div>
        <p id="location-create-hint" style="font-size:11px;color:#4285f4;margin-top:6px;display:none;">
          ✦ Will be created as a new ${colLabel}
        </p>
      </div>
      <div class="popup-actions">
        <button class="popup-btn cancel" id="loc-cancel-btn">Cancel</button>
        <button class="popup-btn dark"   id="loc-confirm-btn">Save</button>
      </div>
    </div>
  `;

  document.body.appendChild(overlay);

  // Build a live-search dropdown using UnitSearchController
  const mount = document.getElementById('location-search-mount');
  const hint  = document.getElementById('location-create-hint');

  const wrapper = document.createElement('div');
  wrapper.style.cssText = 'position:relative; width:100%;';

  const input = document.createElement('input');
  input.type        = 'text';
  input.value       = current;
  input.placeholder = `Search or type new ${colLabel}...`;
  input.className   = 'popup-input';
  input.style.marginBottom = '0';

  const list = document.createElement('div');
  list.style.cssText = `
    position:fixed; background:#fff;
    border:1px solid #ddd; border-radius:8px;
    box-shadow:0 4px 12px rgba(0,0,0,.12);
    z-index:10000; display:none; overflow:hidden;
    max-height:160px; overflow-y:auto;
  `;
  document.body.appendChild(list);

  let debounce = null;

  function positionList() {
    const r = input.getBoundingClientRect();
    list.style.top   = (r.bottom + 4) + 'px';
    list.style.left  = r.left + 'px';
    list.style.width = r.width + 'px';
  }

  async function fetchAndRender(q) {
    try {
      const res   = await fetch(`/api/unitsearch/available/${col}?q=${encodeURIComponent(q)}`);
      const items = await res.json();
      list.innerHTML = '';

      if (items.length === 0) {
        list.style.display = 'none';   // hide dropdown — blue hint is enough
        if (q) hint.style.display = 'block';
        else   hint.style.display = 'none';
      } else {
        hint.style.display = 'none';
        items.forEach(item => {
          const opt = document.createElement('div');
          opt.textContent   = item.tag;
          opt.style.cssText = 'padding:8px 12px;font-size:12px;cursor:pointer;color:#222;transition:background .1s;';
          opt.addEventListener('mouseenter', () => opt.style.background = '#f0f5ff');
          opt.addEventListener('mouseleave', () => opt.style.background = '');
          opt.addEventListener('mousedown', e => {
            e.preventDefault();
            chosen      = item;
            input.value = item.tag;
            hint.style.display = 'none';
            list.style.display = 'none';
          });
          list.appendChild(opt);
        });
      }

      positionList();
      list.style.display = 'block';
    } catch { list.style.display = 'none'; }
  }

  input.addEventListener('focus', () => fetchAndRender(input.value));
  input.addEventListener('input', () => {
    chosen = null;
    clearTimeout(debounce);
    debounce = setTimeout(() => fetchAndRender(input.value), 200);
  });
  input.addEventListener('blur', () => setTimeout(() => list.style.display = 'none', 160));

  wrapper.appendChild(input);
  mount.appendChild(wrapper);

  document.getElementById('loc-cancel-btn').addEventListener('click', () => {
    list.remove(); overlay.remove();
  });
  overlay.addEventListener('click', e => {
    if (e.target === overlay) { list.remove(); overlay.remove(); }
  });

  document.getElementById('loc-confirm-btn').addEventListener('click', async () => {
    const typed = input.value.trim();
    if (!typed) { alert(`Please enter a ${colLabel}.`); return; }

    const payload = {
      unitId:     units[rowIdx].id,
      column:     col,
      existingId: chosen ? chosen.id : null,
      newName:    chosen ? null       : typed,  // if picked from list use id, else create
    };

    const res = await fetch('/api/unit/updatelocation', {
      method:  'POST',
      headers: { 'Content-Type': 'application/json' },
      body:    JSON.stringify(payload),
    });

    if (!res.ok) { alert(`Failed to update ${colLabel}.`); return; }

    list.remove();
    overlay.remove();
    await loadUnits();
  });
}

// ── Pull out (remove from unit, set item inactive) ────────────────────────────
function doPullOut(rowIdx, col) {
  showConfirm('Pull out this item?', async () => {
    const itemId = colItemId(units[rowIdx], col);
    const res = await fetch('/api/unit/pullout', {
      method:  'POST',
      headers: { 'Content-Type': 'application/json' },
      body:    JSON.stringify({ unitId: units[rowIdx].id, column: col, itemId }),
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
    const matches = COLUMNS.some(c => (row[c] || '').toLowerCase().includes(q));
    if (q && !matches) return;

    const tr = document.createElement('tr');
    tr.dataset.unitId = row.id;
    tr.dataset.rowIdx = rowIdx;

    COLUMNS.forEach(col => {
      const td = document.createElement('td');
      td.dataset.col    = col;
      td.dataset.rowIdx = rowIdx;

      const locked = LOCKED_COLS.includes(col);
      const hasVal = !!(row[col]);

      if (col === 'status') {
        // ── Status dropdown ──────────────────────────────────────────────────
        td.style.overflow = 'visible';
        td.appendChild(makeStatusDropdown(rowIdx, row[col]));

      } else if (col === 'pcSet') {
        // ── PC Set — show tag, editable in edit mode ─────────────────────────
        td.textContent      = row[col] || '–';
        td.style.fontWeight = '500';
        if (!row[col]) td.style.color = '#ccc';
        if (editMode) {
          td.classList.add('draggable');
          td.style.cursor = 'pointer';
          td.addEventListener('click', () => openEditTag(rowIdx, td));
        }

      } else if (col === 'room' || col === 'building') {
        // ── Room / Building — show value, editable in edit mode ──────────────
        td.textContent = row[col] || '–';
        if (!row[col]) td.style.color = '#ccc';
        if (editMode) {
          td.classList.add('draggable');
          td.style.cursor = 'pointer';
          td.addEventListener('click', () => openEditLocation(rowIdx, col, td));
        }

      } else if (!locked && !hasVal) {
        // ── Empty cell: show + only in pull-out mode ─────────────────────────
        td.classList.add('empty-cell');

        if (pulloutMode) {
          const plus = makePlusIcon();
          plus.addEventListener('click', e => {
            e.stopPropagation();
            openAddPopup(rowIdx, col);
          });
          td.appendChild(plus);
        }

      } else {
        // ── Filled cell ──────────────────────────────────────────────────────
        td.appendChild(makeCellContent(row[col], colStatus(row, col)));

        if (!locked) {
          if (editMode) {
            // Click to replace
            td.classList.add('draggable');
            td.style.cursor = 'pointer';
            td.addEventListener('click', () => openReplacePopup(rowIdx, col));
          } else if (pulloutMode) {
            // Click to pull out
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

// ── Mode toggles ──────────────────────────────────────────────────────────────
editGridBtn.addEventListener('click', () => {
  editMode = !editMode;
  if (editMode) {
    pulloutMode = false;
    pullOutBtn.classList.remove('active-edit');
  }
  editGridBtn.classList.toggle('active-edit', editMode);
  renderTable(searchInput.value);
});

pullOutBtn.addEventListener('click', () => {
  pulloutMode = !pulloutMode;
  if (pulloutMode) {
    editMode = false;
    editGridBtn.classList.remove('active-edit');
  }
  pullOutBtn.classList.toggle('active-edit', pulloutMode);
  renderTable(searchInput.value);
});

// ── Search ────────────────────────────────────────────────────────────────────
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

// ── Load units ────────────────────────────────────────────────────────────────
async function loadUnits() {
  const response = await fetch('/api/unit/list');
  const data     = await response.json();
  units          = data.map(apiRowToUnit);
  renderTable(searchInput.value);
}

loadUnits();