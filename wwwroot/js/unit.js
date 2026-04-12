const editBtn = document.getElementById('edit-grid-btn');
const pullOutBtn = document.getElementById('pull-out-btn');
const table = document.querySelector('table.units');
const searchInput = document.getElementById('searchInput');
const overlay = document.getElementById('popup-overlay');
const popupInput = document.getElementById('popup-input');
const popupConfirm = document.getElementById('popup-confirm');
const popupCancel = document.getElementById('popup-cancel');
const confirmOverlay = document.getElementById('confirm-overlay');
const confirmMessage = document.getElementById('confirm-message');
const confirmSub = document.getElementById('confirm-sub');
const confirmYes = document.getElementById('confirm-yes');
const confirmNo = document.getElementById('confirm-no');
let editMode = false;
let pullOutMode = false;
let dragSrc = null;
let dragColIndex = null;
let activeTd = null;

function showConfirm(message, sub, onConfirm) {
  confirmMessage.textContent = message;
  confirmSub.textContent = sub;
  confirmOverlay.classList.add('active');

  const cleanup = () => {
    confirmOverlay.classList.remove('active');
    confirmYes.removeEventListener('click', onYes);
    confirmNo.removeEventListener('click', onNo);
    confirmOverlay.removeEventListener('click', onOutside);
  };

  const onYes = () => { cleanup(); onConfirm(); };
  const onNo = () => cleanup();
  const onOutside = e => { if (e.target === confirmOverlay) cleanup(); };

  confirmYes.addEventListener('click', onYes);
  confirmNo.addEventListener('click', onNo);
  confirmOverlay.addEventListener('click', onOutside);
}

editBtn.addEventListener('click', () => {
  if (pullOutMode) {
    pullOutMode = false;
    pullOutBtn.classList.remove('active-edit');
    table.querySelectorAll('tbody td').forEach(td =>
      td.classList.remove('pullout-mode', 'pulled-out')
    );
  }

  editMode = !editMode;
  editBtn.classList.toggle('active-edit', editMode);
  table.querySelectorAll('tbody td').forEach(td => {
    if (editMode) {
      if (!td.classList.contains('no-drag')) {
        td.setAttribute('draggable', 'true');
        td.classList.add('draggable');
      }
    } else {
      td.removeAttribute('draggable');
      td.classList.remove('draggable', 'drag-over');
    }
  });
});

pullOutBtn.addEventListener('click', () => {
  if (editMode) {
    editMode = false;
    editBtn.classList.remove('active-edit');
    table.querySelectorAll('tbody td').forEach(td => {
      td.removeAttribute('draggable');
      td.classList.remove('draggable', 'drag-over');
    });
  }

  pullOutMode = !pullOutMode;
  pullOutBtn.classList.toggle('active-edit', pullOutMode);
  table.querySelectorAll('tbody td').forEach(td =>
    td.classList.toggle('pullout-mode', pullOutMode)
  );
});

table.addEventListener('click', e => {
  const td = e.target.closest('td');
  if (!td) return;

  if (e.target.classList.contains('plus-icon')) {
    openPopup(td);
    return;
  }

  if (!pullOutMode) return;
  if (!td.classList.contains('pulled-out')) {
    showConfirm(
      'Pull out?',
      '"' + td.innerText.trim() + '" will be removed',
      () => {
        td.dataset.original = td.innerHTML;
        td.innerHTML = '<span class="plus-icon">+</span>';
        td.classList.add('pulled-out');
      }
    );
  }
});

table.addEventListener('dragstart', e => {
  const td = e.target.closest('td');
  if (!td || !editMode) return;
  dragSrc = td;
  dragColIndex = td.cellIndex;
  td.classList.add('dragging');
});

table.addEventListener('dragend', e => {
  const td = e.target.closest('td');
  if (!td) return;
  td.classList.remove('dragging');
  table.querySelectorAll('td').forEach(c => c.classList.remove('drag-over'));
});

table.addEventListener('dragover', e => {
  e.preventDefault();
  const td = e.target.closest('td');
  if (!td || !editMode || td === dragSrc) return;
  if (td.cellIndex !== dragColIndex) return;
  table.querySelectorAll('td').forEach(c => c.classList.remove('drag-over'));
  td.classList.add('drag-over');
});

table.addEventListener('drop', async e => {
  e.preventDefault();
  const td = e.target.closest('td');
  if (!td || !editMode || td === dragSrc) return;
  if (td.cellIndex !== dragColIndex) return;

  const srcText = dragSrc.innerText.trim();
  const destText = td.innerText.trim();

  showConfirm(
    'Are you sure to Swap?',
    '"' + srcText + '" and "' + destText + '" will be swapped.',
    () => {
      const srcHTML = dragSrc.innerHTML;
      dragSrc.innerHTML = td.innerHTML;
      td.innerHTML = srcHTML;
      table.querySelectorAll('td').forEach(c => c.classList.remove('drag-over'));
    }
  );
});

async function openPopup(td) {
  activeTd = td;
  popupInput.value = '';

  const unitId = parseInt(td.closest('tr').dataset.unitId);
  const headers = [...table.querySelectorAll('thead th')];
  const column = headers[td.cellIndex].textContent.trim().toLowerCase();

  // fetch available items
  const response = await fetch(`/api/unit/available/${column}`);
  const items = await response.json();

  // replace input with select dropdown
  const existingSelect = document.getElementById('popup-select');
  if (existingSelect) existingSelect.remove();

  const select = document.createElement('select');
  select.id = 'popup-select';
  select.style.cssText = 'width:100%; padding:9px 12px; border:1.5px solid #ddd; border-radius:8px; font-size:13px; outline:none;';

  const defaultOpt = document.createElement('option');
  defaultOpt.value = '';
  defaultOpt.textContent = '-- Select item --';
  select.appendChild(defaultOpt);

  items.forEach(item => {
    const opt = document.createElement('option');
    opt.value = item.id;
    opt.textContent = item.tag;
    select.appendChild(opt);
  });

  popupInput.style.display = 'none';
  popupInput.parentNode.insertBefore(select, popupInput);

  activeTd.dataset.column = column;
  activeTd.dataset.unitId = unitId;

  overlay.classList.add('active');
}

async function confirmValue() {
  const select = document.getElementById('popup-select');

  if (select && activeTd) {
    const itemId = parseInt(select.value);
    const column = activeTd.dataset.column;
    const unitId = parseInt(activeTd.dataset.unitId || activeTd.closest('tr').dataset.unitId);

    if (!itemId) { closePopup(); return; }

    await fetch('/api/unit/assign', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ unitId, column, itemId })
    });

    await loadUnits();
  }
  closePopup();
}

function closePopup() {
  overlay.classList.remove('active');
  activeTd = null;
  popupInput.value = '';
  popupInput.style.display = 'block';
  const select = document.getElementById('popup-select');
  if (select) select.remove();
}

popupConfirm.addEventListener('click', confirmValue);
popupCancel.addEventListener('click', closePopup);

popupInput.addEventListener('keydown', e => {
  if (e.key === 'Enter') confirmValue();
  if (e.key === 'Escape') closePopup();
});

overlay.addEventListener('click', e => {
  if (e.target === overlay) closePopup();
});

searchInput.addEventListener('input', () => {
  const query = searchInput.value.trim().toLowerCase();
  const rows = table.querySelectorAll('tbody tr');

  rows.forEach(row => {
    if (!query) {
      row.style.display = '';
      return;
    }
    const match = Array.from(row.querySelectorAll('td')).some(td =>
      td.innerText.trim().toLowerCase().includes(query)
    );
    row.style.display = match ? '' : 'none';
  });
});
