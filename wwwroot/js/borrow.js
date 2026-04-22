const tabBtns = document.querySelectorAll('.tab-btn');
const filterBtns = document.querySelectorAll('.filter-btn');
const tbody = document.getElementById('borrow-tbody');
const itemsGrid = document.getElementById('items-grid');

let activeFilter = 'pending';
const recordFilters = document.getElementById('record-filters');
const editModal = document.getElementById('edit-item-modal');
const editNameInput = document.getElementById('edit-item-name');
const editFileInput = document.getElementById('edit-item-file');
const editImgPreview = document.getElementById('edit-img-preview');
const editSaveBtn = document.getElementById('edit-item-save');
const editCancelBtn = document.getElementById('edit-item-cancel');
const confirmModal = document.getElementById('confirm-modal');
const modalMessage = document.getElementById('modal-message');
const modalConfirm = document.getElementById('modal-confirm');
const modalCancel = document.getElementById('modal-cancel');

let editingItemId = null;


function showEditModal(item) {
  editingItemId = item.id;
  editNameInput.value = item.name;
  editFileInput.value = '';
  document.getElementById('file-upload-text').textContent = 'Click to choose a file';
  editImgPreview.src = item.image_url;
  editModal.style.display = 'flex';
}

editFileInput.addEventListener('change', () => {
  const file = editFileInput.files[0];
  if (!file) return;
  document.getElementById('file-upload-text').textContent = file.name;
  const reader = new FileReader();
  reader.onload = (e) => { editImgPreview.src = e.target.result; };
  reader.readAsDataURL(file);
});

editSaveBtn.addEventListener('click', async () => {
  if (!editingItemId) return;

  const formData = new FormData();
  formData.append('name', editNameInput.value.trim());
  if (editFileInput.files[0]) {
    formData.append('image', editFileInput.files[0]);
  }

  try {
    await fetch(`/api/items/${editingItemId}`, {
      method: 'PUT',
      body: formData,
    });
  } catch (e) {
    console.error('Failed to save item:', e);
  }

  editModal.style.display = 'none';
  editingItemId = null;
  loadItems();
});

editCancelBtn.addEventListener('click', () => {
  editModal.style.display = 'none';
  editingItemId = null;
});

editModal.addEventListener('click', (e) => {
  if (e.target === editModal) {
    editModal.style.display = 'none';
    editingItemId = null;
  }
});

function showModal(message, onConfirm) {
  modalMessage.textContent = message;
  confirmModal.style.display = 'flex';

  const handleConfirm = () => {
    confirmModal.style.display = 'none';
    onConfirm();
    cleanup();
  };
  const handleCancel = () => {
    confirmModal.style.display = 'none';
    cleanup();
  };
  const handleOverlay = (e) => {
    if (e.target === confirmModal) {
      confirmModal.style.display = 'none';
      cleanup();
    }
  };

  function cleanup() {
    modalConfirm.removeEventListener('click', handleConfirm);
    modalCancel.removeEventListener('click', handleCancel);
    confirmModal.removeEventListener('click', handleOverlay);
  }

  modalConfirm.addEventListener('click', handleConfirm);
  modalCancel.addEventListener('click', handleCancel);
  confirmModal.addEventListener('click', handleOverlay);
}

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
    card.addEventListener('click', () => showEditModal(item));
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
  const label = key === 'borrowed'       ? 'Pending Return'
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
        const status = (r.status || '').toLowerCase();
        if (status === 'requestpending') {
          showModal(`Confirm borrowing request for ${r.name}?`, () => {
            console.log('Request confirmed for record:', r.id);
          });
        } else if (status === 'borrowed') {
          showModal(`Confirm that ${r.name} has returned "${r.issued_item}"?`, () => {
            console.log('Return confirmed for record:', r.id);
          });
        }
      });

      tbody.appendChild(tr);
    });
  } catch (e) {
    console.error('Failed to load records:', e);
  }
}

loadRecords();
loadCounts();