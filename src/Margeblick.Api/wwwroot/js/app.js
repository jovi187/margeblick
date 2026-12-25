/* Margeblick App – Basis (Issue #3): Baustellen-Anlage und Liste. */
(() => {
  'use strict';

  const state = {
    projects: [],
    summary: null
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
    }, 4200);
  }

  // ------------------------------------------------------------------ Dashboard

  async function loadProjects() {
    try {
      const data = await api('/api/projects');
      state.projects = data.projects;
      state.summary = data.summary;
      renderSummary();
      renderProjects();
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

  // Basis-Karte (Issue #3). Das vollständige Dashboard mit Ampel folgt in Issue #5.
  function buildProjectCard(project) {
    const card = el('article', 'project-card');
    card.dataset.projectId = String(project.id);

    const head = el('div', 'project-head');
    const titles = el('div');
    titles.append(el('h2', 'project-name', project.name));
    titles.append(el('p', 'project-customer', project.customer || 'Ohne Kundenangabe'));
    head.append(titles);
    head.append(el('span', 'pill', 'Neu angelegt'));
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

    return card;
  }

  // ------------------------------------------------------------------ Neuer Auftrag (Dialog)

  const dialog = $('#project-dialog');
  const form = $('#project-form');

  function openProjectDialog() {
    clearFormErrors();
    form.reset();
    $('#project-rate').value = '45,00';
    dialog.showModal();
    window.setTimeout(() => $('#project-name').focus(), 30);
  }

  function clearFormErrors() {
    for (const node of $$('.field-error', form)) node.textContent = '';
    for (const input of $$('input', form)) input.removeAttribute('aria-invalid');
  }

  function showFormErrors(errors) {
    for (const [field, message] of Object.entries(errors || {})) {
      const slot = $(`.field-error[data-error-for="${field}"]`, form);
      if (slot) slot.textContent = message;
      const input = form.elements.namedItem(field);
      if (input && input.setAttribute) input.setAttribute('aria-invalid', 'true');
    }
    const firstInvalid = $('input[aria-invalid="true"]', form);
    if (firstInvalid) firstInvalid.focus();
  }

  function setSubmitting(isSubmitting) {
    const button = $('#submit-project');
    button.disabled = isSubmitting;
    button.textContent = isSubmitting ? 'Wird angelegt …' : 'Auftrag anlegen';
  }

  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    clearFormErrors();

    const body = {
      name: form.elements.namedItem('name').value,
      customer: form.elements.namedItem('customer').value,
      budget: form.elements.namedItem('budget').value,
      plannedHours: form.elements.namedItem('plannedHours').value,
      hourlyRate: form.elements.namedItem('hourlyRate').value
    };

    setSubmitting(true);
    try {
      const created = await api('/api/projects', { method: 'POST', body });
      dialog.close();
      showToast(`Auftrag „${created.name}“ angelegt.`, 'success');
      await loadProjects();
    } catch (error) {
      if (error.errors) {
        showFormErrors(error.errors);
      } else {
        showToast(error.message, 'error');
      }
    } finally {
      setSubmitting(false);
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

  loadProjects();
})();
