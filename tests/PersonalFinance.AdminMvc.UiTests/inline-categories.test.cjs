// Executes the actual browser module against a minimal DOM/fetch adapter. No packages or live API.
const fs = require('node:fs');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const path = require('node:path');
const script = fs.readFileSync(path.join(__dirname, '../../PersonalFinance.AdminMvc/wwwroot/js/inline-categories.js'), 'utf8');
let checks = 0;
const check = (value, message) => { assert.ok(value, message); checks++; };
const row = (id, name, editable = true, type = 'Expense') => ({ categoryId: id, name, editable, type, colorHEX: '#7C3AED', isActive: true });
function fixture(responses) {
    const listeners = {};
    const dlisteners = {};
    const flisteners = {};
    const calls = [];
    const name = { value: '', disabled: false, focus() {} };
    const color = { value: '#7C3AED', disabled: false };
    const save = { disabled: false };
    const cancel = { disabled: false };
    const result = { textContent: '' };
    const status = { textContent: '', hidden: true };
    const title = {};
    class Option {
        constructor(text, value, _, selected) { Object.assign(this, { text, value, selected, dataset: {} }); }
    }
    const select = { options: [new Option('Food', '1', false, true)], value: '1', changes: 0,
        replaceChildren(...items) { this.options = items; }, add(item) { this.options.push(item); },
        dispatchEvent() { this.changes++; } };
    const draft = { amount: '123.45', currency: 'PHP', date: '2026-12-01', description: 'Keep my draft', clientId: 'unchanged-client-id', version: 'unchanged-version' };
    const parent = { querySelector: q => q.includes('Type') ? { value: 'Expense' } : select, matches: () => false };
    const toolbar = { dataset: { select: 'CategoryId', type: 'Expense', admin: 'false', optionsUrl: '/InlineCategories/Options', saveUrl: '/InlineCategories/Save' },
        closest: () => parent, querySelector: () => result };
    const form = { elements: { Name: name, ColorHEX: color },
        querySelector: () => save, addEventListener: (key, fn) => { flisteners[key] = fn; } };
    const dialog = { open: false, showModal() { this.open = true; }, close() { this.open = false; dlisteners.close?.(); },
        querySelector: q => q === 'form' ? form : q === 'h2' ? title : q.includes('status') ? status : q.includes('Name') ? name : q.includes('ColorHEX') ? color : q.includes('cancel') ? cancel : save,
        querySelectorAll: () => [name, color, save, cancel], addEventListener: (key, fn) => { dlisteners[key] = fn; } };
    const document = { addEventListener: (key, fn) => { (listeners[key] ??= []).push(fn); }, getElementById: () => dialog };
    class FormData extends Map { constructor() { super([['Name', name.value], ['ColorHEX', color.value], ['__RequestVerificationToken', 'fixture-csrf']]); } }
    const fetch = async (url, options) => {
        calls.push({ url: String(url), options });
        const next = await responses.shift();
        if (next instanceof Error) throw next;
        if (!next) throw Error('Unexpected fetch');
        return { ok: next.status == null || next.status < 400, status: next.status ?? 200, redirected: false,
            text: async () => JSON.stringify(next.body ?? null) };
    };
    vm.runInNewContext(script, { document, location: { href: 'https://localhost/Member/Activity/Create' }, fetch, URL, FormData, Option, AbortController, setTimeout, clearTimeout, Event: class {} });
    for (const listener of listeners.DOMContentLoaded) listener();
    const click = async edit => {
        const action = { closest: () => toolbar, hasAttribute: () => edit };
        const target = { closest: q => q.includes('data-inline-add') ? action : null };
        for (const listener of listeners.click) await listener({ target });
    };
    const close = async () => { for (const listener of listeners.click) await listener({ target: { closest: q => q.includes('data-inline-cancel') ? cancel : null } }); };
    const submit = () => flisteners.submit({ preventDefault() {}, target: form });
    return { click, close, submit, calls, draft, select, name, color, save, status, dialog, toolbar, result };
}
(async () => {
    let f = fixture([{ body: [row(1, 'Food')] }, { body: row(2, 'Travel') }, { body: [row(1, 'Food'), row(2, 'Travel')] }]);
    const original = JSON.stringify(f.draft);
    await f.click(false); f.name.value = 'Travel'; await f.submit();
    check(f.select.value === '2', 'New category automatically selected');
    check(f.select.options.some(x => x.value === '2' && x.text === 'Travel'), 'Category options refreshed');
    check(f.select.changes === 1, 'Existing selector change behavior notified');
    check(JSON.stringify(f.draft) === original, 'All unrelated parent financial fields and transaction identities preserved');
    check(!f.dialog.open && f.result.className.includes('feedback-success'), 'Confirmed save closes with green feedback');
    check(f.calls[1].options.body.get('__RequestVerificationToken') === 'fixture-csrf', 'Antiforgery token sent without bearer exposure');
    check(f.calls[1].options.body.get('Type') === 'Expense', 'Creation respects parent category type');
    await f.submit(); check(f.calls.length === 3, 'Repeated submit after close sends nothing');

    f = fixture([{ body: [row(1, 'Food')] }, { body: row(1, 'Meals') }, { body: [row(1, 'Meals')] }]);
    await f.click(true); f.name.value = 'Meals'; await f.submit();
    check(f.calls[1].options.body.get('Id') === 1, 'Editing keeps the original category ID');
    check(f.calls[1].options.body.get('OriginalName') === 'Food', 'Snapshot supplied for intervening edit detection');
    check(f.select.value === '1' && f.select.options[1].text === 'Meals', 'Edited category stays selected with refreshed name');

    const uncolored = { ...row(1, 'Food'), colorHEX: null };
    f = fixture([{ body: [uncolored] }, { body: { ...uncolored, name: 'Meals' } }, { body: [{ ...uncolored, name: 'Meals' }] }]);
    await f.click(true); f.name.value = 'Meals'; await f.submit();
    check(!f.calls[1].options.body.has('ColorHEX'), 'A name-only edit preserves an existing null color');

    f = fixture([{ body: [row(1, 'Food')] }]); await f.click(false);
    for (const value of [' food ', '', 'X'.repeat(51), 'Bad\nName']) { f.name.value = value; await f.submit(); }
    check(f.calls.length === 1, 'Duplicate, empty, excessive and control-character names do not send mutations');
    check(f.status.className.includes('feedback-error'), 'Validation errors remain red');
    await f.close(); check(!f.dialog.open && f.draft.amount === '123.45', 'Cancel leaves parent draft intact');

    f = fixture([{ body: [row(1, 'Shared', false)] }]); await f.click(true); await f.submit();
    check(f.save.disabled && f.calls.length === 1, 'Protected category cannot be submitted, including programmatic repeat');

    f = fixture([new Error('offline')]); await f.click(false); await f.submit();
    check(f.save.disabled && f.calls.length === 1, 'Unavailable categories block mutation');
    check(f.draft.description === 'Keep my draft', 'Offline load preserves parent input');

    f = fixture([{ body: [row(1, 'Food')] }, new Error('response lost')]); await f.click(false); f.name.value = 'Travel'; await f.submit(); await f.submit();
    check(f.calls.length === 2 && f.save.disabled, 'Unknown outcome blocks blind retry');
    check(f.status.className.includes('feedback-warning'), 'Unknown outcome is amber');
    check(f.draft.clientId === 'unchanged-client-id', 'Ambiguous category outcome never replaces transaction idempotency identity');

    f = fixture([{ body: [row(1, 'Food')] }, { status: 409 }]); await f.click(false); f.name.value = 'Travel'; await f.submit(); await f.submit();
    check(f.calls.length === 2 && f.status.className.includes('feedback-error'), 'Conflict blocks repeated write and stays red');

    f = fixture([{ body: [row(1, 'Food')] }, { body: row(9, 'Transport') }, new Error('refresh unavailable')]); await f.click(false); f.name.value = 'Transport'; await f.submit();
    check(f.select.value === '9' && f.result.className.includes('feedback-success'), 'Confirmed new identity retained even when refresh fails');
    check(f.select.options.some(x => x.value === '1'), 'Existing cached options preserved on refresh failure');

    let finishRead;
    f = fixture([new Promise(resolve => { finishRead = resolve; })]);
    const opening = f.click(false); await Promise.resolve(); await f.close();
    check(!f.dialog.open && f.draft.amount === '123.45', 'Read-only loading can be canceled without losing the parent draft');
    finishRead({ body: [row(1, 'Food')] }); await opening;
    check(!f.dialog.open, 'Late category load cannot reopen a canceled dialog');
    console.log(`Inline browser-module checks: ${checks} passed, 0 failed (minimal DOM; no live API or database).`);
})().catch(e => { console.error(e); process.exitCode = 1; });
