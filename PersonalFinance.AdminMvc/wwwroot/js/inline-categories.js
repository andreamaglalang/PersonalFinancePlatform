(function () {
    'use strict';
    const sameName = (a, b) => a.trim().toLowerCase() === b.trim().toLowerCase();
    function problem(name, type, id, categories) {
        if (!name.trim() || name.trim().length > 50 || /[\x00-\x1f\x7f]/.test(name)) return 'Use a category name of 1 to 50 characters.';
        if (categories.some(c => c.categoryId !== id && c.type === type && sameName(c.name, name))) return 'A category of this type already has that name.';
        return null;
    }
    if (typeof module !== 'undefined') module.exports = { problem, sameName };
    if (typeof document === 'undefined') return;
    let context = null;
    let busy = false;
    let writing = false;
    async function request(url, options = {}) {
        const controller = new AbortController();
        const timer = setTimeout(() => controller.abort(), 15000);
        try {
            const response = await fetch(url, { ...options, signal: controller.signal });
            const body = await response.text();
            return { ok: response.ok, status: response.status, redirected: response.redirected,
                json: async () => JSON.parse(body), text: async () => body };
        }
        finally { clearTimeout(timer); }
    }
    const dialog = () => document.getElementById('inline-category-dialog');
    const status = (text, kind = 'error') => {
        const box = dialog().querySelector('[data-inline-category-status]');
        box.textContent = text; box.className = 'feedback feedback-' + kind; box.hidden = !text;
    };
    const setBusy = (value, mutation = false) => {
        busy = value;
        writing = value && mutation;
        dialog().querySelectorAll('button,input,select').forEach(b => { b.disabled = value; });
        dialog().querySelector('[data-inline-cancel]').disabled = writing;
    };
    async function options(toolbar) {
        const url = new URL(toolbar.dataset.optionsUrl, location.href);
        url.searchParams.set('admin', toolbar.dataset.admin);
        const response = await request(url, { headers: { Accept: 'application/json' }, cache: 'no-store' });
        if (!response.ok || response.redirected) throw new Error('Categories could not be loaded. Check your connection and session. Your form is unchanged.');
        const items = await response.json();
        if (!Array.isArray(items)) throw new Error('Categories could not be loaded.');
        return items;
    }
    document.addEventListener('click', async event => {
        const action = event.target.closest('[data-inline-add],[data-inline-edit]');
        if (!action || busy || context) return;
        const toolbar = action.closest('[data-inline-category]');
        const parent = toolbar.closest('form');
        const select = parent?.querySelector('[id="' + toolbar.dataset.select + '"]');
        const type = parent?.querySelector('input[name="Type"]:checked')?.value || toolbar.dataset.type;
        const id = Number(toolbar.dataset.fixedId || select?.value || 0);
        const edit = action.hasAttribute('data-inline-edit');
        if (edit && !id) { toolbar.querySelector('[data-inline-result]').textContent = 'Choose a category first.'; return; }
        context = { toolbar, parent, select, type, id: edit ? id : 0, items: [], current: null };
        const opened = context;
        dialog().querySelector('[name="Name"]').value = '';
        dialog().showModal(); setBusy(true); status('Loading categories…', 'information');
        try {
            const items = await options(toolbar);
            if (context !== opened) return;
            const current = edit ? items.find(c => c.categoryId === id) : null;
            context.items = items; context.current = current;
            if (edit && (!current || !current.editable)) throw new Error('This category is protected. Use the appropriate dedicated category management page.');
            if (current && current.type !== type) throw new Error('The selected category type has changed. Reload the form.');
            dialog().querySelector('h2').textContent = edit ? 'Edit category' : 'Add category';
            dialog().querySelector('[name="Name"]').value = current?.name || '';
            dialog().querySelector('[data-inline-type]').textContent = type + ' category';
            dialog().querySelector('[data-category-customization]').owliReset(current?.iconKey, current?.colorHEX || (edit ? null : '#8B5CF6'), type, current?.categoryId || 0);
            setBusy(false); status(''); dialog().querySelector('[name="Name"]').focus();
        } catch (error) {
            if (context !== opened) return;
            context.blocked = true;
            setBusy(false); dialog().querySelector('[data-inline-save]').disabled = true;
            status(error.message);
        }
    });
    function close() { if (!writing) { setBusy(false); dialog().close(); context = null; } }
    document.addEventListener('click', e => { if (e.target.closest('[data-inline-cancel]')) close(); });
    document.addEventListener('input', e => {
        if (context && e.target.closest('[data-category-customization]') && e.target.matches('[data-category-hex],[data-hsl]')) context.colorTouched = true;
    });
    document.addEventListener('DOMContentLoaded', () => {
        dialog()?.addEventListener('cancel', e => { e.preventDefault(); close(); });
        dialog()?.addEventListener('close', () => { if (!busy) context = null; });
        dialog()?.querySelector('form').addEventListener('submit', async e => {
            e.preventDefault();
            if (busy || !context || context.blocked) return;
            const c = context;
            const form = e.target;
            const name = form.elements.Name.value.trim();
            const invalid = problem(name, c.type, c.id, c.items);
            if (invalid) { status(invalid); return; }
            const body = new FormData(form);
            body.set('Id', c.id); body.set('Admin', c.toolbar.dataset.admin); body.set('Type', c.type);
            body.set('Name', name);
            if (c.current) {
                body.set('OriginalName', c.current.name);
                if (c.current.iconKey) body.set('OriginalIcon', c.current.iconKey);
                if (c.current.colorHEX) body.set('OriginalColor', c.current.colorHEX);
                else if (!c.colorTouched) body.delete('ColorHEX');
            }
            setBusy(true, true); status('Saving category…', 'information');
            let confirmed = false;
            try {
                const response = await request(c.toolbar.dataset.saveUrl, { method: 'POST', body, headers: { Accept: 'application/json' } });
                if (!response.ok || response.redirected) {
                    if (response.status >= 500 || response.redirected) throw new Error('unknown');
                    setBusy(false);
                    status(response.status === 409 ? 'The name already exists or the category changed. Cancel and reopen to refresh.' : 'Category was not saved. Check your session, permissions and values.');
                    if ([401,403,404,409].includes(response.status)) { c.blocked = true; form.querySelector('[data-inline-save]').disabled = true; }
                    return;
                }
                const saved = await response.json();
                if (!(saved.categoryId > 0) || saved.type !== c.type) throw new Error('unknown');
                confirmed = true;
                let items;
                try { items = await options(c.toolbar); }
                catch (_) { items = c.items.filter(x => x.categoryId !== saved.categoryId).concat(saved); }
                if (c.select) {
                    // Only replace category options. No parent input, validation or transaction identity is reset.
                    const selected = saved.categoryId.toString();
                    const visible = items.filter(x => x.isActive || x.categoryId === saved.categoryId || x.categoryId.toString() === c.select.value);
                    c.select.replaceChildren(new Option('Choose a category', ''));
                    for (const item of visible) {
                        const option = new Option(item.name, item.categoryId.toString(), false, item.categoryId.toString() === selected);
                        option.dataset.type = item.type;
                        if (c.parent.matches('[data-transaction-entry]') || item.type === c.type) c.select.add(option);
                    }
                    c.select.value = selected;
                    if (c.parent.matches('[data-transaction-entry]')) {
                        try {
                            const url = new URL(c.toolbar.dataset.iconUrl, location.href);
                            url.searchParams.set('id', saved.categoryId);
                            const icon = await request(url);
                            if (icon.ok && !icon.redirected) {
                                let template = c.parent.querySelector('template[data-category-icon="' + saved.categoryId + '"]');
                                if (!template) { template = document.createElement('template'); template.dataset.categoryIcon = saved.categoryId; c.parent.append(template); }
                                template.innerHTML = await icon.text();
                            }
                        } catch (_) { /* Category save stays confirmed even when its optional icon cannot be refreshed. */ }
                    }
                    c.select.dispatchEvent(new Event('change', { bubbles: true }));
                }
                c.toolbar.querySelector('[data-inline-result]').textContent = 'Category saved: ' + saved.name + '.';
                c.toolbar.querySelector('[data-inline-result]').className = 'feedback feedback-success';
                setBusy(false); close();
            } catch (_) {
                setBusy(false);
                status(confirmed ? 'Category saved. Cancel and reopen to refresh the options.' : 'Save outcome is unknown. Cancel and reopen to refresh categories before trying again. Your financial draft is preserved.', confirmed ? 'success' : 'warning');
                // The API has no idempotency key. Never blindly repeat an ambiguous category mutation.
                c.blocked = true;
                form.querySelector('[data-inline-save]').disabled = true;
            }
        });
    });
})();
