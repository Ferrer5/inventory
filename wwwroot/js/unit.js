// ── Runtime state ─────────────────────────────────────────────────────────────
let units        = [];
let categoryMeta = []; // [{ type, displayName }] from API
let editMode     = false;
let pulloutMode  = false;

// Track which unit IDs are currently expanded so re-renders preserve state
const expandedUnits = new Set();

// Columns that are always present and never come from type_peri
const LOCKED_COLS = ['pcSet', 'room', 'building', 'status'];

// ── DOM refs ──────────────────────────────────────────────────────────────────
const tbody       = document.querySelector('table.units tbody');
const theadRow    = document.getElementById('unit-thead-row');
const editGridBtn = document.getElementById('edit-grid-btn');
const pullOutBtn  = document.getElementById('pull-out-btn');
const searchInput = document.getElementById('searchInput');
const registerBtn = document.getElementById('register-btn');

// ── Load ──────────────────────────────────────────────────────────────────────
async function loadUnits() {
  const res  = await fetch('/api/unit/list');
  const data = await res.json();

  categoryMeta = data.categoryMeta ?? [];
  units        = data.units.map(apiRowToUnit);

  buildTableHeader();
  renderTable(searchInput.value);
}

// ── Map API row → local unit object ───────────────────────────────────────────
function apiRowToUnit(u) {
  return {
    id:         u.id,
    pcSet:      u.tag      ?? '',
    status:     u.status   ?? '',
    room:       u.room     ?? '',
    building:   u.building ?? '',
    locid:      u.locid    ?? null,
    categories: u.categories  ?? {},
    slotValues: u.slotValues  ?? {},
  };
}

// ── Helper: get items array for a category ────────────────────────────────────
function catItems(unit, type) {
  return unit.categories[type] ?? [];
}

// ── Helper: get first item tag for a category ─────────────────────────────────
function catFirstTag(unit, type) {
  const items = catItems(unit, type);
  return items.length > 0 ? items[0].tag : '';
}

// ── Helper: does any item in any category have defect status ──────────────────
function rowHasDefect(unit) {
  return categoryMeta.some(c =>
    catItems(unit, c.type).some(i => (i.status ?? '').toLowerCase() === 'defect')
  );
}

// ── Build table header dynamically ───────────────────────────────────────────
function buildTableHeader() {
  theadRow.innerHTML = '';

  const thExpand = document.createElement('th');
  thExpand.style.width = '28px';
  theadRow.appendChild(thExpand);

  const thTrash = document.createElement('th');
  thTrash.style.width = '32px';
  theadRow.appendChild(thTrash);

  const thPcSet = document.createElement('th');
  thPcSet.textContent = 'PC Set';
  theadRow.appendChild(thPcSet);

  categoryMeta.forEach(c => {
    const th = document.createElement('th');
    th.textContent  = c.displayName;
    th.dataset.type = c.type;
    theadRow.appendChild(th);
  });

  ['Room', 'Building', 'Status'].forEach(label => {
    const th = document.createElement('th');
    th.textContent = label;
    theadRow.appendChild(th);
  });
}

// ── Color map ─────────────────────────────────────────────────────────────────
const colorMap = {
  Active:   { bg: '#E3FED7', color: '#639922', hoverBg: '#d1fabd' },
  Inactive: { bg: '#E9ECFF', color: '#313552', hoverBg: '#d6daff' },
  Defect:   { bg: '#FFEFED', color: '#B03020', hoverBg: '#ffd9d5' },
  Lost:     { bg: '#2E4057', color: '#F7EDE2', hoverBg: '#ffd9d5' },
};

// ── Status dot ────────────────────────────────────────────────────────────────
function makeDot(status) {
  const dot = document.createElement('span');
  dot.className = `status-dot ${(status ?? '').toLowerCase() || 'missing'}`;
  return dot;
}

// ── Plus icon ─────────────────────────────────────────────────────────────────
function makePlusIcon() {
  const span = document.createElement('span');
  span.className   = 'plus-icon clickable';
  span.textContent = '+';
  return span;
}

// ── Category cell content (supports multiple items) ───────────────────────────
function makeCatCellContent(items) {
  const frag = document.createDocumentFragment();
  if (items.length === 0) return frag;

  frag.appendChild(document.createTextNode(items[0].tag));
  frag.appendChild(makeDot(items[0].status));

  if (items.length > 1) {
    const badge = document.createElement('span');
    badge.textContent = `+${items.length - 1}`;
    badge.style.cssText = `
      display:inline-flex; align-items:center; justify-content:center;
      background:#e5e7eb; color:#374151; border-radius:999px;
      font-size:10px; font-weight:600; padding:1px 6px;
      margin-left:4px; vertical-align:middle;
    `;
    frag.appendChild(badge);
  }
  return frag;
}

// ── Accordion sub-rows ────────────────────────────────────────────────────────
// One sub-row per category, always rendered (including empty ones in edit/pullout)
function buildSubRows(unit, colCount) {
  const rows = [];
  const isActionMode = editMode || pulloutMode;

  categoryMeta.forEach(c => {
    const items = catItems(unit, c.type);

    // In normal view mode, skip categories with no items
    if (!isActionMode && items.length === 0) return;

    const tr = document.createElement('tr');
    tr.classList.add('unit-sub-row');
    tr.dataset.unitId = unit.id;

    const td = document.createElement('td');
    td.classList.add('sub-row-cell');
    td.colSpan = colCount;

    // Category label
    const label = document.createElement('span');
    label.style.cssText = 'font-size:11px; font-weight:600; color:#6b7280; margin-right:8px;';
    label.textContent   = c.displayName + ':';
    td.appendChild(label);

    if (items.length === 0) {
      // Empty slot — show placeholder text in action modes
      const empty = document.createElement('span');
      empty.style.cssText = 'font-size:11px; color:#ccc; margin-right:6px;';
      empty.textContent   = '–';
      td.appendChild(empty);
    } else {
      // One chip per item
      items.forEach(item => {
        const chip = document.createElement('span');
        chip.className = 'sub-item-chip';
        chip.appendChild(document.createTextNode(item.tag));
        chip.appendChild(makeDot(item.status));

        if (pulloutMode) {
          chip.style.cursor = 'pointer';
          chip.addEventListener('click', e => {
            e.stopPropagation();
            doPullOut(unit, c.type, item.itemId);
          });
        }

        if (editMode) {
          chip.style.cursor = 'pointer';
          chip.addEventListener('click', e => {
            e.stopPropagation();
            openReplaceForItem(chip, unit, c.type, item.itemId);
          });
        }

        td.appendChild(chip);
      });
    }

    // Show + to add another item in either edit or pullout mode
    if (isActionMode) {
      const plus = makePlusIcon();
      plus.style.marginLeft = '6px';
      plus.addEventListener('click', e => {
        e.stopPropagation();
        openInlineSearchInSubRow(td, plus, unit, c.type);
      });
      td.appendChild(plus);
    }

    tr.appendChild(td);
    rows.push(tr);
  });

  return rows;
}

// ── Inline search anchored inside a sub-row ───────────────────────────────────
// Inserts an input+dropdown right after the + icon inside the sub-row td
function openInlineSearchInSubRow(td, plusIcon, unit, type) {
  // Don't open twice
  if (td.querySelector('.sub-row-search-input')) return;

  const input = document.createElement('input');
  input.type        = 'text';
  input.className   = 'sub-row-search-input';
  input.placeholder = 'Search…';
  input.style.cssText = `
    width:130px; padding:3px 7px; margin-left:6px;
    border:1.5px solid #4285f4; border-radius:6px;
    font-size:12px; font-family:inherit; outline:none;
    box-sizing:border-box; background:#fff; vertical-align:middle;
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
    list.style.width = Math.max(r.width, 160) + 'px';
  }

  async function fetchAndRender(q) {
    try {
      const res   = await fetch(`/api/unitsearch/available/${type}?q=${encodeURIComponent(q)}`);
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
            input.remove();
            const res2 = await fetch('/api/unit/assignitem', {
              method: 'POST', headers: { 'Content-Type': 'application/json' },
              body: JSON.stringify({ unitId: unit.id, column: type, itemId: item.id }),
            });
            if (!res2.ok) showNotification('FAILED!', 'Failed to assign item.');
            else          showNotification('SUCCESS!', 'Item assigned.');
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
  input.addEventListener('blur',    () => setTimeout(() => { list.remove(); input.remove(); }, 160));
  input.addEventListener('keydown', e => {
    if (e.key === 'Escape') { list.remove(); input.remove(); }
  });

  // Insert the input right before the + icon so it appears inline
  td.insertBefore(input, plusIcon);
  input.focus();
  fetchAndRender('');
}

// ── Status cell ───────────────────────────────────────────────────────────────
function makeStatusCell(unit) {
  const isDefect = rowHasDefect(unit);
  const display  = isDefect ? 'Defect' : (unit.status || 'Inactive');
  const c        = colorMap[display] || colorMap['Inactive'];

  if (!editMode || isDefect) {
    const badge = document.createElement('div');
    badge.style.cssText = `
      display:inline-flex; align-items:center; gap:5px;
      border-radius:999px; padding:5px 12px;
      font-size:11px; font-weight:600;
      background:${c.bg}; color:${c.color};
      white-space:nowrap; user-select:none;
    `;
    if (isDefect) {
      const dot = document.createElement('span');
      dot.style.cssText = 'width:7px;height:7px;border-radius:50%;background:#B03020;display:inline-block;flex-shrink:0;';
      badge.appendChild(dot);
    }
    badge.appendChild(document.createTextNode(display));
    return badge;
  }

  const wrapper  = document.createElement('div');
  wrapper.style.cssText = 'position:relative; display:inline-block;';

  const selected = document.createElement('div');
  selected.style.cssText = `
    border-radius:999px; padding:5px 12px;
    font-size:11px; font-weight:600;
    background:${c.bg}; color:${c.color};
    cursor:pointer; user-select:none;
    display:inline-flex; align-items:center; gap:5px; white-space:nowrap;
  `;
  selected.appendChild(document.createTextNode(display));
  const arrow = document.createElement('span');
  arrow.innerHTML = `<svg width="9" height="9" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round"><polyline points="6 9 12 15 18 9"/></svg>`;
  selected.appendChild(arrow);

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
      dropdown.style.display = 'none';
      await fetch('/api/unit/update', {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ unitId: unit.id, column: 'status', value: opt }),
      });
      await loadUnits();
    });
    dropdown.appendChild(item);
  });

  selected.addEventListener('click', e => {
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
  document.addEventListener('click', () => dropdown.style.display = 'none');

  wrapper.appendChild(selected);
  return wrapper;
}

// ── Trash cell ────────────────────────────────────────────────────────────────
function makeTrashCell(unit) {
  const td = document.createElement('td');
  td.style.cssText = 'width:32px; padding:0 4px; text-align:center; vertical-align:middle;';

  if (!pulloutMode) { td.innerHTML = '&nbsp;'; return td; }

  const btn = document.createElement('button');
  btn.title = 'Delete unit row';
  btn.style.cssText = `
    background:none; border:none; cursor:pointer; padding:4px;
    color:#dc2626; display:inline-flex; align-items:center; justify-content:center;
    border-radius:6px; transition:background 0.15s;
  `;
  btn.innerHTML = `<svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor"
    stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
    <polyline points="3 6 5 6 21 6"/>
    <path d="M19 6l-1 14a2 2 0 01-2 2H8a2 2 0 01-2-2L5 6"/>
    <path d="M10 11v6M14 11v6"/>
    <path d="M9 6V4a1 1 0 011-1h4a1 1 0 011 1v2"/>
  </svg>`;
  btn.addEventListener('mouseenter', () => btn.style.background = '#fee2e2');
  btn.addEventListener('mouseleave', () => btn.style.background = 'none');
  btn.addEventListener('click', e => {
    e.stopPropagation();
    showConfirm('Delete this unit? This will also remove its location and all assigned items.', async () => {
      const res = await fetch(`/api/unit/delete/${unit.id}`, { method: 'DELETE' });
      if (!res.ok) { showNotification('FAILED!', 'Failed to delete unit.'); return; }
      showNotification('SUCCESS!', 'Unit deleted successfully.');
      expandedUnits.delete(unit.id);
      await loadUnits();
    });
  });

  td.appendChild(btn);
  return td;
}

// ── Expand chevron cell ───────────────────────────────────────────────────────
function makeExpandCell(hasSubRows) {
  const td = document.createElement('td');
  td.classList.add('expand-cell');

  if (!hasSubRows) return td;

  const chev = document.createElement('span');
  chev.className   = 'expand-chevron';
  chev.textContent = '›';
  td.appendChild(chev);
  return td;
}

// ── Inline search (assign or replace) in a main-row cell ─────────────────────
function openInlineSearch(td, unit, type, isReplace, oldItemId = null) {
  td.innerHTML = '';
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
      const res   = await fetch(`/api/unitsearch/available/${type}?q=${encodeURIComponent(q)}`);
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
              ? { unitId: unit.id, column: type, oldItemId, newItemId: item.id }
              : { unitId: unit.id, column: type, itemId: item.id };
            const res2 = await fetch(url, {
              method: 'POST', headers: { 'Content-Type': 'application/json' },
              body: JSON.stringify(payload),
            });
            if (!res2.ok) showNotification('FAILED!', isReplace ? 'Failed to replace item.' : 'Failed to assign item.');
            else          showNotification('SUCCESS!', isReplace ? 'Item replaced.' : 'Item assigned.');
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

// ── Replace for a specific item chip (edit mode sub-row) ──────────────────────
function openReplaceForItem(anchor, unit, type, oldItemId) {
  const existing = document.getElementById('replace-item-popup');
  if (existing) existing.remove();

  const popup = document.createElement('div');
  popup.id = 'replace-item-popup';
  const rect = anchor.getBoundingClientRect();
  popup.style.cssText = `
    position:fixed; top:${rect.bottom + 4}px; left:${rect.left}px;
    background:#fff; border:1px solid #ddd; border-radius:8px;
    box-shadow:0 4px 12px rgba(0,0,0,.12); z-index:10000;
    min-width:160px; overflow:hidden;
  `;

  const input = document.createElement('input');
  input.type        = 'text';
  input.placeholder = 'Search item...';
  input.style.cssText = `
    width:100%; padding:7px 10px; border:none; border-bottom:1px solid #eee;
    font-size:12px; outline:none; box-sizing:border-box;
  `;

  const list = document.createElement('div');
  list.style.cssText = 'max-height:140px; overflow-y:auto;';

  popup.appendChild(input);
  popup.appendChild(list);
  document.body.appendChild(popup);
  input.focus();

  async function fetchAndRender(q) {
    const res   = await fetch(`/api/unitsearch/available/${type}?q=${encodeURIComponent(q)}`);
    const items = await res.json();
    list.innerHTML = '';
    items.forEach(item => {
      const div = document.createElement('div');
      div.textContent   = item.tag;
      div.style.cssText = 'padding:7px 10px;font-size:12px;cursor:pointer;';
      div.addEventListener('mouseenter', () => div.style.background = '#f0f5ff');
      div.addEventListener('mouseleave', () => div.style.background = '');
      div.addEventListener('mousedown', async e => {
        e.preventDefault();
        popup.remove();
        const res2 = await fetch('/api/unit/replaceitem', {
          method: 'POST', headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ unitId: unit.id, column: type, oldItemId, newItemId: item.id }),
        });
        if (!res2.ok) showNotification('FAILED!', 'Failed to replace item.');
        else          showNotification('SUCCESS!', 'Item replaced.');
        await loadUnits();
      });
      list.appendChild(div);
    });
    if (items.length === 0)
      list.innerHTML = '<div style="padding:8px 10px;font-size:11px;color:#bbb;">No inactive items</div>';
  }

  input.addEventListener('input', () => fetchAndRender(input.value));
  fetchAndRender('');

  setTimeout(() => {
    document.addEventListener('click', function handler(e) {
      if (!popup.contains(e.target)) { popup.remove(); document.removeEventListener('click', handler); }
    });
  }, 0);
}

// ── Inline tag edit ───────────────────────────────────────────────────────────
function openEditTag(unit, td) {
  const current = unit.pcSet || '';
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
    renderTable(searchInput.value);
    await fetch('/api/unit/updatetag', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ unitId: unit.id, tag: val }),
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

// ── Inline location edit ──────────────────────────────────────────────────────
function openInlineLocation(td, unit, col) {
  td.innerHTML  = '';
  td.style.overflow = 'visible';
  td.style.padding  = '0 4px';
  td.classList.add('editing');

  const input = document.createElement('input');
  input.type        = 'text';
  input.value       = unit[col] || '';
  input.placeholder = 'Search or create...';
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

  let chosen = null;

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
        list.style.display = q ? 'block' : 'none';
        if (q) list.innerHTML = `<div style="padding:8px 10px;font-size:11px;color:#4285f4;">"${q}" will be created</div>`;
      } else {
        items.forEach(item => {
          const opt = document.createElement('div');
          opt.textContent   = item.tag;
          opt.style.cssText = 'padding:7px 10px;font-size:12px;cursor:pointer;color:#222;';
          opt.addEventListener('mouseenter', () => opt.style.background = '#f0f5ff');
          opt.addEventListener('mouseleave', () => opt.style.background = '');
          opt.addEventListener('mousedown', e => {
            e.preventDefault();
            chosen = item; input.value = item.tag;
            list.style.display = 'none';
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
        unitId: unit.id, column: col,
        existingId: chosen ? chosen.id : null,
        newName:    chosen ? null       : typed,
      }),
    });
    if (!res.ok) showNotification('FAILED!', `Failed to update ${col}.`);
    else         showNotification('SUCCESS!', `${col.charAt(0).toUpperCase() + col.slice(1)} updated.`);
    await loadUnits();
  }

  input.addEventListener('focus',   () => fetchAndRender(input.value));
  input.addEventListener('input',   () => { chosen = null; fetchAndRender(input.value); });
  input.addEventListener('blur',    () => setTimeout(commit, 160));
  input.addEventListener('keydown', e => {
    if (e.key === 'Enter')  input.blur();
    if (e.key === 'Escape') { list.remove(); renderTable(searchInput.value); }
  });

  td.appendChild(input);
  input.focus(); input.select();
  fetchAndRender(input.value);
}

// ── Pull out ──────────────────────────────────────────────────────────────────
function doPullOut(unit, type, itemId) {
  showConfirm('Pull out this item?', async () => {
    const res = await fetch('/api/unit/pullout', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ unitId: unit.id, column: type, itemId }),
    });
    if (!res.ok) { showNotification('FAILED!', 'Failed to pull out item.'); return; }
    showNotification('SUCCESS!', 'Item pulled out.');
    await loadUnits();
  });
}

// ── Render table ──────────────────────────────────────────────────────────────
function renderTable(filter = '') {
  tbody.innerHTML = '';
  const q = filter.toLowerCase();
  const isActionMode = editMode || pulloutMode;

  // expand + trash + pcSet + categories + room + building + status
  const colCount = 2 + 1 + categoryMeta.length + 3;

  units.forEach((unit) => {
    if (q) {
      const searchable = [
        unit.pcSet, unit.room, unit.building, unit.status,
        ...categoryMeta.flatMap(c => catItems(unit, c.type).map(i => i.tag))
      ];
      if (!searchable.some(v => (v ?? '').toLowerCase().includes(q))) return;
    }

    const hasItems = categoryMeta.some(c => catItems(unit, c.type).length > 0);
    // In action modes, always show sub-rows (even if all slots empty)
    const hasSubRows = isActionMode ? categoryMeta.length > 0 : hasItems;

    // ── Main row ─────────────────────────────────────────────────────────────
    const tr = document.createElement('tr');
    tr.classList.add('unit-main-row');
    tr.dataset.unitId = unit.id;
    if (rowHasDefect(unit)) tr.style.background = '#fff8f8';

    const expandTd = makeExpandCell(hasSubRows);
    tr.appendChild(expandTd);

    tr.appendChild(makeTrashCell(unit));

    // PC Set cell
    const pcSetTd = document.createElement('td');
    pcSetTd.textContent      = unit.pcSet || '–';
    pcSetTd.style.fontWeight = '500';
    if (!unit.pcSet) pcSetTd.style.color = '#ccc';
    if (editMode) {
      pcSetTd.classList.add('draggable'); pcSetTd.style.cursor = 'pointer';
      pcSetTd.addEventListener('click', () => openEditTag(unit, pcSetTd));
    }
    tr.appendChild(pcSetTd);

    // Dynamic category cells
    categoryMeta.forEach(c => {
      const items = catItems(unit, c.type);
      const td    = document.createElement('td');
      td.dataset.type = c.type;

      if (items.length > 0) {
        td.appendChild(makeCatCellContent(items));

        if (editMode) {
          td.classList.add('draggable'); td.style.cursor = 'pointer';
          td.addEventListener('click', () => openInlineSearch(td, unit, c.type, true, items[0].itemId));
        } else if (pulloutMode) {
          td.classList.add('pullout-mode');
          td.addEventListener('click', () => doPullOut(unit, c.type, items[0].itemId));
        }
      } else {
        td.textContent = '–';
        td.style.color = '#ccc';
        td.classList.add('empty-cell');

        if (isActionMode) {
          td.textContent = '';
          const plus = makePlusIcon();
          plus.addEventListener('click', e => {
            e.stopPropagation();
            openInlineSearch(td, unit, c.type, false);
          });
          td.appendChild(plus);
        }
      }

      tr.appendChild(td);
    });

    // Room cell
    const roomTd = document.createElement('td');
    roomTd.textContent = unit.room || '–';
    if (!unit.room) roomTd.style.color = '#ccc';
    if (editMode) {
      roomTd.classList.add('draggable'); roomTd.style.cursor = 'pointer';
      roomTd.addEventListener('click', () => openInlineLocation(roomTd, unit, 'room'));
    }
    tr.appendChild(roomTd);

    // Building cell
    const buildingTd = document.createElement('td');
    buildingTd.textContent = unit.building || '–';
    if (!unit.building) buildingTd.style.color = '#ccc';
    if (editMode) {
      buildingTd.classList.add('draggable'); buildingTd.style.cursor = 'pointer';
      buildingTd.addEventListener('click', () => openInlineLocation(buildingTd, unit, 'building'));
    }
    tr.appendChild(buildingTd);

    // Status cell
    const statusTd = document.createElement('td');
    statusTd.style.overflow = 'visible';
    statusTd.appendChild(makeStatusCell(unit));
    tr.appendChild(statusTd);

    tbody.appendChild(tr);

    // ── Sub-rows ──────────────────────────────────────────────────────────────
    const subRows = buildSubRows(unit, colCount);

    // Restore expanded state across re-renders
    const isExpanded = expandedUnits.has(unit.id);

    if (hasSubRows) {
      const chev = expandTd.querySelector('.expand-chevron');

      if (isExpanded) {
        subRows.forEach(sr => sr.classList.add('visible'));
        if (chev) chev.classList.add('open');
      }

      tr.addEventListener('click', e => {
        if (e.target.closest('button, input, select, .plus-icon, .custom-status-dropdown')) return;
        const nowExpanded = !expandedUnits.has(unit.id);
        if (nowExpanded) expandedUnits.add(unit.id);
        else             expandedUnits.delete(unit.id);
        subRows.forEach(sr => sr.classList.toggle('visible', nowExpanded));
        if (chev) chev.classList.toggle('open', nowExpanded);
      });
    }

    subRows.forEach(sr => tbody.appendChild(sr));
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

// ── Search ────────────────────────────────────────────────────────────────────
searchInput.addEventListener('input', () => renderTable(searchInput.value));

// ── Register panel ────────────────────────────────────────────────────────────
const regOverlay  = document.getElementById('register-panel-overlay');
const regPanel    = document.getElementById('register-panel');
const regCloseBtn = document.getElementById('reg-panel-close');
const regCancelBtn = document.getElementById('reg-cancel-btn');
const regSaveBtn  = document.getElementById('reg-save-btn');

function openRegisterPanel() {
  buildRegisterCategoryFields();
  initRegDropdown('reg-building', 'reg-building-list', 'building');
  initRegDropdown('reg-room',     'reg-room-list',     'room');
  regOverlay.style.display = 'flex';
}

function closeRegisterPanel() {
  regOverlay.style.display = 'none';
  document.getElementById('reg-tag').value      = '';
  document.getElementById('reg-building').value = '';
  document.getElementById('reg-room').value     = '';
  document.querySelectorAll('.reg-cat-input').forEach(i => i.value = '');
  document.querySelectorAll('.reg-cat-hidden').forEach(i => i.value = '');
}

registerBtn.addEventListener('click',  openRegisterPanel);
regCloseBtn.addEventListener('click',  closeRegisterPanel);
regCancelBtn.addEventListener('click', closeRegisterPanel);
regOverlay.addEventListener('click', e => { if (e.target === regOverlay) closeRegisterPanel(); });

function buildRegisterCategoryFields() {
  const container = document.getElementById('reg-categories-list');
  container.innerHTML = '';

  categoryMeta.forEach(c => {
    const row = document.createElement('div');
    row.classList.add('reg-cat-row');

    const label = document.createElement('label');
    label.classList.add('reg-cat-label');
    label.textContent = c.displayName;

    const wrap = document.createElement('div');
    wrap.classList.add('reg-dropdown');

    const input = document.createElement('input');
    input.type        = 'text';
    input.classList.add('reg-input', 'reg-cat-input');
    input.dataset.type = c.type;
    input.placeholder = `Search ${c.displayName.toLowerCase()}...`;

    const hidden = document.createElement('input');
    hidden.type = 'hidden';
    hidden.classList.add('reg-cat-hidden');
    hidden.dataset.type = c.type;

    const listDiv = document.createElement('div');
    listDiv.classList.add('reg-dropdown-list');
    listDiv.style.display = 'none';

    wrap.appendChild(input);
    wrap.appendChild(hidden);
    wrap.appendChild(listDiv);
    row.appendChild(label);
    row.appendChild(wrap);
    container.appendChild(row);

    initRegItemDropdown(input, hidden, listDiv, c.type);
  });
}

function initRegDropdown(inputId, listId, col) {
  const input   = document.getElementById(inputId);
  const listDiv = document.getElementById(listId);

  input._chosen = null;

  async function fetchAndRender(q) {
    const res   = await fetch(`/api/unitsearch/available/${col}?q=${encodeURIComponent(q)}`);
    const items = await res.json();
    listDiv.innerHTML = '';

    if (items.length === 0 && q.trim()) {
      const notice = document.createElement('div');
      notice.classList.add('reg-dropdown-empty');
      notice.textContent = `"${q}" will be created as new ${col}`;
      listDiv.appendChild(notice);
      input._chosen = { id: null, newName: q.trim() };
    } else {
      input._chosen = null;
      items.forEach(item => {
        const div = document.createElement('div');
        div.classList.add('reg-dropdown-item');
        div.textContent = item.tag;
        div.addEventListener('mousedown', e => {
          e.preventDefault();
          input.value   = item.tag;
          input._chosen = { id: item.id, newName: null };
          listDiv.style.display = 'none';
        });
        listDiv.appendChild(div);
      });
    }

    listDiv.style.display = items.length > 0 || q.trim() ? 'block' : 'none';
  }

  input.addEventListener('focus', () => fetchAndRender(input.value));
  input.addEventListener('input', () => { input._chosen = null; fetchAndRender(input.value); });
  input.addEventListener('blur',  () => setTimeout(() => { listDiv.style.display = 'none'; }, 160));
}

function initRegItemDropdown(input, hidden, listDiv, type) {
  async function fetchAndRender(q) {
    const res   = await fetch(`/api/unitsearch/available/${type}?q=${encodeURIComponent(q)}`);
    const items = await res.json();
    listDiv.innerHTML = '';

    if (items.length === 0) {
      listDiv.innerHTML = '<div class="reg-dropdown-empty">No inactive items</div>';
    } else {
      items.forEach(item => {
        const div = document.createElement('div');
        div.classList.add('reg-dropdown-item');
        div.textContent = item.tag;
        div.addEventListener('mousedown', e => {
          e.preventDefault();
          input.value           = item.tag;
          hidden.value          = item.id;
          listDiv.style.display = 'none';
        });
        listDiv.appendChild(div);
      });
    }
    listDiv.style.display = 'block';
  }

  input.addEventListener('focus', () => fetchAndRender(input.value));
  input.addEventListener('input', () => { hidden.value = ''; fetchAndRender(input.value); });
  input.addEventListener('blur',  () => setTimeout(() => { listDiv.style.display = 'none'; }, 160));
}

regSaveBtn.addEventListener('click', async () => {
  const buildingInput = document.getElementById('reg-building');
  const roomInput     = document.getElementById('reg-room');
  const tagVal        = document.getElementById('reg-tag').value.trim();

  const buildingChosen = buildingInput._chosen;
  const roomChosen     = roomInput._chosen;

  if (!buildingInput.value.trim() || !roomInput.value.trim()) {
    showNotification('DENIED!', 'Building and Room are required.');
    return;
  }

  regSaveBtn.disabled    = true;
  regSaveBtn.textContent = 'Saving...';

  try {
    const regPayload = {
      tag:         tagVal || null,
      buildingId:  buildingChosen?.id      ?? null,
      roomId:      roomChosen?.id          ?? null,
      newBuilding: buildingChosen?.newName ?? (!buildingChosen ? buildingInput.value.trim() : null),
      newRoom:     roomChosen?.newName     ?? (!roomChosen     ? roomInput.value.trim()     : null),
    };

    const regRes = await fetch('/api/unit/register', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(regPayload),
    });

    if (!regRes.ok) {
      showNotification('FAILED!', 'Failed to register unit.');
      return;
    }

    const { unitId } = await regRes.json();

    const catHiddens = document.querySelectorAll('.reg-cat-hidden');
    for (const hidden of catHiddens) {
      const itemId = parseInt(hidden.value);
      if (!itemId) continue;
      await fetch('/api/unit/assignitem', {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ unitId, column: hidden.dataset.type, itemId }),
      });
    }

    showNotification('SUCCESS!', 'Unit registered successfully.');
    closeRegisterPanel();
    await loadUnits();
  } catch {
    showNotification('FAILED!', 'An error occurred while registering the unit.');
  } finally {
    regSaveBtn.disabled    = false;
    regSaveBtn.textContent = 'Register Unit';
  }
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

// ── Destructive confirm dialog ────────────────────────────────────────────────
// Like showConfirm but with a red confirm button, multi-line HTML message,
// and a separate cancel callback. Used for toggle OFF warnings.
function showDestructiveConfirm(message, onConfirm, onCancel) {
  const msgEl = document.getElementById('confirm-message');
  msgEl.innerHTML = message;

  // Style the yes button as destructive
  confirmYes.style.cssText = `
    background:#dc2626; color:#fff; border:none;
    border-radius:8px; padding:8px 20px; font-size:13px;
    font-weight:600; cursor:pointer;
  `;
  confirmYes.textContent = 'Remove category';

  const cleanup = () => {
    confirmOverlay.classList.remove('active');
    // Restore button to its original stylesheet-driven state
    confirmYes.removeAttribute('style');
    confirmYes.textContent = 'Yes';
    msgEl.innerHTML        = '';
    confirmYes.removeEventListener('click', onYes);
    confirmNo.removeEventListener('click', onNo);
    confirmOverlay.removeEventListener('click', onOutside);
  };

  const onYes     = () => { cleanup(); onConfirm(); };
  const onNo      = () => { cleanup(); if (onCancel) onCancel(); };
  const onOutside = e  => { if (e.target === confirmOverlay) { cleanup(); if (onCancel) onCancel(); } };

  confirmYes.addEventListener('click', onYes);
  confirmNo.addEventListener('click', onNo);
  confirmOverlay.addEventListener('click', onOutside);
  confirmOverlay.classList.add('active');
}

// ── Skeleton ──────────────────────────────────────────────────────────────────
function hideSkeleton() {
  const skeleton = document.getElementById('skeleton-overlay');
  if (skeleton) {
    skeleton.style.opacity    = '0';
    skeleton.style.transition = 'opacity 0.3s ease';
    setTimeout(() => {
      skeleton.remove();
      document.getElementById('real-content').style.display  = 'flex';
      document.querySelector('.table-wrap').style.display    = 'block';
    }, 300);
  }
}

// ── Init ──────────────────────────────────────────────────────────────────────
window.addEventListener('DOMContentLoaded', () => {
  loadUnits()
    .then(hideSkeleton)
    .catch(hideSkeleton)
    .finally(hideSkeleton);
});

// ── Notifications ─────────────────────────────────────────────────────────────
function showNotification(title, message, duration = 3000) {
  const card = document.createElement('div');
  card.className = 'notification-card';
  card.innerHTML = `
    <span class="corner tl"></span><span class="corner tr"></span>
    <span class="corner bl"></span><span class="corner br"></span>
    <p class="notif-title">${title}</p><hr>
    <p class="notif-message">${message}</p>
  `;
  document.body.appendChild(card);
  repositionNotifs();
  requestAnimationFrame(() => requestAnimationFrame(() => card.classList.add('show')));

  function dismiss() {
    card.classList.remove('show'); card.classList.add('hide');
    card.addEventListener('transitionend', () => { card.remove(); repositionNotifs(); }, { once: true });
  }
  card.addEventListener('click', dismiss);
  setTimeout(dismiss, duration);
}

function repositionNotifs() {
  let offset = 70;
  document.querySelectorAll('.notification-card').forEach(c => {
    c.style.top = offset + 'px';
    offset += c.offsetHeight + 10;
  });
}

// ── Manage Categories Panel ───────────────────────────────────────────────────

const managePanelOverlay  = document.getElementById('manage-panel-overlay');
const managePanelCloseBtn = document.getElementById('manage-panel-close');
const manageCategoriesBtn = document.getElementById('manage-categories-btn');

manageCategoriesBtn.addEventListener('click',  openManagePanel);
managePanelCloseBtn.addEventListener('click',  closeManagePanel);
managePanelOverlay.addEventListener('click', e => {
  if (e.target === managePanelOverlay) closeManagePanel();
});

async function openManagePanel() {
  await renderManageCategoryList();
  managePanelOverlay.style.display = 'flex';
}

function closeManagePanel() {
  managePanelOverlay.style.display = 'none';
}

async function renderManageCategoryList() {
  const container = document.getElementById('manage-categories-list');
  container.innerHTML = '<p style="font-size:12px;color:#9ca3af;padding:8px 0;">Loading...</p>';

  const res  = await fetch('/api/unit/categories');
  const data = await res.json();

  container.innerHTML = '';

  if (data.length === 0) {
    container.innerHTML = '<p style="font-size:12px;color:#9ca3af;padding:8px 0;">No categories found.</p>';
    return;
  }

  data.forEach(cat => {
    const row = document.createElement('div');
    row.classList.add('manage-cat-row');

    // Left side — name + type key
    const info = document.createElement('div');

    const name = document.createElement('div');
    name.classList.add('manage-cat-name');
    name.textContent = cat.displayName;

    const typeKey = document.createElement('div');
    typeKey.classList.add('manage-cat-type');
    typeKey.textContent = cat.type;

    info.appendChild(name);
    info.appendChild(typeKey);

    // Right side — toggle switch
    const label = document.createElement('label');
    label.classList.add('toggle-switch');
    label.title = cat.isCoreType ? 'Remove from units' : 'Add to units';

    const checkbox = document.createElement('input');
    checkbox.type    = 'checkbox';
    checkbox.checked = cat.isCoreType;

    const slider = document.createElement('span');
    slider.classList.add('toggle-slider');

    label.appendChild(checkbox);
    label.appendChild(slider);

    checkbox.addEventListener('change', async () => {
      // ── Toggle ON — no warning, just proceed ────────────────────────────
      if (checkbox.checked) {
        checkbox.disabled = true;

        const res = await fetch('/api/unit/togglecategory', {
          method:  'POST',
          headers: { 'Content-Type': 'application/json' },
          body:    JSON.stringify({ type: cat.type, isCore: true }),
        });

        if (!res.ok) {
          checkbox.checked  = false;
          checkbox.disabled = false;
          showNotification('FAILED!', `Failed to enable "${cat.displayName}".`);
          return;
        }

        checkbox.disabled = false;
        label.title = 'Remove from units';
        showNotification('SUCCESS!', `"${cat.displayName}" added to units.`);
        await loadUnits();
        return;
      }

      // ── Toggle OFF — precheck first, then show destructive warning ───────

      // Revert checkbox visually while the confirm dialog is open
      // (user hasn't confirmed yet)
      checkbox.checked  = true;
      checkbox.disabled = true;

      let assignedItems = 0;
      try {
        const pre = await fetch(`/api/unit/toggleprecheck/${encodeURIComponent(cat.type)}`);
        if (pre.ok) ({ assignedItems } = await pre.json());
      } catch { /* proceed with 0 if precheck fails */ }

      checkbox.disabled = false;

      // Build the HTML warning message
      const itemWarning = assignedItems > 0
        ? `<p style="margin:0 0 8px;padding:6px 10px;background:#fef2f2;border-left:3px solid #dc2626;border-radius:4px;font-size:12px;color:#991b1b;">
             ⚠ <strong>${assignedItems} item${assignedItems !== 1 ? 's are' : ' is'} currently assigned</strong> and will be set to inactive.
           </p>`
        : '';

      const message = `
        ${itemWarning}
        <p style="margin:0 0 6px;font-size:13px;">Removing <strong>${cat.displayName}</strong> from units will:</p>
        <ul style="margin:0 0 8px;padding-left:18px;font-size:12px;color:#374151;line-height:1.7;">
          <li>Set all assigned items to <strong>inactive</strong></li>
          <li>Drop the mapping table <code>u${cat.type}</code></li>
          <li>Remove the <code>${cat.type}_id</code> column from <code>units</code></li>
        </ul>
        <p style="margin:0;font-size:11px;color:#6b7280;">
          ✓ Item data in the <code>${cat.type}</code> table itself is <strong>not deleted</strong>.
        </p>
      `;

      showDestructiveConfirm(
        message,
        // onConfirm
        async () => {
          checkbox.disabled = true;

          const res = await fetch('/api/unit/togglecategory', {
            method:  'POST',
            headers: { 'Content-Type': 'application/json' },
            body:    JSON.stringify({ type: cat.type, isCore: false }),
          });

          if (!res.ok) {
            checkbox.checked  = true;
            checkbox.disabled = false;
            showNotification('FAILED!', `Failed to disable "${cat.displayName}".`);
            return;
          }

          checkbox.checked  = false;
          checkbox.disabled = false;
          label.title = 'Add to units';
          showNotification('SUCCESS!', `"${cat.displayName}" removed from units.`);
          await loadUnits();
        },
        // onCancel — checkbox was already reverted to true above, nothing to do
        () => {}
      );
    });

    row.appendChild(info);
    row.appendChild(label);
    container.appendChild(row);
  });
}