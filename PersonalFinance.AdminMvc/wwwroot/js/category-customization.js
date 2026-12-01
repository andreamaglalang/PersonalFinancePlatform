(function () {
    'use strict';
    const validHex = value => /^#[0-9a-f]{6}$/i.test(value);
    function hslToHex(h, s, l) {
        s /= 100; l /= 100;
        const a = s * Math.min(l, 1 - l);
        const f = n => { const k = (n + h / 30) % 12; return Math.round(255 * (l - a * Math.max(-1, Math.min(k - 3, 9 - k, 1)))).toString(16).padStart(2, '0'); };
        return ('#' + f(0) + f(8) + f(4)).toUpperCase();
    }
    function hexToHsl(hex) {
        const [r,g,b] = [1,3,5].map(i => parseInt(hex.slice(i,i+2),16)/255);
        const max = Math.max(r,g,b), min = Math.min(r,g,b), d = max-min, l=(max+min)/2;
        const h = !d ? 0 : (max===r ? ((g-b)/d+6)%6 : max===g ? (b-r)/d+2 : (r-g)/d+4)*60;
        return [h, d ? d/(1-Math.abs(2*l-1))*100 : 0, l*100];
    }
    function foreground(hex) {
        const rgb=[1,3,5].map(i=>parseInt(hex.slice(i,i+2),16)/255).map(v=>v<=.04045?v/12.92:((v+.055)/1.055)**2.4);
        return .2126*rgb[0]+.7152*rgb[1]+.0722*rgb[2] > .179 ? '#000000' : '#FFFFFF';
    }
    if (typeof module !== 'undefined') module.exports={validHex,hslToHex,hexToHsl,foreground};
    if (typeof document === 'undefined') return;
    const catalog=window.owliCategoryCatalog, icons=catalog.groups.flatMap(g=>g.icons);
    function init(root) {
        if(root.dataset.ready) return; root.dataset.ready='true';
        const form=root.closest('form'), mode=root.querySelector('[name=IconMode]'), icon=root.querySelector('[name=IconKey]'), hex=root.querySelector('[data-category-hex]');
        let fallbackId = Number(root.dataset.categoryId) || 0;
        const name=()=>form.querySelector('[name=Name]')?.value||'';
        const type=()=>form.querySelector('[name=Type]:checked')?.value||form.querySelector('[name=Type]')?.value||form.dataset.categoryType||'Expense';
        const suggest=()=>catalog.rules.find(r=>r.terms.some(t=>name().toLowerCase().includes(t)))?.key||(name().toLowerCase().startsWith('other')?'dots':type()==='Income'?'coins':'tag');
        const resolved=()=>mode.value==='Auto'||!icons.some(i=>i.key===icon.value)?suggest():icon.value;
        const ranges=[...root.querySelectorAll('[data-hsl]')];
        function render(sync=true) {
            const color=validHex(hex.value)?hex.value.toUpperCase():catalog.presets[Math.abs(fallbackId)%catalog.presets.length].hex;
            hex.setCustomValidity(!hex.value||validHex(hex.value)?'':'Enter a six-digit HEX color, such as #8B5CF6.');
            if(sync){ const values=hexToHsl(color); ranges.forEach((r,i)=>r.value=values[i]); }
            root.querySelectorAll('[data-icon-key]').forEach(b=>b.setAttribute('aria-pressed',String(mode.value!=='Auto'&&icon.value===b.dataset.iconKey)));
            root.querySelector('[data-icon-auto]').setAttribute('aria-pressed',String(mode.value==='Auto'||!icon.value));
            root.querySelectorAll('[data-color-hex]').forEach(b=>{const selected=b.dataset.colorHex===hex.value.toUpperCase();b.setAttribute('aria-pressed',String(selected));b.textContent=selected?'✓':'';});
            const preview=root.querySelector('[data-category-preview]');preview.style.backgroundColor=color;preview.style.color=foreground(color);preview.querySelector('span').textContent=name()||'Category preview';preview.querySelector('use').setAttribute('href','/icons/category-icons.svg#'+resolved());
        }
        icons.forEach(i=>{const b=document.createElement('button');b.type='button';b.title=i.label;b.setAttribute('aria-label',i.label);b.dataset.iconKey=i.key;
            const svg=document.createElementNS('http://www.w3.org/2000/svg','svg'),use=document.createElementNS(svg.namespaceURI,'use');svg.setAttribute('viewBox','0 0 24 24');svg.setAttribute('aria-hidden','true');use.setAttribute('href','/icons/category-icons.svg#'+i.key);svg.append(use);b.append(svg);b.onclick=()=>{mode.value='Manual';icon.value=i.key;render();};root.querySelector('[data-icon-grid]').append(b);});
        catalog.presets.forEach(c=>{const b=document.createElement('button');b.type='button';b.dataset.colorHex=c.hex;b.title=c.label+' '+c.hex;b.setAttribute('aria-label',b.title);b.style.backgroundColor=c.hex;b.style.color=foreground(c.hex);b.onclick=()=>{hex.value=c.hex;hex.dispatchEvent(new Event('input',{bubbles:true}));};root.querySelector('[data-color-grid]').append(b);});
        root.querySelector('[data-icon-auto]').onclick=()=>{mode.value='Auto';icon.value='';render();};
        root.addEventListener('input',e=>{if(e.target.matches('[data-hsl]')){hex.value=hslToHex(...ranges.map(r=>Number(r.value)));render(false);}else render();});
        form.addEventListener('input',e=>{if(!root.contains(e.target))render();});form.addEventListener('change',()=>render());
        root.owliReset=(key,color,t,id=0)=>{fallbackId=id;icon.value=key||'';mode.value='Keep';hex.value=color||'';form.dataset.categoryType=t;render();};
        render();
    }
    const scan=()=>document.querySelectorAll('[data-category-customization]').forEach(init);
    document.addEventListener('DOMContentLoaded',scan);new MutationObserver(scan).observe(document.documentElement,{childList:true,subtree:true});
})();
