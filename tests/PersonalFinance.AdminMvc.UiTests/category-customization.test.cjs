const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const crypto = require('node:crypto');
const root = path.resolve(__dirname, '../..');
const math = require(path.join(root,'PersonalFinance.AdminMvc/wwwroot/js/category-customization.js'));
const manifest = JSON.parse(fs.readFileSync(path.join(root,'shared/category-customization/catalog.json'),'utf8'));
const sandbox={window:{}};
vm.runInNewContext(fs.readFileSync(path.join(root,'PersonalFinance.AdminMvc/wwwroot/js/category-catalog.js'),'utf8'),sandbox);
let passed=0;
function check(name, body){body();passed++;console.log('PASS '+name);}
check('Canonical provenance is independent of Windows text line endings',()=>{
 const raw=fs.readFileSync(path.join(root,'shared/category-customization/catalog.json'),'utf8').replaceAll('\r\n','\n');
 assert.equal(sandbox.window.owliCategoryCatalog.manifestSha256,crypto.createHash('sha256').update(raw).digest('hex'));
});
check('All 44 icon identifiers, labels and ordering match canonical manifest',()=>{
 const expected=manifest.groups.flatMap(g=>g.icons.map(i=>[i.key,i.label]));
 assert.equal(expected.length,44);
 assert.deepEqual(JSON.parse(JSON.stringify(sandbox.window.owliCategoryCatalog.groups.flatMap(g=>g.icons.map(i=>[i.key,i.label])))),expected);
});
check('All 16 presets and labels match canonical manifest',()=>assert.deepEqual(JSON.parse(JSON.stringify(sandbox.window.owliCategoryCatalog.presets)),manifest.presets));
check('HEX rejects invalid symbols, alpha, short forms and whitespace',()=>{
 ['#123456','#abcdef'].forEach(v=>assert.ok(math.validHex(v)));
 ['#fff','#12345678','red','#GGGGGG','#123456 ',''].forEach(v=>assert.ok(!math.validHex(v)));
});
check('HSL controls round-trip every preset and custom extremes',()=>{
 [...manifest.presets.map(c=>c.hex),'#123ABC','#000000','#FFFFFF','#808080'].forEach(v=>assert.equal(math.hslToHex(...math.hexToHsl(v)),v));
});
check('Foreground switches for readable custom black and white colors',()=>{
 assert.equal(math.foreground('#FFFFFF'),'#000000');assert.equal(math.foreground('#000000'),'#FFFFFF');
});
check('Shared editor never resets parent forms or injects category names as HTML',()=>{
 const source=fs.readFileSync(path.join(root,'PersonalFinance.AdminMvc/wwwroot/js/category-customization.js'),'utf8');
 assert.ok(source.includes('.textContent=name()'));assert.ok(!source.includes('.innerHTML'));assert.ok(!source.includes('form.reset('));
});
console.log(`Category customization JS: ${passed} passed, 0 failed.`);
