/* Margeblick App – Issues #3 bis #5: Baustellen-Anlage, 10-Sekunden-Erfassung und Live-Ampel. */
(() => {
  'use strict';

  const STORAGE = {
    employee: 'margeblick.employee',
    recentProject: 'margeblick.recentProject'
  };

  const LIGHT_META = {
    Green: { word: 'Grün', className: 'green' },
    Yellow: { word: 'Gelb', className: 'yellow' },
    Red: { word: 'Rot', className: 'red' }
  };

  const state = {
    projects: [],
    summary: null,
    view: 'dashboard',
    openDetails: new Set(),
    capture: {
      projectId: null,
      kind: 'Time'
    }
  };

  const euro = new Intl.NumberFormat('de-AT', { style: 'currency', currency: 'EUR' });
  const number2 = new Intl.NumberFormat('de-AT', { maximumFractionDigits: 2 });
  const percent1 = new Intl.NumberFormat('de-AT', { minimumFractionDigits: 1, maximumFractionDigits: 1 });
  const dateTime = new Intl.DateTimeFormat('de-AT', { dateStyle: 'short', timeStyle: 'short' });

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

  function lightWord(light) {
    const meta = LIGHT_META[light];
    return meta ? meta.word : '';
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
    const view = name === 'capture' ? 'capture' : name === 'receipt' ? 'receipt' : 'dashboard';
    state.view = view;

    $('#view-dashboard').hidden = view !== 'dashboard';
    $('#view-capture').hidden = view !== 'capture';
    $('#view-receipt').hidden = view !== 'receipt';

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
    if (view === 'receipt') {
      renderReceiptProjects();
    }

    window.scrollTo({ top: 0 });
  }

  function applyHash() {
    const hash = window.location.hash;
    showView(hash === '#erfassen' ? 'capture' : hash === '#beleg' ? 'receipt' : 'dashboard');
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

      // Offene Detailansichten geschlossen halten, wenn die Baustelle nicht mehr existiert
      const ids = new Set(state.projects.map((project) => project.id));
      for (const id of Array.from(state.openDetails)) {
        if (!ids.has(id)) state.openDetails.delete(id);
      }

      ensureCaptureSelection();
      renderSummary();
      renderProjects();
      if (state.view === 'capture') {
        renderCaptureProjects();
        renderCapturePreview();
      }
      if (state.view === 'receipt') {
        renderReceiptProjects();
      }
    } catch (error) {
      showToast(error.message, 'error');
      $('#project-list').replaceChildren(el('p', 'error-box', error.message));
      $('#empty-state').hidden = true;
      $('#dashboard-toolbar').hidden = true;
    }
  }

  function renderSummary() {
    const summary = state.summary;
    const container = $('#summary');
    const hasProjects = Boolean(summary && summary.projectCount > 0);
    $('#dashboard-toolbar').hidden = !hasProjects;

    if (!hasProjects) {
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

  function buildProjectCard(project) {
    const m = project.metrics;
    const light = LIGHT_META[m.trafficLight] || { word: m.trafficLight, className: 'green' };
    const detailsOpen = state.openDetails.has(project.id);

    const card = el('article', `project-card light-${light.className}`);
    card.dataset.projectId = String(project.id);
    card.dataset.light = m.trafficLight;

    // Ampel + Status
    const top = el('div', 'card-top');
    const lightWrap = el('div', 'light-wrap');
    const dot = el('span', `light-dot light-dot-${light.className}`);
    dot.setAttribute('role', 'img');
    dot.setAttribute('aria-label', `Ampel ${light.word}: ${m.trafficLabel}`);
    const lightText = el('div', 'light-text');
    lightText.append(el('span', 'light-label', m.trafficLabel));
    lightText.append(el('span', 'light-sub', `${percent1.format(m.costRatioPercent)} % vom Budget verbraucht`));
    lightWrap.append(dot, lightText);
    top.append(lightWrap);
    top.append(el('span', `light-badge light-badge-${light.className}`, light.word));
    card.append(top);

    // Titel
    const titles = el('div', 'project-titles');
    titles.append(el('h2', 'project-name', project.name));
    titles.append(el('p', 'project-customer', project.customer || 'Ohne Kundenangabe'));
    card.append(titles);

    // Fortschrittsbalken
    const bar = el('div', 'progress');
    bar.setAttribute('role', 'img');
    bar.setAttribute('aria-label', `Budget zu ${percent1.format(m.costRatioPercent)} % verbraucht`);
    const fill = el('span', `progress-fill progress-${light.className}`);
    fill.style.width = `${Math.min(100, Math.max(0, m.costRatioPercent))}%`;
    bar.append(fill);
    card.append(bar);

    // Kennzahlen
    const metricsGrid = el('dl', 'metrics-grid');
    const hourHint = m.overPlannedHours
      ? 'über Plan'
      : `${number2.format(Math.abs(m.hoursVariance))} h offen`;
    const cells = [
      { label: 'Angebots-Budget', value: euro.format(project.budget), hint: `${euro.format(project.hourlyRate)} / h intern` },
      {
        label: 'Kosten verbraucht',
        value: euro.format(m.totalCost),
        hint: `Personal ${euro.format(m.laborCost)} · Material ${euro.format(m.materialCost)}`
      },
      {
        label: 'Marge',
        value: euro.format(m.marginEuro),
        hint: `${percent1.format(m.marginPercent)} % vom Budget`,
        tone: m.marginEuro < 0 ? 'negative' : 'positive'
      },
      {
        label: 'Stunden',
        value: `${number2.format(m.hoursLogged)} / ${number2.format(project.plannedHours)} h`,
        hint: hourHint,
        tone: m.overPlannedHours ? 'negative' : null
      }
    ];
    for (const cell of cells) {
      const item = el('div', 'metric');
      item.append(el('dt', null, cell.label));
      const dd = el('dd');
      dd.append(el('span', `metric-value${cell.tone ? ` is-${cell.tone}` : ''}`, cell.value));
      dd.append(el('span', 'metric-hint', cell.hint));
      item.append(dd);
      metricsGrid.append(item);
    }
    card.append(metricsGrid);

    // Hinweis „Stunden über Plan“
    if (m.overPlannedHours) {
      card.append(el(
        'p',
        'warn-row',
        `Stunden über Plan: ${number2.format(m.hoursLogged)} h gebucht statt ${number2.format(project.plannedHours)} h (+${number2.format(m.hoursVariance)} h).`
      ));
    }

    // Aktionen
    const actions = el('div', 'project-actions');

    const captureButton = el('button', 'btn btn-accent btn-sm', 'Erfassen');
    captureButton.type = 'button';
    captureButton.addEventListener('click', () => openCapture(project.id));

    const detailsButton = el('button', 'btn btn-ghost btn-sm', detailsOpen ? 'Details ausblenden' : 'Details');
    detailsButton.type = 'button';
    detailsButton.setAttribute('aria-expanded', String(detailsOpen));
    detailsButton.addEventListener('click', () => toggleDetails(project.id));

    const csvLink = el('a', 'btn btn-ghost btn-sm', 'CSV');
    csvLink.href = `/api/projects/${project.id}/export.csv`;
    csvLink.setAttribute('download', '');

    actions.append(captureButton, detailsButton, csvLink);
    card.append(actions);

    // Detailbereich (Buchungen + Storno)
    const details = el('div', 'project-details');
    details.hidden = !detailsOpen;
    card.append(details);
    if (detailsOpen) {
      loadDetails(project.id, details);
    }

    return card;
  }

  function toggleDetails(projectId) {
    if (state.openDetails.has(projectId)) {
      state.openDetails.delete(projectId);
    } else {
      state.openDetails.add(projectId);
    }
    renderProjects();
  }

  async function loadDetails(projectId, container) {
    container.replaceChildren(el('p', 'muted small', 'Buchungen werden geladen …'));
    try {
      const detail = await api(`/api/projects/${projectId}`);
      renderDetails(container, detail);
    } catch (error) {
      container.replaceChildren(el('p', 'error-box', error.message));
    }
  }

  function renderDetails(container, detail) {
    container.replaceChildren();

    const split = el('dl', 'detail-split');
    const rows = [
      ['Personalkosten', euro.format(detail.metrics.laborCost)],
      ['Materialkosten', euro.format(detail.metrics.materialCost)],
      ['Buchungen', number2.format(detail.entries.length)]
    ];
    for (const [label, value] of rows) {
      const item = el('div');
      item.append(el('dt', null, label));
      item.append(el('dd', null, value));
      split.append(item);
    }
    container.append(split);

    // Ampel-Erklärung: nur echte Kennzahlen aus der Datenbank, optional per KI formuliert.
    const explainBox = el('div', 'explain-box');
    const explainHead = el('div', 'explain-head');
    explainHead.append(el('h3', 'detail-title', 'Ampel-Erklärung'));
    const explainButton = el('button', 'btn btn-ghost btn-sm', 'Ampel erklären (KI)');
    explainButton.type = 'button';
    explainHead.append(explainButton);
    const explainTarget = el('div', 'explain-result');
    explainTarget.hidden = true;
    explainBox.append(explainHead, explainTarget);
    explainButton.addEventListener('click', () => explainAmpel(detail.id, explainButton, explainTarget));
    container.append(explainBox);

    container.append(el('h3', 'detail-title', `Buchungen (${detail.entries.length})`));

    if (detail.entries.length === 0) {
      container.append(el('p', 'muted small', 'Noch keine Buchungen auf dieser Baustelle.'));
      return;
    }

    const list = el('ul', 'entry-list');
    for (const entry of detail.entries) {
      const li = el('li', 'entry');
      const isTime = entry.kind === 'Time';
      li.append(el('span', `entry-kind entry-kind-${isTime ? 'time' : 'material'}`, isTime ? 'Zeit' : 'Material'));

      const main = el('div', 'entry-main');
      main.append(el('span', 'entry-title', entry.note ? `${entry.employee} · ${entry.note}` : entry.employee));
      main.append(el('span', 'entry-meta', dateTime.format(new Date(entry.createdAt))));
      li.append(main);

      const amountText = isTime
        ? `${number2.format(entry.hours)} h · ${euro.format(entry.amount)}`
        : euro.format(entry.amount);
      li.append(el('span', 'entry-amount', amountText));

      const remove = el('button', 'btn btn-danger btn-sm', 'Stornieren');
      remove.type = 'button';
      remove.setAttribute('aria-label', `Buchung von ${entry.employee} stornieren`);
      remove.addEventListener('click', () => stornoEntry(entry, detail));
      li.append(remove);

      list.append(li);
    }
    container.append(list);
  }

  async function explainAmpel(projectId, button, target) {
    button.disabled = true;
    button.textContent = 'Erklärung wird erstellt …';
    target.hidden = false;
    target.replaceChildren(el('p', 'muted small', 'Das lokale Modell erklärt die Ampel mit den echten Kennzahlen aus der Datenbank …'));
    try {
      const data = await api(`/api/projects/${projectId}/explain`, { method: 'POST' });
      target.replaceChildren();
      const isAi = data.source === 'ai';
      target.append(el('span', `explain-source explain-source-${isAi ? 'ai' : 'fallback'}`, isAi ? 'KI-Erklärung' : 'Vorlage (KI nicht verfügbar)'));
      target.append(el('p', 'explain-text', data.explanation));
      if (!isAi && data.reason) {
        target.append(el('p', 'muted small', `Grund: ${data.reason}`));
      }
      const m = data.facts;
      target.append(el(
        'p',
        'explain-basis',
        `Basis (SQLite): Budget ${euro.format(m.budget)} · Personalkosten ${euro.format(m.laborCost)} · Materialkosten ${euro.format(m.materialCost)} · Gesamtkosten ${euro.format(m.totalCost)} · Kostenquote ${percent1.format(m.costRatioPercent)} % · Marge ${euro.format(m.marginEuro)} (${percent1.format(m.marginPercent)} %) · Stunden ${number2.format(m.hoursLogged)} von ${number2.format(m.plannedHours)} h`
      ));
    } catch (error) {
      target.replaceChildren(el('p', 'error-box', error.message));
    } finally {
      button.disabled = false;
      button.textContent = 'Ampel erklären (KI)';
    }
  }

  async function stornoEntry(entry, detail) {
    const label = entry.kind === 'Time'
      ? `${number2.format(entry.hours)} h von ${entry.employee}`
      : `${euro.format(entry.amount)} von ${entry.employee}`;
    if (!window.confirm(`Buchung „${label}“ auf „${detail.name}“ wirklich stornieren?`)) {
      return;
    }

    try {
      await api(`/api/entries/${entry.id}`, { method: 'DELETE' });
      showToast(`Buchung storniert (${label}).`, 'info');
      await loadProjects();
    } catch (error) {
      showToast(error.message, 'error');
    }
  }

  // ------------------------------------------------------------------ Toolbar

  $('#print-dashboard').addEventListener('click', () => window.print());

  $('#refresh-dashboard').addEventListener('click', async () => {
    await loadProjects();
    showToast('Daten aktualisiert.', 'info');
  });

  $('#reset-demo').addEventListener('click', async () => {
    if (!window.confirm('Alle Baustellen und Buchungen löschen und die drei Demo-Baustellen (Grün, Gelb, Rot) neu anlegen?')) {
      return;
    }
    try {
      await api('/api/demo/reset', { method: 'POST' });
      state.openDetails.clear();
      await loadProjects();
      showToast('Demo-Daten neu geladen: Grün, Gelb und Rot.', 'success');
    } catch (error) {
      showToast(error.message, 'error');
    }
  });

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
        `Gebucht: ${amountText} auf „${updated.name}“. Ampel: ${lightWord(updated.metrics.trafficLight)} – ${percent1.format(updated.metrics.costRatioPercent)} % vom Budget.`,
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

  // ------------------------------------------------------------------ Beleg (KI)

  const receipt = {
    draft: null,
    hints: [],
    meta: null,
    form: $('#receipt-form'),
    project: $('#receipt-project'),
    employee: $('#receipt-employee'),
    text: $('#receipt-text'),
    error: $('#receipt-error'),
    panel: $('#receipt-draft'),
    itemsBody: $('#draft-items'),
    supplier: $('#draft-supplier'),
    date: $('#draft-date'),
    notes: $('#draft-notes'),
    notesList: $('#draft-notes-list'),
    sum: $('#draft-sum'),
    total: $('#draft-total'),
    sumWarning: $('#draft-sum-warning'),
    metaLine: $('#receipt-meta'),
    extractButton: $('#receipt-extract'),
    confirmButton: $('#receipt-confirm'),
    discardButton: $('#receipt-discard')
  };

  function formatDraftNumber(value) {
    if (value === null || value === undefined || !Number.isFinite(Number(value))) return '';
    const number = Number(value);
    return String(Math.round(number * 1000) / 1000).replace('.', ',');
  }

  function setReceiptError(message) {
    if (!receipt.error) return;
    receipt.error.hidden = !message;
    receipt.error.textContent = message || '';
  }

  function showReceiptFieldError(field, message) {
    const slot = $(`.field-error[data-error-for="${field}"]`, receipt.form);
    if (slot) slot.textContent = message || '';
  }

  function renderReceiptProjects() {
    if (!receipt.project) return;
    const current = receipt.project.value;
    receipt.project.replaceChildren();
    if (state.projects.length === 0) {
      const option = el('option', null, 'Keine Baustelle vorhanden');
      option.value = '';
      receipt.project.append(option);
      return;
    }
    const placeholder = el('option', null, 'Bitte wählen …');
    placeholder.value = '';
    receipt.project.append(placeholder);
    for (const project of state.projects) {
      const option = el('option', null, `${project.name} – ${lightWord(project.metrics.trafficLight)} (${percent1.format(project.metrics.costRatioPercent)} %)`);
      option.value = String(project.id);
      receipt.project.append(option);
    }
    const ids = new Set(state.projects.map((project) => String(project.id)));
    const recent = readStored(STORAGE.recentProject);
    receipt.project.value = ids.has(current) ? current : recent && ids.has(recent) ? recent : '';
  }

  function draftCell(label) {
    const cell = document.createElement('td');
    cell.dataset.label = label;
    return cell;
  }

  function draftInput(className, value, ariaLabel, placeholder) {
    const input = document.createElement('input');
    input.type = 'text';
    input.className = `draft-input ${className}`;
    input.autocomplete = 'off';
    input.setAttribute('aria-label', ariaLabel);
    input.value = value;
    if (placeholder) input.placeholder = placeholder;
    return input;
  }

  function createDraftRow(item) {
    const row = document.createElement('tr');

    const descriptionCell = draftCell('Beschreibung');
    const description = draftInput('draft-desc', item.description || '', 'Beschreibung', 'Material');
    description.maxLength = 200;
    descriptionCell.append(description);

    const quantityCell = draftCell('Menge');
    const quantity = draftInput('draft-qty', formatDraftNumber(item.quantity), 'Menge', '1');
    quantity.inputMode = 'decimal';
    quantityCell.append(quantity);

    const unitPriceCell = draftCell('Einzelpreis (€)');
    const unitPrice = draftInput('draft-unitprice', formatDraftNumber(item.unitPrice), 'Einzelpreis in Euro', '0,00');
    unitPrice.inputMode = 'decimal';
    unitPriceCell.append(unitPrice);

    const lineTotalCell = draftCell('Summe (€)');
    const lineTotal = draftInput('draft-linetotal', formatDraftNumber(item.lineTotal), 'Positionssumme in Euro', '0,00');
    lineTotal.inputMode = 'decimal';
    lineTotalCell.append(lineTotal);

    const removeCell = draftCell('');
    const remove = el('button', 'draft-remove', '×');
    remove.type = 'button';
    remove.setAttribute('aria-label', 'Position entfernen');
    remove.addEventListener('click', () => {
      row.remove();
      updateDraftTotals();
    });
    removeCell.append(remove);

    for (const input of [quantity, unitPrice, lineTotal]) {
      input.addEventListener('input', updateDraftTotals);
    }

    row.append(descriptionCell, quantityCell, unitPriceCell, lineTotalCell, removeCell);
    return row;
  }

  function readDraftRows() {
    return $$('#draft-items tr').map((row) => {
      const description = $('.draft-desc', row).value.trim();
      const quantity = parseInputNumber($('.draft-qty', row).value);
      const unitPrice = parseInputNumber($('.draft-unitprice', row).value);
      const rawLineTotal = $('.draft-linetotal', row).value.trim();
      let lineTotal = rawLineTotal === '' ? NaN : parseInputNumber(rawLineTotal);
      if (!Number.isFinite(lineTotal) && Number.isFinite(quantity) && Number.isFinite(unitPrice)) {
        lineTotal = Math.round(quantity * unitPrice * 100) / 100;
      }
      return { row, description, quantity, unitPrice, lineTotal };
    });
  }

  function updateDraftTotals() {
    if (!receipt.draft) return;
    const rows = readDraftRows();

    for (const entry of rows) {
      const lineTotalInput = $('.draft-linetotal', entry.row);
      const computed = Number.isFinite(entry.quantity) && Number.isFinite(entry.unitPrice)
        ? Math.round(entry.quantity * entry.unitPrice * 100) / 100
        : NaN;
      lineTotalInput.placeholder = lineTotalInput.value.trim() === '' && Number.isFinite(computed)
        ? formatDraftNumber(computed)
        : '0,00';
    }

    const bookable = rows.filter((entry) => Number.isFinite(entry.lineTotal) && entry.lineTotal > 0);
    const sum = bookable.reduce((total, entry) => total + entry.lineTotal, 0);
    receipt.sum.textContent = bookable.length > 0 ? euro.format(sum) : '–';
    const receiptTotal = receipt.draft.totalPrice;
    const hasReceiptTotal = receiptTotal !== null && receiptTotal !== undefined && Number.isFinite(Number(receiptTotal));
    receipt.total.textContent = hasReceiptTotal ? euro.format(Number(receiptTotal)) : 'nicht angegeben';

    const difference = hasReceiptTotal && bookable.length > 0 ? Math.abs(sum - Number(receiptTotal)) : 0;
    receipt.sumWarning.textContent = difference > 0.005
      ? `Summe der Positionen und Gesamtsumme laut Beleg unterscheiden sich um ${euro.format(difference)} – bitte prüfen.`
      : '';

    receipt.confirmButton.disabled = bookable.length === 0;
    receipt.confirmButton.textContent = bookable.length === 0
      ? 'Als Material buchen'
      : `Als Material buchen (${bookable.length})`;
  }

  function renderDraft() {
    if (!receipt.draft) {
      receipt.panel.hidden = true;
      return;
    }

    const draft = receipt.draft;
    receipt.panel.hidden = false;
    receipt.supplier.value = draft.supplier || '';
    receipt.date.value = draft.date || '';
    receipt.itemsBody.replaceChildren();
    for (const item of draft.items || []) {
      receipt.itemsBody.append(createDraftRow(item));
    }

    const notes = [];
    for (const text of draft.uncertainties || []) notes.push({ kind: 'KI', text });
    for (const text of receipt.hints || []) notes.push({ kind: 'Prüfung', text });
    receipt.notesList.replaceChildren();
    for (const note of notes) {
      const entry = document.createElement('li');
      entry.append(el('span', `note-tag note-tag-${note.kind === 'KI' ? 'ai' : 'check'}`, note.kind));
      entry.append(el('span', null, note.text));
      receipt.notesList.append(entry);
    }
    receipt.notes.hidden = notes.length === 0;

    const meta = receipt.meta || {};
    const modelText = meta.provider === 'mock'
      ? 'Mock (Offline-Demo, kein echtes Modell)'
      : `${meta.model || 'Modell'} über ${meta.provider || 'KI'}`;
    const seconds = ((meta.durationMs || 0) / 1000).toFixed(1).replace('.', ',');
    receipt.metaLine.textContent = `Quelle: ${modelText} · ${seconds} s · Nichts gebucht, bis du bestätigst.`;

    updateDraftTotals();
  }

  function discardReceipt() {
    receipt.draft = null;
    receipt.hints = [];
    receipt.meta = null;
    receipt.panel.hidden = true;
    receipt.itemsBody.replaceChildren();
    receipt.notes.hidden = true;
    receipt.notesList.replaceChildren();
    receipt.sumWarning.textContent = '';
    receipt.confirmButton.disabled = false;
    receipt.confirmButton.textContent = 'Als Material buchen';
  }

  async function extractReceipt() {
    showReceiptFieldError('text', '');
    setReceiptError('');
    const text = receipt.text.value.trim();
    if (text.length < 10) {
      showReceiptFieldError('text', 'Bitte Beleg-Text einfügen (mindestens 10 Zeichen).');
      receipt.text.focus();
      return;
    }

    receipt.extractButton.disabled = true;
    receipt.extractButton.textContent = 'Beleg wird gelesen …';
    try {
      const data = await api('/api/ai/receipts/extract', { method: 'POST', body: { text } });
      receipt.draft = data.draft;
      receipt.hints = data.hints || [];
      receipt.meta = { provider: data.provider, model: data.model, durationMs: data.durationMs };
      renderDraft();
      showToast('Beleg-Entwurf erstellt – noch nicht gebucht. Bitte prüfen und bestätigen.', 'info');
    } catch (error) {
      discardReceipt();
      setReceiptError(error.errors && error.errors.text ? error.errors.text : error.message);
    } finally {
      receipt.extractButton.disabled = false;
      receipt.extractButton.textContent = 'Beleg auslesen (lokal, KI)';
    }
  }

  async function confirmReceipt() {
    showReceiptFieldError('projectId', '');
    showReceiptFieldError('employee', '');
    setReceiptError('');

    const projectId = receipt.project.value;
    const employee = receipt.employee.value.trim();
    const items = readDraftRows()
      .filter((entry) => Number.isFinite(entry.lineTotal) && entry.lineTotal > 0)
      .map((entry) => ({ description: entry.description || 'Material', amount: Math.round(entry.lineTotal * 100) / 100 }));

    if (!projectId) {
      showReceiptFieldError('projectId', 'Bitte zuerst eine Baustelle wählen.');
      receipt.project.focus();
      return;
    }
    if (employee.length < 2) {
      showReceiptFieldError('employee', 'Bitte deinen Namen eingeben (mindestens 2 Zeichen).');
      receipt.employee.focus();
      return;
    }
    if (items.length === 0) {
      setReceiptError('Keine buchbare Position – bitte mindestens einen Betrag größer als 0 € eingeben.');
      return;
    }
    if (items.some((item) => item.amount > 1000000)) {
      setReceiptError('Ein Betrag ist zu groß (höchstens 1.000.000 € pro Position).');
      return;
    }

    const project = state.projects.find((entry) => String(entry.id) === projectId);
    const sum = items.reduce((total, item) => total + item.amount, 0);
    const question = `${items.length} Materialbuchung${items.length === 1 ? '' : 'en'} über ${euro.format(sum)} auf „${project ? project.name : 'Baustelle'}“ buchen?`;
    if (!window.confirm(question)) return;

    receipt.confirmButton.disabled = true;
    receipt.confirmButton.textContent = 'Wird gebucht …';
    try {
      const result = await api('/api/ai/receipts/confirm', {
        method: 'POST',
        body: { projectId, employee, supplier: receipt.supplier.value, items }
      });
      saveStored(STORAGE.employee, employee);
      saveStored(STORAGE.recentProject, String(projectId));

      const updated = result.project;
      const tone = updated.metrics.trafficLight === 'Green'
        ? 'success'
        : updated.metrics.trafficLight === 'Yellow' ? 'warn' : 'error';
      showToast(
        `Gebucht: ${result.entries.length} Materialbuchung${result.entries.length === 1 ? '' : 'en'} auf „${updated.name}“. Ampel: ${lightWord(updated.metrics.trafficLight)} – ${percent1.format(updated.metrics.costRatioPercent)} % vom Budget.`,
        tone
      );

      discardReceipt();
      receipt.text.value = '';
      await loadProjects();
      window.location.hash = '#baustellen';
    } catch (error) {
      if (error.errors) {
        showReceiptFieldError('projectId', error.errors.projectId || '');
        showReceiptFieldError('employee', error.errors.employee || '');
        const other = Object.entries(error.errors)
          .filter(([field]) => field !== 'projectId' && field !== 'employee')
          .map(([, message]) => message);
        if (other.length > 0) setReceiptError(other.join(' '));
      } else {
        setReceiptError(error.message);
      }
      updateDraftTotals();
    }
  }

  if (receipt.form) {
    const storedReceiptEmployee = readStored(STORAGE.employee);
    if (storedReceiptEmployee) receipt.employee.value = storedReceiptEmployee;
    receipt.employee.addEventListener('change', () => {
      const name = receipt.employee.value.trim();
      if (name.length >= 2) saveStored(STORAGE.employee, name);
    });
    receipt.text.addEventListener('input', () => showReceiptFieldError('text', ''));
    receipt.form.addEventListener('submit', (event) => {
      event.preventDefault();
      extractReceipt();
    });
    receipt.extractButton.addEventListener('click', extractReceipt);
    receipt.confirmButton.addEventListener('click', confirmReceipt);
    receipt.discardButton.addEventListener('click', () => {
      discardReceipt();
      setReceiptError('');
      showToast('Entwurf verworfen – nichts gebucht.', 'info');
    });
  }

  // ------------------------------------------------------------------ Start

  const printDate = $('#print-date');
  if (printDate) {
    printDate.textContent = `Stand: ${dateTime.format(new Date())} · Alle Beträge netto in Euro.`;
  }

  window.addEventListener('hashchange', applyHash);
  highlightHourChip();
  applyHash();

  const initialLoad = loadProjects();
  if (new URLSearchParams(window.location.search).get('print') === '1') {
    initialLoad.then(() => window.setTimeout(() => window.print(), 400));
  }
})();
