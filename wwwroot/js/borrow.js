const tabBtns = document.querySelectorAll('.tab-btn');
const filterBtns = document.querySelectorAll('.filter-btn');
const tbody = document.getElementById('borrow-tbody');
const itemsGrid = document.getElementById('items-grid');

let activeFilter = 'request';

const recordFilters = document.getElementById('record-filters');

tabBtns.forEach(btn => {
  btn.addEventListener('click', () => {
    tabBtns.forEach(b => b.classList.remove('active'));
    btn.classList.add('active');

    document.querySelectorAll('.tab-content').forEach(c => c.style.display = 'none');
    document.getElementById('tab-' + btn.dataset.tab + '-content').style.display = 'block';

    recordFilters.style.display = btn.dataset.tab === 'record' ? 'flex' : 'none';

    if (btn.dataset.tab === 'items') loadItems();
    if (btn.dataset.tab === 'record') loadRecords();
  });
});

filterBtns.forEach(btn => {
  btn.addEventListener('click', () => {
    filterBtns.forEach(b => b.classList.remove('active'));
    btn.classList.add('active');
    activeFilter = btn.dataset.filter;
    switchTableHead(activeFilter);
    loadRecords();
  });
});



async function loadItems() {
  const response = await fetch('/api/items');
  const data = await response.json();
  itemsGrid.innerHTML = '';

  document.getElementById('count-items').textContent = data.length;

  data.forEach((item) => {
    const card = document.createElement('div');
    card.classList.add('item-card');
    card.style.cursor = 'pointer';

    const imgWrapper = document.createElement('div');
imgWrapper.classList.add('item-card-img');

if (item.has_image) {
  const imgEl = document.createElement('img');
  imgEl.alt = item.name;
  imgEl.src = `/api/items/${item.id}/pic`;
  imgWrapper.appendChild(imgEl);
} else {
  const placeholder = document.createElement('div');
  placeholder.textContent = 'Tap to edit';

  placeholder.style.cssText = `
    width: 100%;
    height: 200px;
    background: #e4e4e4;
    color: #000000;
    display: flex;
    align-items: center;
    justify-content: center;
    font-size: 15px;
    font-weight: 500;
    border-radius: 10px;
    cursor: pointer;
    user-select: none;
    letter-spacing: 0.5px;
  ;



  imgWrapper.appendChild(placeholder);
}



    const nameEl = document.createElement('p');
    nameEl.classList.add('item-card-name');
    nameEl.textContent = item.name;

    const stockEl = document.createElement('p');
    stockEl.classList.add('item-card-stock');
    stockEl.textContent = `Stock : ${item.stock}`;

    card.appendChild(imgWrapper);
    card.appendChild(nameEl);
    card.appendChild(stockEl);

    card.addEventListener('click', () => {
      openItemEditPopup(item.id, item.raw_name, item.name, item.is_deletable);
    });

    itemsGrid.appendChild(card);
  });
}

function makeYearSeparator(year, colCount) {
  const tr = document.createElement('tr');
  tr.classList.add('year-separator');
  const td = document.createElement('td');
  td.setAttribute('colspan', colCount);
  td.textContent = year;
  tr.appendChild(td);
  return tr;
}

function statusBadge(status) {
  const map = {
    'borrowed':      'pending-return',
    'returnpending': 'pending-return',
    'returned':      'returned',
    'resolved':      'returned',
    'reserved':      'request',
    'lost':          'lost',
    'damaged':       'damaged'
  };
  const key = (status || '').toLowerCase();
  const cls = map[key] || '';
  const label = key === 'borrowed'      ? 'Borrowed'
              : key === 'returnpending' ? 'Pending Return'
              : key === 'reserved'      ? 'Reserved'
              : key === 'returned'      ? 'Returned'
              : key === 'resolved'      ? 'Resolved'
              : key === 'lost'          ? 'Lost'
              : key === 'damaged'       ? 'Damaged'
              : status ?? 'N/A';
  return `<button class="status-badge ${cls}">${label}</button>`;
}

async function loadCounts() {
  try {
    const response = await fetch('/api/record/counts');
    const data = await response.json();
    document.getElementById('count-records').textContent = data.request + data.tobeclaimed + data.borrowed + data.pending + data.returned + data.defect;
    document.getElementById('fc-request').textContent     = data.request;
    document.getElementById('fc-tobeclaimed').textContent = data.tobeclaimed;
    document.getElementById('fc-borrowed').textContent    = data.borrowed;
    document.getElementById('fc-pending').textContent     = data.pending;
    document.getElementById('fc-returned').textContent    = data.returned;
    document.getElementById('fc-defect').textContent      = data.defect;
  } catch (e) {
    console.error('Failed to load counts:', e);
  }
}

// ─── Tag row builder ─────────────────────────────────────────────────────────
// cells: array of { html, cls? } — the non-tag columns in order
// tagIndex: position (0-based) where the tag <td> should be inserted
function buildRows(r, cells, tagIndex) {
  const tags = (r.tags && r.tags.length > 0) ? r.tags : [null];
  const rowCount = tags.length;
  const rows = [];

  tags.forEach((tag, i) => {
    const tr = document.createElement('tr');
    tr.dataset.recordId = r.id;
    if (i > 0) tr.classList.add('tag-subrow');

    if (i === 0) {
      cells.forEach(({ html, cls }) => {
        const td = document.createElement('td');
        if (rowCount > 1) td.rowSpan = rowCount;
        if (cls) td.className = cls;
        td.innerHTML = html;
        tr.appendChild(td);
      });
    }

    const tagTd = document.createElement('td');
    tagTd.className = 'tags-cell';
    tagTd.innerHTML = tag
      ? `<span class="tag-badge">${tag}</span>`
      : `<span style="color:#aaa;">-</span>`;

    if (i === 0) {
      // insert tag cell at the correct column index
      const ref = tr.children[tagIndex] ?? null;
      tr.insertBefore(tagTd, ref);
    } else {
      tr.appendChild(tagTd);
    }

    rows.push(tr);
  });

  return rows;
}

// ─── Listener attachment ─────────────────────────────────────────────────────
function attachListeners(tr, r) {
  tr.querySelector('.accept-btn')?.addEventListener('click', e => { e.stopPropagation(); handleAcceptRequest(r.id); });
  tr.querySelector('.decline-btn')?.addEventListener('click', e => { e.stopPropagation(); handleDeclineRequest(r.id); });
  tr.querySelector('.release-btn')?.addEventListener('click', e => { e.stopPropagation(); handleRelease(r.id); });
  tr.querySelector('.cancel-btn')?.addEventListener('click', e => { e.stopPropagation(); handleCancelClaim(r.id); });
  tr.querySelector('.return-btn')?.addEventListener('click', e => { e.stopPropagation(); handleAcceptReturn(r.id); });
  tr.querySelector('.lost-btn')?.addEventListener('click', e => { e.stopPropagation(); handleMarkLost(r.id); });
  tr.querySelector('.damaged-btn')?.addEventListener('click', e => { e.stopPropagation(); handleMarkDamaged(r.id); });
  tr.querySelector('.resolve-btn')?.addEventListener('click', e => { e.stopPropagation(); handleResolve(r.id); });
}

async function loadRecords() {
  try {
    const response = await fetch(`/api/record/list?filter=${activeFilter}`);
    const data = await response.json();
    tbody.innerHTML = '';

    if (!Array.isArray(data)) { console.error('Unexpected response:', data); return; }

    let lastYear = null;
    const colCount = activeFilter === 'returned'    ? 11
                   : activeFilter === 'pending'     ? 10
                   : activeFilter === 'borrowed'    ? 10
                   : activeFilter === 'tobeclaimed' ? 7
                   : activeFilter === 'defect'      ? 11
                   : 7; // request

    data.forEach(r => {
      const year = r.year_group;
      if (year !== lastYear) {
        tbody.appendChild(makeYearSeparator(year, colCount));
        lastYear = year;
      }

      // ── REQUEST: no tags, plain single row ──────────────────────────────
      if (activeFilter === 'request') {
        const tr = document.createElement('tr');
        tr.dataset.recordId = r.id;
        tr.innerHTML = `
          <td>${r.name ?? 'N/A'}</td>
          <td>${r.id_number ?? 'N/A'}</td>
          <td>${r.year_section ?? 'N/A'}</td>
          <td>${r.issued_item ?? 'N/A'}</td>
          <td>${r.quantity ?? 'N/A'}</td>
          <td>${r.date_created ?? 'N/A'}</td>
          <td>
            <button class="action-btn accept-btn" data-id="${r.id}">Accept Request</button>
            <button class="action-btn decline-btn" data-id="${r.id}">Decline</button>
          </td>
        `;
        attachListeners(tr, r);
        tbody.appendChild(tr);
        return;
      }

      // ── TO BE CLAIMED ────────────────────────────────────────────────────
      let cells = [];
      const tagIndex = 5; // tag column sits after quantity in all tabbed views

      if (activeFilter === 'tobeclaimed') {
        cells = [
          { html: r.name ?? 'N/A' },
          { html: r.id_number ?? 'N/A' },
          { html: r.year_section ?? 'N/A' },
          { html: r.issued_item ?? 'N/A' },
          { html: r.quantity ?? 'N/A' },
          // tag injected at index 5
          { html: r.released_by ?? 'N/A' },
          { html: `<button class="action-btn release-btn" data-id="${r.id}">Release</button>
                   <button class="action-btn cancel-btn" data-id="${r.id}">Cancel</button>` },
        ];

      // ── BORROWED ─────────────────────────────────────────────────────────
      } else if (activeFilter === 'borrowed') {
        cells = [
          { html: r.name ?? 'N/A' },
          { html: r.id_number ?? 'N/A' },
          { html: r.year_section ?? 'N/A' },
          { html: r.issued_item ?? 'N/A' },
          { html: r.quantity ?? 'N/A' },
          // tag injected at index 5
          { html: r.released_by ?? 'N/A' },
          { html: r.date_issued ?? 'N/A' },
          { html: r.due_date ?? 'N/A' },
          { html: statusBadge(r.status) },
        ];

      // ── PENDING RETURN ───────────────────────────────────────────────────
      } else if (activeFilter === 'pending') {
        const isReturnPending = (r.status ?? '').toLowerCase() === 'returnpending';
        cells = [
          { html: r.name ?? 'N/A' },
          { html: r.id_number ?? 'N/A' },
          { html: r.year_section ?? 'N/A' },
          { html: r.issued_item ?? 'N/A' },
          { html: r.quantity ?? 'N/A' },
          // tag injected at index 5
          { html: r.released_by ?? 'N/A' },
          { html: r.date_issued ?? 'N/A' },
          { html: r.due_date ?? 'N/A' },
          { html: isReturnPending
              ? `<button class="action-btn return-btn" data-id="${r.id}">Accept Return</button>
                 <button class="action-btn lost-btn" data-id="${r.id}">Mark as Lost</button>
                 <button class="action-btn damaged-btn" data-id="${r.id}">Mark as Damaged</button>`
              : statusBadge(r.status) },
        ];

      // ── LOST / DAMAGED ───────────────────────────────────────────────────
      } else if (activeFilter === 'defect') {
        cells = [
          { html: r.name ?? 'N/A' },
          { html: r.id_number ?? 'N/A' },
          { html: r.year_section ?? 'N/A' },
          { html: r.issued_item ?? 'N/A' },
          { html: r.quantity ?? 'N/A' },
          // tag injected at index 5
          { html: r.released_by ?? 'N/A' },
          { html: r.date_issued ?? 'N/A' },
          { html: r.due_date ?? 'N/A' },
          { html: statusBadge(r.status) },
          { html: `<button class="action-btn resolve-btn" data-id="${r.id}">Resolve</button>` },
        ];

      // ── RETURNED / RESOLVED ──────────────────────────────────────────────
      } else {
        cells = [
          { html: r.name ?? 'N/A' },
          { html: r.id_number ?? 'N/A' },
          { html: r.year_section ?? 'N/A' },
          { html: r.issued_item ?? 'N/A' },
          { html: r.quantity ?? 'N/A' },
          // tag injected at index 5
          { html: r.released_by ?? 'N/A' },
          { html: r.date_issued ?? 'N/A' },
          { html: r.due_date ?? 'N/A' },
          { html: r.date_of_return ?? 'N/A' },
          { html: statusBadge(r.status) },
        ];
      }

      buildRows(r, cells, tagIndex).forEach(row => {
        attachListeners(row, r);
        tbody.appendChild(row);
      });
    });
  } catch (e) {
    console.error('Failed to load records:', e);
  }
}

// Default to Record tab
document.querySelector('[data-tab="record"]').click();

// Default record filter to request
activeFilter = 'request';
switchTableHead('request');
document.querySelector('[data-filter="request"]').classList.add('active');
document.querySelector('[data-filter="pending"]').classList.remove('active');


// ─── item card edit popup ────────────────────────────────────────────────────
async function openItemEditPopup(itemId, itemName, displayName, isDeletable) {
  const existing = document.getElementById('item-edit-overlay');
  if (existing) existing.remove();

  const modal = document.createElement('div');
  modal.id = 'item-edit-overlay';
  modal.style.cssText = `
    position:fixed; top:0; left:0; width:100%; height:100%;
    background:rgba(0,0,0,0.3); display:flex;
    justify-content:center; align-items:center; z-index:99;
  `;

  modal.innerHTML = `
    <div style="background:white; border-radius:12px; width:400px; overflow:hidden; box-shadow:0 8px 24px rgba(0,0,0,0.15);">
      <div style="background:#282828; padding:14px 16px; display:flex; justify-content:space-between; align-items:center;">
        <span style="color:white; font-size:14px; font-weight:500;">Edit Item</span>
        <button id="item-edit-close" style="background:none; border:none; color:white; font-size:18px; cursor:pointer;">✕</button>
      </div>
      <div style="padding:20px; display:flex; flex-direction:column; gap:14px;">
        <div>
          <p style="font-size:12px; color:#686868; margin-bottom:6px;">Display Name</p>
          <input id="item-edit-name" style="width:100%; padding:9px 12px; border:1px solid #ddd; border-radius:8px; font-size:14px; box-sizing:border-box;"
            value="${displayName ?? ''}">
        </div>
        <div>
          <p style="font-size:12px; color:#686868; margin-bottom:6px;">Photo</p>
          <input id="item-edit-pic" type="file" accept="${image/*}" style="width:100%; font-size:13px;">
        </div>
      </div>
      <div style="padding:0 20px 20px; display:flex; gap:10px; justify-content:${isDeletable ? 'space-between' : 'flex-end'};">
        ${isDeletable ? `<button id="item-delete-btn" style="padding:9px 20px; border-radius:8px; border:none; background:#991B1B; color:white; font-size:13px; cursor:pointer;">Delete Type</button>` : ''}
        <div style="display:flex; gap:10px;">
          <button id="item-edit-cancel" style="padding:9px 20px; border-radius:8px; border:1px solid #ddd; background:white; font-size:13px; cursor:pointer;">Cancel</button>
          <button id="item-edit-save" style="padding:9px 20px; border-radius:8px; border:none; background:#282828; color:white; font-size:13px; cursor:pointer;">Save</button>
        </div>
      </div>
    </div>
  `;

  document.body.appendChild(modal);

  document.getElementById('item-edit-close').addEventListener('click', () => modal.remove());
  document.getElementById('item-edit-cancel').addEventListener('click', () => modal.remove());
  modal.addEventListener('click', (e) => { if (e.target === modal) modal.remove(); });

  document.getElementById('item-edit-save').addEventListener('click', async () => {
    const formData = new FormData();
    formData.append('displayName', document.getElementById('item-edit-name').value);
    const picFile = document.getElementById('item-edit-pic').files[0];
    if (picFile) formData.append('pic', picFile);

    const res = await fetch(`/api/editdelete/${itemId}/edit`, { method: 'PUT', body: formData });
    if (res.ok) {
      modal.remove();
      loadItems(); }
    else
      showNotification('Error!', 'Failed to save changes. Please try again.');

  });

  if (isDeletable) {
    document.getElementById('item-delete-btn').addEventListener('click', () => {
      if (!confirm(`Step 1 of 3: Are you sure you want to delete the type "${displayName}"?`)) return;
      if (!confirm(`Step 2 of 3: This will permanently delete the table and ALL its data. Continue?`)) return;

      const typed = prompt(`Step 3 of 3: Type "${itemName}" to confirm deletion:`);
      if (typed !== itemName) { alert('Name did not match. Deletion cancelled.'); return; }

      fetch(`/api/editdelete/${itemId}/delete`, { method: 'DELETE' })
        .then(res => {
          if (res.ok) { modal.remove(); loadItems(); }
          else alert('Failed to delete type.');
        });
    });
  }
}

function switchTableHead(filter) {
  document.getElementById('thead-request').style.display     = filter === 'request'     ? '' : 'none';
  document.getElementById('thead-tobeclaimed').style.display = filter === 'tobeclaimed' ? '' : 'none';
  document.getElementById('thead-borrowed').style.display    = filter === 'borrowed'    ? '' : 'none';
  document.getElementById('thead-pending').style.display     = filter === 'pending'     ? '' : 'none';
  document.getElementById('thead-returned').style.display    = filter === 'returned'    ? '' : 'none';
  document.getElementById('thead-defect').style.display      = filter === 'defect'      ? '' : 'none';
}

// ─── Accept Request popup ────────────────────────────────────────────────────
async function handleAcceptRequest(borrowId) {
  const res = await fetch(`/api/borrowaction/${borrowId}/available-items`);
  if (!res.ok) { alert('Failed to load available items.'); return; }
  const data = await res.json();

  const existing = document.getElementById('accept-request-overlay');
  if (existing) existing.remove();

  const modal = document.createElement('div');
  modal.id = 'accept-request-overlay';
  modal.style.cssText = `
    position:fixed; top:0; left:0; width:100%; height:100%;
    background:rgba(0,0,0,0.3); display:flex;
    justify-content:center; align-items:center; z-index:99;
  `;

  modal.innerHTML = `
    <div style="background:white; border-radius:12px; width:420px; overflow:hidden; box-shadow:0 8px 24px rgba(0,0,0,0.15);">
      <div style="background:#282828; padding:14px 16px; display:flex; justify-content:space-between; align-items:center;">
        <span style="color:white; font-size:14px; font-weight:500;">Accept Request — ${data.display_name}</span>
        <button id="ar-close" style="background:none; border:none; color:white; font-size:18px; cursor:pointer;">✕</button>
      </div>
      <div style="padding:20px; display:flex; flex-direction:column; gap:14px;">
        <div>
          <p style="font-size:12px; color:#686868; margin-bottom:4px;">
            Select Items (Tags)
            <span style="color:#999;">— requested: ${data.quantity}, available: ${data.items.length}</span>
          </p>
          <div id="ar-selected-tags" style="display:flex; flex-wrap:wrap; gap:6px; min-height:32px; margin-bottom:8px;"></div>
          <input id="ar-search" placeholder="Search tag..." autocomplete="off"
            style="width:100%; padding:9px 12px; border:1px solid #ddd; border-radius:8px; font-size:14px; box-sizing:border-box;">
          <div id="ar-dropdown" style="border:1px solid #ddd; border-top:none; border-radius:0 0 8px 8px; max-height:160px; overflow-y:auto; display:none;"></div>
        </div>
        <div>
          <p style="font-size:12px; color:#686868; margin-bottom:6px;">Released By</p>
          <input id="ar-released-by" placeholder="Enter full name..."
            style="width:100%; padding:9px 12px; border:1px solid #ddd; border-radius:8px; font-size:14px; box-sizing:border-box;">
        </div>
        <div>
          <p style="font-size:12px; color:#686868; margin-bottom:6px;">Due Date</p>
          <input id="ar-due-date" type="date"
            style="width:100%; padding:9px 12px; border:1px solid #ddd; border-radius:8px; font-size:14px; box-sizing:border-box;">
        </div>
      </div>
      <div style="padding:0 20px 20px; display:flex; gap:10px; justify-content:flex-end;">
        <button id="ar-cancel" style="padding:9px 20px; border-radius:8px; border:1px solid #ddd; background:white; font-size:13px; cursor:pointer;">Cancel</button>
        <button id="ar-confirm" style="padding:9px 20px; border-radius:8px; border:none; background:#282828; color:white; font-size:13px; cursor:pointer;">Confirm</button>
      </div>
    </div>
  `;

  document.body.appendChild(modal);

  const searchInput  = document.getElementById('ar-search');
  const dropdown     = document.getElementById('ar-dropdown');
  const selectedTags = document.getElementById('ar-selected-tags');
  const maxSelect    = data.quantity;
  const allItems     = data.items;
  let selectedIds    = [];

  function renderTags() {
    selectedTags.innerHTML = '';
    selectedIds.forEach(item => {
      const chip = document.createElement('div');
      chip.style.cssText = `
        display:inline-flex; align-items:center; gap:4px;
        background:#f0f0f0; border-radius:6px; padding:4px 10px; font-size:13px;
      `;
      chip.innerHTML = `${item.tag} <span data-id="${item.id}" style="cursor:pointer; color:#999; font-size:15px;">✕</span>`;
      chip.querySelector('span').addEventListener('click', () => {
        selectedIds = selectedIds.filter(i => i.id !== item.id);
        renderTags();
        renderDropdown(searchInput.value);
      });
      selectedTags.appendChild(chip);
    });
  }

  function renderDropdown(query) {
    const alreadySelected = selectedIds.map(i => i.id);
    const filtered = allItems.filter(i =>
      !alreadySelected.includes(i.id) &&
      (i.tag ?? '').toLowerCase().includes(query.toLowerCase())
    );
    dropdown.innerHTML = '';
    if (filtered.length === 0 || selectedIds.length >= maxSelect) {
      dropdown.style.display = 'none';
      return;
    }
    filtered.forEach(i => {
      const div = document.createElement('div');
      div.textContent = i.tag ?? `ID: ${i.id}`;
      div.style.cssText = 'padding:9px 12px; cursor:pointer; font-size:14px;';
      div.addEventListener('mouseenter', () => div.style.background = '#f5f5f5');
      div.addEventListener('mouseleave', () => div.style.background = 'white');
      div.addEventListener('click', () => {
        selectedIds.push({ id: i.id, tag: i.tag ?? `ID: ${i.id}` });
        searchInput.value = '';
        dropdown.style.display = 'none';
        renderTags();
        renderDropdown('');
      });
      dropdown.appendChild(div);
    });
    dropdown.style.display = 'block';
  }

  searchInput.addEventListener('input', () => renderDropdown(searchInput.value));
  searchInput.addEventListener('focus', () => renderDropdown(searchInput.value));
  document.addEventListener('mousedown', (e) => {
    if (!searchInput.contains(e.target) && !dropdown.contains(e.target))
      dropdown.style.display = 'none';
  });

  document.getElementById('ar-close').addEventListener('click', () => modal.remove());
  document.getElementById('ar-cancel').addEventListener('click', () => modal.remove());
  modal.addEventListener('click', (e) => { if (e.target === modal) modal.remove(); });

  document.getElementById('ar-confirm').addEventListener('click', async () => {
    if (selectedIds.length === 0) { alert('Please select at least one item.'); return; }
    const releasedBy = document.getElementById('ar-released-by').value.trim();
    if (!releasedBy) { alert('Please enter the name of who is releasing.'); return; }
    const dueDate = document.getElementById('ar-due-date').value;
    if (!dueDate) { alert('Please set a due date.'); return; }

    const res = await fetch(`/api/borrowaction/${borrowId}/accept-request`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        itemIds: selectedIds.map(i => i.id),
        releasedBy,
        dueDate
      })
    });

    if (res.ok) { modal.remove(); loadRecords(); loadCounts(); }
    else alert('Failed to accept request.');
  });
}

async function handleDeclineRequest(borrowId) {
  if (!confirm('Decline this request? This cannot be undone.')) return;
  const res = await fetch(`/api/borrowaction/${borrowId}/decline-request`, { method: 'POST' });
  if (res.ok) { loadRecords(); loadCounts(); }
  else alert('Failed to decline request.');
}

async function handleRelease(recordId) {
  if (!confirm('Confirm release — mark this item as borrowed?')) return;
  const res = await fetch(`/api/borrowaction/${recordId}/release`, { method: 'POST' });
  if (res.ok) { loadRecords(); loadCounts(); }
  else alert('Failed to release item.');
}

async function handleCancelClaim(recordId) {
  if (!confirm('Cancel this claim? Tags will be returned to available and the request will go back to pending.')) return;
  const res = await fetch(`/api/borrowaction/${recordId}/cancel-claim`, { method: 'POST' });
  if (res.ok) { loadRecords(); loadCounts(); loadItems(); }
  else alert('Failed to cancel claim.');
}

async function handleAcceptReturn(recordId) {
  if (!confirm('Confirm return of this item?')) return;
  const res = await fetch(`/api/borrowaction/${recordId}/accept-return`, { method: 'POST' });
  if (res.ok) { loadRecords(); loadCounts(); loadItems(); }
  else alert('Failed to accept return.');
}

async function handleMarkLost(recordId) {
  if (!confirm('Mark this item as lost? The item status will be set to Lost.')) return;
  const res = await fetch(`/api/borrowaction/${recordId}/mark-lost`, { method: 'POST' });
  if (res.ok) { loadRecords(); loadCounts(); loadItems(); }
  else alert('Failed to mark item as lost.');
}

async function handleMarkDamaged(recordId) {
  if (!confirm('Mark this item as damaged/returned defective? The item status will be set to Defect.')) return;
  const res = await fetch(`/api/borrowaction/${recordId}/mark-damaged`, { method: 'POST' });
  if (res.ok) { loadRecords(); loadCounts(); loadItems(); }
  else alert('Failed to mark item as damaged.');
}

async function handleResolve(recordId) {
  if (!confirm('Mark this as resolved? The record will move to Returned / Resolved.')) return;
  const res = await fetch(`/api/borrowaction/${recordId}/resolve`, { method: 'POST' });
  if (res.ok) { loadRecords(); loadCounts(); }
  else alert('Failed to resolve record.');
}

/*
REMOVE THIS COMMENT LATER WHEN USING LOCAL DB TO AVOID UNNECESSARY LOADS ON OUR REMOTE DB.
setInterval(() => {
  loadRecords();
  loadCounts();
  loadItems();
}, 30000);*/

function hideBorrowSkeleton() {
  const sk = document.getElementById('skeleton-overlay'); // ✅ fixed ID
  if (!sk) return;
  sk.style.opacity    = '0';
  sk.style.transition = 'opacity 0.3s ease';
  setTimeout(() => sk.remove(), 300);
}

<<<<<<< HEAD
document.querySelectorAll('.tab-content').forEach(c => c.style.display = 'none');
document.getElementById('tab-record-content').style.display = 'block';
document.querySelector('[data-tab="record"]').classList.add('active');
recordFilters.style.display = 'flex';

activeFilter = 'request';
switchTableHead('request');
document.querySelector('[data-filter="request"]').classList.add('active');
document.querySelector('[data-filter="pending"]').classList.remove('active');

Promise.all([loadRecords(), loadCounts()])
  .finally(() => hideBorrowSkeleton());

loadItems();
=======
Promise.all([loadRecords(), loadCounts()]).finally(() => hideBorrowSkeleton());
loadItems();
>>>>>>> 9a05ff2d23104456896988c7de0abe94d8f64af8
