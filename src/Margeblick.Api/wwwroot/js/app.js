/* Margeblick App – Issues #3 und #4: Baustellen-Anlage, Liste und 10-Sekunden-Erfassung. */
(() => {
  'use strict';

  const STORAGE = {
    employee: 'margeblick.employee',
    recentProject: 'margeblick.recentProject'
  };

  const state = {
    projects: [],
    summary: null,
    view: 'dashboard',
    capture: {
      projectId: null,
      kind: 'Time'
    }
  };

  const euro = new Intl.NumberFormat('de-AT', { style: 'currency', currency: 'EUR' });
  const number2 = new Intl.NumberFormat('de-AT', { maximumFractionDigits: 2 });
  const percent1 = new Intl.NumberFormat('de-AT', { minimumFractionDigits: 1, maximumFractionDigits: 1 });

  const $ = (selector, root = document) => root.querySelector(selector);
  const $$ = (selector, root = document) => Array.from(root.querySelectorAll(selector));

  function el(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text !== undefined && text !== null) node.textContent = text;
    return node;
  }

  // ------------------------------------------------------------------ Storage

  function readStored(key) {
    try {
      return window.localStorage.getItem(key);
    } catch {
      return null;
    }
  }

  function saveStored(key, value) {
    try {
      window.localStorage.setItem(key, value);
    } catch {
      /* Speicher nicht verfügbar (z. B. privater Modus) – kein Problem */
    }
  }

  // ------------------------------------------------------------------ Zahlen

  function parseInputNumber(raw) {
    if (raw === null || raw === undefined) return NaN;
    const text = String(raw).trim().replace(/\s/g, '').replace('€', '');
    if (!text) return NaN;
    if (text.includes(',') && text.includes('.')) return NaN;
    const value = Number(text.replace(',', '.'));
    return Number.isFinite(value) ? value : NaN;
  }

  function formatInputNumber(value) {
    if (!Number.isFinite(value)) return '';
    return String(Math.round(value * 100) / 100).replace('.', ',');
  }

  function trafficWord(light) {
    if (light === 'Green') return 'Grün';
    if (light === 'Yellow') return 'Gelb';
    if (light === 'Red') return 'Rot';
    return '';
  }

  // ------------------------------------------------------------------ API

  async function api(path, options = {}) {
    const init = { headers: { Accept: 'application/json' }, ...options };
    if (init.body && typeof init.body !== 'string') {
      init.headers['Content-Type'] = 'application/json';
      init.body = JSON.stringify(init.body);
    }

    let response;
    try {
      response = await fetch(path, init);
    } catch {
      throw new Error('Der Server ist nicht erreichbar. Läuft die App?');
    }

    if (response.status === 204) return null;

    let payload = null;
    try {
      payload = await response.json();
    } catch {
      /* leere oder keine JSON-Antwort */
    }

    if (!response.ok) {
      const error = new Error((payload && payload.message) || `Anfrage fehlgeschlagen (${response.status}).`);
      error.status = response.status;
      error.errors = (payload && payload.errors) || null;
      throw error;
    }

    return payload;
  }

  // ------------------------------------------------------------------ Toast

  function showToast(message, tone = 'info') {
    const region = $('#toast-region');
    const toast = el('div', `toast toast-${tone}`, message);
    toast.setAttribute('role', 'status');
    region.append(toast);
    window.setTimeout(() => {
      toast.classList.add('is-leaving');
      window.setTimeout(() => toast.remove(), 250);
    }, 4800);
  }

  // ------------------------------------------------------------------ Ansichten

  function showView(name) {
    const view = name === 'capture' ? 'capture' : 'dashboard';
    state.view = view;

    $('#view-dashboard').hidden = view !== 'dashboard';
    $('#view-capture').hidden = view !== 'capture';

    for (const link of $$('[data-view-link]')) {
      const active = link.dataset.viewLink === view;
      link.classList.toggle('is-active', active);
      if (active) link.setAttribute('aria-current', 'page');
      else link.removeAttribute('aria-current');
    }

    if (view === 'capture') {
      renderCaptureProjects();
      renderCapturePreview();
    }

    window.scrollTo({ top: 0 });
  }

  function applyHash() {
    showView(window.location.hash === '#erfassen' ? 'capture' : 'dashboard');
  }

  function openCapture(projectId) {
    if (projectId) {
      selectCaptureProject(projectId);
    }
    if (window.location.hash === '#erfassen') {
      showView('capture');
    } else {
      window.location.hash = '#erfassen';
    }
  }

  // ------------------------------------------------------------------ Dashboard

  async function loadProjects() {
    try {
      const data = await api('/api/projects');
      state.projects = data.projects;
      state.summary = data.summary;
      ensureCaptureSelection();
      renderSummary();
      renderProjects();
      if (state.view === 'capture') {
        renderCaptureProjects();
        renderCapturePreview();
      }
    } catch (error) {
      showToast(error.message, 'error');
      $('#project-list').replaceChildren(el('p', 'error-box', error.message));
      $('#empty-state').hidden = true;
    }
  }

  function renderSummary() {
    const summary = state.summary;
    const container = $('#summary');
    if (!summary || summary.projectCount === 0) {
      container.hidden = true;
      container.replaceChildren();
      return;
    }

    container.hidden = false;
    container.replaceChildren();

    const tiles = [
      { label: 'Aufträge', value: number2.format(summary.projectCount), hint: 'aktiv' },
      { label: 'Budget gesamt', value: euro.format(summary.totalBudget), hint: 'Angebote' },
      { label: 'Kosten gesamt', value: euro.format(summary.totalCost), hint: 'Stunden + Material' },
      {
        label: 'Marge gesamt',
        value: euro.format(summary.totalMarginEuro),
        hint: `${percent1.format(summary.totalMarginPercent)} % vom Budget`,
        tone: summary.totalMarginEuro < 0 ? 'negative' : 'positive'
      }
    ];

    for (const tile of tiles) {
      const wrapper = el('div', 'summary-tile');
      wrapper.append(el('dt', null, tile.label));
      const dd = el('dd');
      dd.append(el('span', `summary-value${tile.tone ? ` is-${tile.tone}` : ''}`, tile.value));
      dd.append(el('span', 'summary-hint', tile.hint));
      wrapper.append(dd);
      container.append(wrapper);
    }
  }

  function renderProjects() {
    const list = $('#project-list');
    list.replaceChildren();

    if (state.projects.length === 0) {
      $('#empty-state').hidden = false;
      return;
    }

    $('#empty-state').hidden = true;
    for (const project of state.projects) {
      list.append(buildProjectCard(project));
    }
  }

  // Basis-Karte (Issue #3/#4). Das vollständige Dashboard mit Ampel folgt in Issue #5.
  function buildProjectCard(project) {
    const card = el('article', 'project-card');
    card.dataset.projectId = String(project.id);

    const head = el('div', 'project-head');
    const titles = el('div');
    titles.append(el('h2', 'project-name', project.name));
    titles.append(el('p', 'project-customer', project.customer || 'Ohne Kundenangabe'));
    head.append(titles);
    card.append(head);

    const facts = el('dl', 'project-facts');
    const rows = [
      ['Angebots-Budget', euro.format(project.budget)],
      ['Geplante Stunden', `${number2.format(project.plannedHours)} h`],
      ['Interner Stundensatz', `${euro.format(project.hourlyRate)} / h`]
    ];
    for (const [label, value] of rows) {
      const row = el('div', 'fact');
      row.append(el('dt', null, label));
      row.append(el('dd', null, value));
      facts.append(row);
    }
    card.append(facts);

    const actions = el('div', 'project-actions');
    const captureButton = el('button', 'btn btn-accent btn-sm', 'Stunden / Material erfassen');
    captureButton.type = 'button';
    captureButton.addEventListener('click', () => openCapture(project.id));
    actions.append(captureButton);
    card.append(actions);

    return card;
  }

  // ------------------------------------------------------------------ Erfassen

  function ensureCaptureSelection() {
    const ids = new Set(state.projects.map((project) => project.id));
    if (state.capture.projectId !== null && ids.has(state.capture.projectId)) return;

    state.capture.projectId = null;
    const recent = Number(readStored(STORAGE.recentProject));
    if (recent && ids.has(recent)) {
      state.capture.projectId = recent;
    }
  }

  function selectedCaptureProject() {
    return state.projects.find((project) => project.id === state.capture.projectId) || null;
  }

  function selectCaptureProject(projectId) {
    state.capture.projectId = projectId;
    saveStored(STORAGE.recentProject, String(projectId));
    for (const tile of $$('.capture-project')) {
      const selected = Number(tile.dataset.projectId) === projectId;
      tile.classList.toggle('is-selected', selected);
      tile.setAttribute('aria-checked', String(selected));
    }
    clearCaptureError('projectId');
    renderCapturePreview();
  }

  function renderCaptureProjects() {
    const container = $('#capture-projects');
    container.replaceChildren();

    if (state.projects.length === 0) {
      container.append(el('p', 'muted small', 'Noch keine Baustelle vorhanden. Lege zuerst unter „Baustellen“ einen Auftrag an.'));
      return;
    }

    for (const project of state.projects) {
      const selected = state.capture.projectId === project.id;
      const tile = el('button', `capture-project${selected ? ' is-selected' : ''}`);
      tile.type = 'button';
      tile.dataset.projectId = String(project.id);
      tile.setAttribute('role', 'radio');
      tile.setAttribute('aria-checked', String(selected));
      tile.append(el('span', 'capture-project-name', project.name));
      tile.append(el(
        'span',
        'capture-project-meta',
        `${euro.format(project.budget)} Budget · ${percent1.format(project.metrics.costRatioPercent)} % verbraucht`
      ));
      tile.addEventListener('click', () => selectCaptureProject(project.id));
      container.append(tile);
    }
  }

  function renderCapturePreview() {
    const preview = $('#capture-preview');
    const project = selectedCaptureProject();
    if (!project) {
      preview.textContent = 'Wähle zuerst eine Baustelle.';
      return;
    }

    if (state.capture.kind === 'Time') {
      const hours = parseInputNumber($('#capture-hours').value);
      if (Number.isFinite(hours) && hours > 0) {
        const cost = Math.round(hours * project.hourlyRate * 100) / 100;
        preview.textContent = `${number2.format(hours)} h × ${euro.format(project.hourlyRate)} = ${euro.format(cost)} auf „${project.name}“`;
      } else {
        preview.textContent = `Stunden für „${project.name}“ wählen`;
      }
      return;
    }

    const amount = parseInputNumber($('#capture-amount').value);
    preview.textContent = Number.isFinite(amount) && amount > 0
      ? `${euro.format(amount)} Material auf „${project.name}“`
      : `Materialbetrag für „${project.name}“ eingeben`;
  }

  function highlightHourChip() {
    const current = parseInputNumber($('#capture-hours').value);
    for (const chip of $$('.hour-chips .chip')) {
      chip.classList.toggle('is-active', Number(chip.dataset.hours) === current);
    }
  }

  function setHoursValue(value) {
    const clamped = Math.min(24, Math.max(0.5, Math.round(value * 100) / 100));
    $('#capture-hours').value = formatInputNumber(clamped);
    clearCaptureError('hours');
    highlightHourChip();
    renderCapturePreview();
  }

  function highlightAmountChip() {
    const current = parseInputNumber($('#capture-amount').value);
    for (const chip of $$('.amount-chips .chip')) {
      chip.classList.toggle('is-active', Number(chip.dataset.amount) === current);
    }
  }

  const capture = {
    form: $('#capture-form'),
    employee: $('#capture-employee'),
    hours: $('#capture-hours'),
    amount: $('#capture-amount'),
    note: $('#capture-note')
  };

  // Mitarbeitername merken (localStorage)
  const storedEmployee = readStored(STORAGE.employee);
  if (storedEmployee) capture.employee.value = storedEmployee;
  capture.employee.addEventListener('change', () => {
    const name = capture.employee.value.trim();
    if (name.length >= 2) saveStored(STORAGE.employee, name);
  });

  // Art umschalten: Stunden / Material
  for (const radio of $$('input[name="kind"]', capture.form)) {
    radio.addEventListener('change', () => {
      if (!radio.checked) return;
      state.capture.kind = radio.value;
      const isTime = radio.value === 'Time';
      $('#capture-time-panel').hidden = !isTime;
      $('#capture-material-panel').hidden = isTime;
      clearCaptureError('kind');
      clearCaptureError('hours');
      clearCaptureError('amount');
      renderCapturePreview();
    });
  }

  // Schnellwahl & Stepper für Stunden
  for (const chip of $$('.hour-chips .chip')) {
    chip.addEventListener('click', () => setHoursValue(Number(chip.dataset.hours)));
  }
  $('#hours-minus').addEventListener('click', () => {
    const current = parseInputNumber(capture.hours.value);
    setHoursValue((Number.isFinite(current) ? current : 0.5) - 0.5);
  });
  $('#hours-plus').addEventListener('click', () => {
    const current = parseInputNumber(capture.hours.value);
    setHoursValue((Number.isFinite(current) ? current : 0.5) + 0.5);
  });
  capture.hours.addEventListener('input', () => {
    clearCaptureError('hours');
    highlightHourChip();
    renderCapturePreview();
  });

  // Schnellwahl für Materialbetrag
  for (const chip of $$('.amount-chips .chip')) {
    chip.addEventListener('click', () => {
      capture.amount.value = chip.dataset.amount;
      clearCaptureError('amount');
      highlightAmountChip();
      renderCapturePreview();
    });
  }
  capture.amount.addEventListener('input', () => {
    clearCaptureError('amount');
    highlightAmountChip();
    renderCapturePreview();
  });

  const captureErrorInputs = {
    employee: '#capture-employee',
    hours: '#capture-hours',
    amount: '#capture-amount',
    note: '#capture-note'
  };

  function clearCaptureError(field) {
    const slot = $(`.field-error[data-error-for="${field}"]`, capture.form);
    if (slot) slot.textContent = '';
    const selector = captureErrorInputs[field];
    if (selector) $(selector).removeAttribute('aria-invalid');
  }

  function clearCaptureErrors() {
    for (const slot of $$('.field-error', capture.form)) slot.textContent = '';
    for (const selector of Object.values(captureErrorInputs)) $(selector).removeAttribute('aria-invalid');
  }

  function showCaptureErrors(errors) {
    for (const [field, message] of Object.entries(errors || {})) {
      const slot = $(`.field-error[data-error-for="${field}"]`, capture.form);
      if (slot) slot.textContent = message;
      const selector = captureErrorInputs[field];
      if (selector) $(selector).setAttribute('aria-invalid', 'true');
    }
    for (const selector of Object.values(captureErrorInputs)) {
      const input = $(selector);
      if (input.getAttribute('aria-invalid') === 'true') {
        input.focus();
        break;
      }
    }
  }

  function setCaptureSubmitting(isSubmitting) {
    const button = $('#capture-submit');
    button.disabled = isSubmitting;
    button.textContent = isSubmitting ? 'Wird gebucht …' : 'Buchen';
  }

  capture.form.addEventListener('submit', async (event) => {
    event.preventDefault();
    clearCaptureErrors();

    const errors = {};
    const project = selectedCaptureProject();
    if (!project) {
      errors.projectId = 'Bitte zuerst eine Baustelle wählen.';
    }

    const employee = capture.employee.value.trim();
    if (employee.length < 2) {
      errors.employee = 'Bitte deinen Namen eingeben (mindestens 2 Zeichen).';
    }

    const kind = state.capture.kind;
    const body = { kind, employee, note: capture.note.value };

    if (kind === 'Time') {
      const hoursRaw = capture.hours.value.trim();
      if (!hoursRaw) errors.hours = 'Bitte Stunden wählen oder eingeben.';
      body.hours = hoursRaw;
    } else {
      const amountRaw = capture.amount.value.trim();
      if (!amountRaw) errors.amount = 'Bitte Materialbetrag eingeben.';
      body.amount = amountRaw;
    }

    if (Object.keys(errors).length > 0) {
      showCaptureErrors(errors);
      return;
    }

    setCaptureSubmitting(true);
    try {
      const result = await api(`/api/projects/${project.id}/entries`, { method: 'POST', body });
      saveStored(STORAGE.employee, employee);
      saveStored(STORAGE.recentProject, String(project.id));

      const updated = result.project;
      const amountText = result.entry.kind === 'Time'
        ? `${number2.format(result.entry.hours)} h`
        : euro.format(result.entry.amount);
      const tone = updated.metrics.trafficLight === 'Green'
        ? 'success'
        : updated.metrics.trafficLight === 'Yellow' ? 'warn' : 'error';

      showToast(
        `Gebucht: ${amountText} auf „${updated.name}“. Ampel: ${trafficWord(updated.metrics.trafficLight)} – ${percent1.format(updated.metrics.costRatioPercent)} % vom Budget.`,
        tone
      );

      capture.note.value = '';
      await loadProjects();
    } catch (error) {
      if (error.errors) {
        showCaptureErrors(error.errors);
      } else {
        showToast(error.message, 'error');
      }
    } finally {
      setCaptureSubmitting(false);
    }
  });

  // ------------------------------------------------------------------ Neuer Auftrag (Dialog)

  const dialog = $('#project-dialog');
  const form = $('#project-form');

  function openProjectDialog() {
    clearProjectFormErrors();
    form.reset();
    $('#project-rate').value = '45,00';
    dialog.showModal();
    window.setTimeout(() => $('#project-name').focus(), 30);
  }

  function clearProjectFormErrors() {
    for (const node of $$('.field-error', form)) node.textContent = '';
    for (const input of $$('input', form)) input.removeAttribute('aria-invalid');
  }

  function showProjectFormErrors(errors) {
    for (const [field, message] of Object.entries(errors || {})) {
      const slot = $(`.field-error[data-error-for="${field}"]`, form);
      if (slot) slot.textContent = message;
      const input = form.elements.namedItem(field);
      if (input && input.setAttribute) input.setAttribute('aria-invalid', 'true');
    }
    const firstInvalid = $('input[aria-invalid="true"]', form);
    if (firstInvalid) firstInvalid.focus();
  }

  function setProjectSubmitting(isSubmitting) {
    const button = $('#submit-project');
    button.disabled = isSubmitting;
    button.textContent = isSubmitting ? 'Wird angelegt …' : 'Auftrag anlegen';
  }

  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    clearProjectFormErrors();

    const body = {
      name: form.elements.namedItem('name').value,
      customer: form.elements.namedItem('customer').value,
      budget: form.elements.namedItem('budget').value,
      plannedHours: form.elements.namedItem('plannedHours').value,
      hourlyRate: form.elements.namedItem('hourlyRate').value
    };

    setProjectSubmitting(true);
    try {
      const created = await api('/api/projects', { method: 'POST', body });
      dialog.close();
      showToast(`Auftrag „${created.name}“ angelegt.`, 'success');
      await loadProjects();
    } catch (error) {
      if (error.errors) {
        showProjectFormErrors(error.errors);
      } else {
        showToast(error.message, 'error');
      }
    } finally {
      setProjectSubmitting(false);
    }
  });

  $('#open-project-dialog').addEventListener('click', openProjectDialog);
  $('#empty-create').addEventListener('click', openProjectDialog);
  $('#close-project-dialog').addEventListener('click', () => dialog.close());
  $('#cancel-project-dialog').addEventListener('click', () => dialog.close());
  dialog.addEventListener('click', (event) => {
    if (event.target === dialog) dialog.close();
  });

  // ------------------------------------------------------------------ Start

  window.addEventListener('hashchange', applyHash);
  highlightHourChip();
  applyHash();
  loadProjects();
})();
