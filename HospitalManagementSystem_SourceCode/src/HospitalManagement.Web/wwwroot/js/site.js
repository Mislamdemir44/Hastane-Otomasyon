// Ask before actions that are hard to take back
document.addEventListener('submit', event => {
  const question = event.target.dataset.confirm;
  if (question && !confirm(question)) event.preventDefault();
});

// Appointment form: list only the doctor's free times
const time = document.querySelector('select[data-slots]');
if (time) {
  const form = time.form, original = { ...time.dataset };
  const load = async () => {
    const doctor = form.DoctorId.value, date = form.AppointmentDate.value;
    if (!doctor || !date) { time.replaceChildren(new Option('Önce doktor ve tarih seçin', '')); return; }
    const response = await fetch(`${original.slots}?doctorId=${encodeURIComponent(doctor)}&date=${encodeURIComponent(date)}`);
    const slots = response.ok ? await response.json() : [];
    // While editing, the appointment's own time also stays selectable
    if (original.time && original.doctor === doctor && original.date === date && !slots.includes(original.time)) slots.push(original.time);
    slots.sort();
    time.replaceChildren(...(slots.length ? slots.map(s => new Option(s, s, false, s === original.time)) : [new Option('Bu gün boş saat yok', '')]));
  };
  form.DoctorId.addEventListener('change', load);
  form.AppointmentDate.addEventListener('change', load);
  load();
}
