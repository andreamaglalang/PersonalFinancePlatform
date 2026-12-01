// Isolated browser test: actual editor scripts, synthetic DOM/data, no API/server/device access.
const fs=require('node:fs'),path=require('node:path'),cp=require('node:child_process');
const root=path.resolve(__dirname,'../..'),out=path.resolve(process.argv[2]||path.join(root,'android/.local/category-browser'));
fs.mkdirSync(out,{recursive:true});
const read=p=>fs.readFileSync(path.join(root,p),'utf8');
const component=read('PersonalFinance.AdminMvc/Views/Shared/_CategoryCustomization.cshtml').replace(/@\{[\s\S]*?\r?\n\}/,'').split(/\r?\n/).filter(l=>!l.startsWith('@')).join('\n').replaceAll('@Model.IconMode','Keep').replaceAll('@Model.IconKey','').replaceAll('@initialColor','');
const script=p=>'<script>'+read(p)+'</script>';
const page=`<!doctype html><meta charset="utf-8"><title>OWLI category editor verification</title><style>body{font:16px system-ui;background:#faf8ff;color:#211b33;max-width:560px;margin:24px auto}button{font:inherit}input,select{padding:8px}dialog{border:1px solid #8b5cf6;border-radius:16px}</style><style>${read('PersonalFinance.AdminMvc/wwwroot/css/category-customization.css')}</style>
<h1>OWLI category editor</h1><p>Synthetic isolated browser test</p><form id="parent"><input name="Amount" value="123.45"><input name="Description" value="Unsaved draft"><input name="Type" type="radio" value="Expense" checked><select id="CategoryId"><option value="1">Food</option></select><div data-inline-category data-select="CategoryId" data-type="Expense" data-admin="false" data-options-url="/fixture/options" data-save-url="/fixture/save" data-icon-url="/fixture/icon"><button type="button" data-inline-add>Add category</button><button type="button" data-inline-edit>Edit category</button><span data-inline-result></span></div></form>
<dialog id="inline-category-dialog"><form data-inline-category-form><input name="__RequestVerificationToken" value="synthetic-antiforgery"><h2 id="inline-category-title">Add category</h2><p data-inline-category-status hidden></p><label>Category name<input name="Name" required maxlength="50"></label><p data-inline-type></p>${component}<button type="submit" data-inline-save>Save category</button><button type="button" data-inline-cancel>Cancel</button></form></dialog><pre id="results">PENDING</pre>
<script>
let rows=[{categoryId:1,name:'Food',type:'Expense',colorHEX:null,iconKey:null,isActive:true,editable:true}];let lastWrite=null,offline=false;
window.fetch=async function(url,options={}){if(offline)throw new TypeError('Synthetic offline');if(options.method==='POST'){lastWrite=Object.fromEntries(options.body);const saved={categoryId:Number(lastWrite.Id)||2,name:lastWrite.Name,type:lastWrite.Type,colorHEX:lastWrite.ColorHEX||null,iconKey:lastWrite.IconMode==='Manual'?lastWrite.IconKey:null,isActive:true,editable:true};rows=rows.filter(r=>r.categoryId!==saved.categoryId).concat(saved);return new Response(JSON.stringify(saved),{status:200});}return new Response(JSON.stringify(rows),{status:200});};
</script>${script('PersonalFinance.AdminMvc/wwwroot/js/category-catalog.js')}${script('PersonalFinance.AdminMvc/wwwroot/js/category-customization.js')}${script('PersonalFinance.AdminMvc/wwwroot/js/inline-categories.js')}
<script>
window.addEventListener('load',async()=>{const results=[];const check=(ok,name)=>{results.push({name,pass:!!ok});if(!ok)throw Error(name);};const wait=()=>new Promise(r=>setTimeout(r,100));const q=s=>document.querySelector(s);const input=(element,value)=>{element.value=value;element.dispatchEvent(new Event('input',{bubbles:true}));};
try{
q('[data-inline-add]').click();await wait();
check(q('dialog').open&&q('[data-icon-grid]').children.length===44,'Add dialog opens with all 44 icons');
check(q('[data-color-grid]').children.length===16,'All 16 preset colors appear');
input(q('dialog [name=Name]'),'New category');q('[data-icon-key=pill]').click();input(q('dialog [name=Name]'),'Renamed category');
check(q('[name=IconKey]').value==='pill'&&q('[name=IconMode]').value==='Manual','Renaming preserves manual icon');
q('[data-color-hex="#22C55E"]').click();check(q('[data-category-hex]').value==='#22C55E','Preset synchronizes HEX');
const hue=q('[data-hsl=h]');input(hue,'210');check(q('[data-category-hex]').value.startsWith('#'),'Hue synchronizes custom HEX');
input(q('[data-category-hex]'),'#123ABC');check(q('[data-category-preview] span').textContent==='Renamed category','Preview synchronizes name');
check(!q('[data-category-hex]').validationMessage,'Six-digit custom HEX accepted');input(q('[data-category-hex]'),'#GGGGGG');check(!!q('[data-category-hex]').validationMessage,'Invalid custom HEX rejected');input(q('[data-category-hex]'),'#123ABC');
q('dialog form').dispatchEvent(new Event('submit',{bubbles:true,cancelable:true}));await wait();await wait();
check(lastWrite.IconKey==='pill'&&lastWrite.ColorHEX==='#123ABC'&&lastWrite.__RequestVerificationToken==='synthetic-antiforgery','Save preserves icon, custom color and antiforgery token');
check(q('#CategoryId').value==='2'&&!q('dialog').open,'Confirmed category automatically selected');
check(q('[name=Amount]').value==='123.45'&&q('[name=Description]').value==='Unsaved draft','Parent financial inputs preserved');
q('[data-inline-edit]').click();await wait();check(q('[name=IconKey]').value==='pill','Reopened editor loads persisted icon');q('[data-inline-cancel]').click();
check(q('[name=Amount]').value==='123.45','Cancellation preserves parent draft');
offline=true;q('[data-inline-add]').click();await wait();check(q('[data-inline-save]').disabled&&q('[name=Amount]').value==='123.45','Offline failure blocks save and preserves parent draft');q('[data-inline-cancel]').click();
}catch(e){results.push({name:'Unexpected exception: '+e.message,pass:false});}
q('#results').textContent=JSON.stringify(results);document.title=results.every(x=>x.pass)?'PASS':'FAIL';
});</script>`;
const html=path.join(out,'editor-test.html');fs.writeFileSync(html,page);
const args=['--headless','--disable-gpu','--no-first-run','--no-default-browser-check','--user-data-dir='+path.join(out,'chrome-profile'),'--virtual-time-budget=5000','--dump-dom',new URL('file:///'+html.replaceAll('\\','/')).href];
const result=cp.spawnSync('C:/Program Files/Google/Chrome/Application/chrome.exe',args,{encoding:'utf8',timeout:60000,windowsHide:true,maxBuffer:4000000});
fs.writeFileSync(path.join(out,'browser-dom.html'),result.stdout||'');fs.writeFileSync(path.join(out,'browser-stderr.log'),result.stderr||'');
const match=(result.stdout||'').match(/<pre id="results">([^<]+)<\/pre>/);
if(!match||match[1]==='PENDING'){console.error('Browser verification did not complete; inspect artifacts.');process.exit(1);}
const results=JSON.parse(match[1].replaceAll('&amp;','&').replaceAll('&gt;','>').replaceAll('&lt;','<'));
fs.writeFileSync(path.join(out,'results.json'),JSON.stringify(results,null,2));
results.forEach(r=>console.log((r.pass?'PASS ':'FAIL ')+r.name));
console.log('Browser checks: '+results.filter(r=>r.pass).length+' passed, '+results.filter(r=>!r.pass).length+' failed.');
process.exit(results.every(r=>r.pass)?0:1);
