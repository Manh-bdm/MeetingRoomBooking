const $ = id => document.getElementById(id);
let editingId = null;
let roomNames = {};

function showMessage(text, ok) {
  $('message').textContent = text;
  $('message').className = ok ? 'ok' : 'error';
  $('message').hidden = false;
}

async function api(url, method = 'GET', body) {
  const res = await fetch(url, {
    method,
    headers: body ? { 'Content-Type': 'application/json' } : {},
    body: body ? JSON.stringify(body) : undefined
  });

  const contentType = res.headers.get('content-type') || '';
  let data = null;
  if (contentType.includes('application/json')) {
    data = await res.json().catch(() => null);
  } else {
    const text = await res.text().catch(() => '');
    data = text ? { message: text } : null;
  }

  if (!res.ok) {
    const validationErrors = data?.errors
      ? Object.values(data.errors).flat().join(' ')
      : '';
    throw new Error(
      data?.message ||
      data?.title ||
      data?.detail ||
      validationErrors ||
      `Yêu cầu thất bại (${res.status}).`
    );
  }
  return data;
}

// Cần API GET /api/rooms trả về [{ id, name, isActive }]
async function loadRooms() {
  const rooms = await api('/api/rooms');
  roomNames = Object.fromEntries(rooms.map(r => [r.id, r.name]));
  $('roomId').replaceChildren(...rooms.filter(r => r.isActive).map(r => new Option(r.name, r.id)));
}

function button(text, onClick) {
  const b = document.createElement('button');
  b.type = 'button';
  b.textContent = text;
  b.onclick = onClick;
  return b;
}

async function loadBookings() {
  const bookings = await api('/api/bookings');
  $('list').replaceChildren(...bookings.map(b => {
    const tr = document.createElement('tr');
    const cancelled = b.status === 'Cancelled';
    if (cancelled) tr.className = 'cancelled';
    const cells = [
      roomNames[b.roomId] || `#${b.roomId}`,
      b.title,
      new Date(b.startTime).toLocaleString('vi-VN'),
      new Date(b.endTime).toLocaleString('vi-VN'),
      cancelled ? 'Đã hủy' : 'Đã đặt'
    ];
    cells.forEach(text => tr.insertCell().textContent = text); // textContent để tránh XSS
    const actions = tr.insertCell();
    if (!cancelled) actions.append(button('Sửa', () => edit(b)), ' ', button('Hủy', () => cancel(b.id)));
    return tr;
  }));
}

function edit(b) {
  editingId = b.id;
  $('roomId').value = b.roomId;
  $('title').value = b.title;
  $('startTime').value = b.startTime.slice(0, 16);
  $('endTime').value = b.endTime.slice(0, 16);
  $('submit').textContent = 'Lưu thay đổi';
  $('cancelEdit').hidden = false;
  $('title').focus();
}

function resetForm() {
  editingId = null;
  const form = document.getElementById('form');
  if (form instanceof HTMLFormElement) {
    HTMLFormElement.prototype.reset.call(form);
  }
  $('submit').textContent = 'Đặt lịch';
  $('cancelEdit').hidden = true;
}

async function cancel(id) {
  if (!confirm('Bạn chắc chắn muốn hủy lịch này?')) return;
  try {
    const data = await api(`/api/bookings/${id}`, 'DELETE');
    if (editingId === id) resetForm();
    showMessage(data.message, true);
    await loadBookings();
  } catch (e) {
    showMessage(e.message, false);
  }
}

$('form').onsubmit = async event => {
  event.preventDefault();
  if (!$('roomId').value || !$('title').value || !$('startTime').value || !$('endTime').value) {
    showMessage('Vui lòng nhập đầy đủ thông tin.', false);
    return;
  }
  if ($('endTime').value <= $('startTime').value) {
    showMessage('Giờ kết thúc phải sau giờ bắt đầu.', false);
    return;
  }

  $('submit').disabled = true;
  try {
    const data = await api(
      editingId ? `/api/bookings/${editingId}` : '/api/bookings',
      editingId ? 'PUT' : 'POST',
      {
        roomId: Number($('roomId').value),
        title: $('title').value.trim(),
        startTime: $('startTime').value,
        endTime: $('endTime').value
      });
    resetForm();
    showMessage(data.message, true);
    await loadBookings();
  } catch (e) {
    showMessage(e.message, false);
  } finally {
    $('submit').disabled = false;
  }
};

$('cancelEdit').onclick = resetForm;

loadRooms().then(loadBookings).catch(e => showMessage(`Không tải được dữ liệu: ${e.message}`, false));
