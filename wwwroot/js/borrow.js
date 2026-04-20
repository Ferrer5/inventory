const tabBtns = document.querySelectorAll('.tab-btn');
const filterBtns = document.querySelectorAll('.filter-btn');
const tbody = document.getElementById('borrow-tbody');
const itemsGrid = document.getElementById('items-grid');

let activeFilter = 'pending';

// ── Tab switching ─────────────────────────────────────────────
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

// ── Filter buttons ────────────────────────────────────────────
filterBtns.forEach(btn => {
  btn.addEventListener('click', () => {
    filterBtns.forEach(b => b.classList.remove('active'));
    btn.classList.add('active');
    activeFilter = btn.dataset.filter;
    loadRecords();
  });
});

// ── Items grid ────────────────────────────────────────────────
async function loadItems() {
  const response = await fetch('/api/borrow/items');
  const data = await response.json();
  itemsGrid.innerHTML = '';

  data.forEach(item => {
    const card = document.createElement('div');
    card.classList.add('item-card');
    card.innerHTML = `
      <div class="item-card-img">
        <img src="${item.image_url}" alt="${item.name}">
      </div>
      <p class="item-card-name">${item.name}</p>
      <p class="item-card-stock">Stock : ${item.stock}</p>
    `;
    itemsGrid.appendChild(card);
  });
}

// ── Records table ─────────────────────────────────────────────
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
    'pending return': 'pending-return',
    'returned': 'returned',
    'request': 'request'
  };
  const key = (status || '').toLowerCase();
  const cls = map[key] || '';
  return `<span class="status-badge ${cls}">${status ?? 'N/A'}</span>`;
}

async function loadRecords() {
  const response = await fetch(`/api/borrow/list?filter=${activeFilter}`);
  const data = await response.json();
  tbody.innerHTML = '';

  let lastYear = null;
  const colCount = 9;

  data.forEach(r => {
    const year = r.year_group || new Date(r.date_issued).getFullYear();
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
      <td>${statusBadge(r.status)}</td>
      <td>${r.date_issued ?? 'N/A'}</td>
      <td>${r.date_of_return ?? 'N/A'}</td>
      <td>${r.released_by ?? 'N/A'}</td>
    `;
    tbody.appendChild(tr);
  });
}

loadRecords();