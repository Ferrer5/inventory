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