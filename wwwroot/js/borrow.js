const tabBtns = document.querySelectorAll('.tab-btn');
const filterBtns = document.querySelectorAll('.filter-btn');
const tbody = document.getElementById('borrow-tbody');
const itemsGrid = document.getElementById('items-grid');

let activeFilter = 'pending';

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
    loadRecords();
  });
});

async function loadItems() {
  const response = await fetch('/api/items');
  const data = await response.json();
  itemsGrid.innerHTML = '';

  document.getElementById('count-items').textContent = data.length;

  data.forEach((item, meta) => {
      const card = document.createElement('div');
      card.classList.add('item-card');
      card.style.cursor = 'pointer';
      card.innerHTML = `
          <div class="item-card-img">
              <img src="${item.image_url ?? ''}" alt="${item.name}">
          </div>
          <p class="item-card-name">${item.name}</p>
          <p class="item-card-stock">Stock : ${item.stock}</p>
      `;
      card.addEventListener('click', () => {
          openItemEditPopup(item.id, item.raw_name, item.name, item.is_deletable);
      });
      itemsGrid.appendChild(card);
  });
};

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
    'borrowed':       'pending-return',
    'returned':       'returned',
    'requestpending': 'request'
  };
  const key = (status || '').toLowerCase();
  const cls = map[key] || '';
  const label = key === 'borrowed' ? 'Pending Return'
              : key === 'requestpending' ? 'Request'
              : status ?? 'N/A';
  return `<button class="status-badge ${cls}">${label}</button>`;
}

async function loadCounts() {
  try {
    const response = await fetch('/api/record/counts');
    const data = await response.json();
    document.getElementById('count-records').textContent = data.pending + data.returned + data.request;
    document.getElementById('fc-pending').textContent  = data.pending;
    document.getElementById('fc-returned').textContent = data.returned;
    document.getElementById('fc-request').textContent  = data.request;
  } catch (e) {
    console.error('Failed to load counts:', e);
  }
}

async function loadRecords() {
  try {
    const response = await fetch(`/api/record/list?filter=${activeFilter}`);
    const data = await response.json();
    tbody.innerHTML = '';

    if (!Array.isArray(data)) {
      console.error('Unexpected response:', data);
      return;
    }

    let lastYear = null;
    const colCount = 9;

    data.forEach(r => {
      const year = r.year_group;
      if (year !== lastYear) {
        tbody.appendChild(makeYearSeparator(year, colCount));
        lastYear = year;
      }

      const tr = document.createElement('tr');
      tr.dataset.recordId = r.id;
      tr.innerHTML = `
        <td>${r.name ?? 'N/A'}</td>
        <td>${r.id_number ?? 'N/A'}</td>
        <td>${r.year_section ?? 'N/A'}</td>
        <td>${r.issued_item ?? 'N/A'}</td>
        <td>${r.quantity ?? 'N/A'}</td>
        <td>${r.released_by ?? 'N/A'}</td>
        <td>${r.date_issued ?? 'N/A'}</td>
        <td>${r.date_of_return ?? 'N/A'}</td>
        <td>${statusBadge(r.status)}</td>
      `;

      tr.querySelector('.status-badge').addEventListener('click', (e) => {
        e.stopPropagation();
        console.log('Status clicked for record:', r.id);
      });

      tbody.appendChild(tr);
    });
  } catch (e) {
    console.error('Failed to load records:', e);
  }
}



loadRecords();
loadCounts();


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
                    <input id="item-edit-pic" type="file" accept="image/*"
                        style="width:100%; font-size:13px;">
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

    // ── save ─────────────────────────────────────────────────────────────
    document.getElementById('item-edit-save').addEventListener('click', async () => {
        const formData = new FormData();
        formData.append('displayName', document.getElementById('item-edit-name').value);
        const picFile = document.getElementById('item-edit-pic').files[0];
        if (picFile) formData.append('pic', picFile);

        const res = await fetch(`/api/editdelete/${itemId}/edit`, {
            method: 'PUT',
            body: formData
        });

        if (res.ok) {
            modal.remove();
            loadItems();
        } else {
            alert('Failed to update item.');
        }
    });

    // ── delete (3-step confirmation) ─────────────────────────────────────
    if (isDeletable) {
        document.getElementById('item-delete-btn').addEventListener('click', () => {
            if (!confirm(`Step 1 of 3: Are you sure you want to delete the type "${displayName}"?`)) return;
            if (!confirm(`Step 2 of 3: This will permanently delete the table and ALL its data. Continue?`)) return;

            const typed = prompt(`Step 3 of 3: Type "${itemName}" to confirm deletion:`);
            if (typed !== itemName) {
                alert('Name did not match. Deletion cancelled.');
                return;
            }

            fetch(`/api/editdelete/${itemId}/delete`, { method: 'DELETE' })
                .then(res => {
                    if (res.ok) {
                        modal.remove();
                        loadItems();
                    } else {
                        alert('Failed to delete type.');
                    }
                });
        });
    }
}
