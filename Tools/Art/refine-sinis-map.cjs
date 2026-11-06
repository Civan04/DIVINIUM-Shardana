// Adds editable art layers to a native Krita export; existing geographic layers are retained.
const fs = require('node:fs');
const path = require('node:path');
const { createCanvas, loadImage, Path2D } = require('@napi-rs/canvas');
const JSZip = require('jszip');
const xml = require('xml-js');
const sharp = require('sharp');
const root = path.resolve(__dirname, '../..');
const work = process.argv[2];
if (!work) throw new Error('Pass the staging directory containing Refinement_Source.ora.');
const W = 3200, H = 1800;
const out = path.join(root, 'Docs/Design/Cartografia');
const geography = JSON.parse(fs.readFileSync(path.join(out, 'Sinis_Base_Geografica.geojson')));
const routeData = JSON.parse(fs.readFileSync(path.join(out, 'Sinis_Localita_Percorsi.json')));
let seed = 291029;
function random() { seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0; return seed / 4294967296; }
function point(lon, lat) { return [(lon - 8.25) / .626 * W, (40.12 - lat) / .27 * H]; }
function polygon(geometry) {
    let result = new Path2D();
    for (let rings of geometry.type === 'MultiPolygon' ? geometry.coordinates : [geometry.coordinates])
        for (let ring of rings) {
            ring.forEach(([lon, lat], i) => { const [x, y] = point(lon, lat); i ? result.lineTo(x, y) : result.moveTo(x, y); });
            result.closePath();
        }
    return result;
}
function canvas() { return createCanvas(W, H); }
function wash(ctx, coordinates, color) {
    ctx.beginPath();
    coordinates.forEach(([x, y], i) => i ? ctx.lineTo(x, y) : ctx.moveTo(x, y));
    ctx.closePath(); ctx.fillStyle = color; ctx.fill();
}
function segmentDistance(x, y, a, b) {
    const dx = b[0] - a[0], dy = b[1] - a[1];
    const t = Math.max(0, Math.min(1, ((x - a[0]) * dx + (y - a[1]) * dy) / (dx * dx + dy * dy || 1)));
    return Math.hypot(x - a[0] - t * dx, y - a[1] - t * dy);
}
const routes = routeData.routes.map(r => r.coordinates.map(p => point(...p)));
const markers = routeData.locations.map(p => point(p.lon, p.lat));
function clearOfRoutes(x, y) {
    return markers.every(p => Math.hypot(x - p[0], y - p[1]) > 62) &&
        routes.every(points => points.slice(1).every((b, i) => segmentDistance(x, y, points[i], b) > 24));
}
function tree(ctx, x, y, s, olive) {
    ctx.strokeStyle = '#5b5c3f'; ctx.lineWidth = 2;
    ctx.beginPath(); ctx.moveTo(x, y + s); ctx.lineTo(x, y - s * .2); ctx.stroke();
    ctx.fillStyle = olive ? '#657c4d' : '#477f68';
    ctx.beginPath(); ctx.moveTo(x - s, y);
    ctx.bezierCurveTo(x - s * 1.3, y - s, x - s * .4, y - s * 1.5, x, y - s * 1.1);
    ctx.bezierCurveTo(x + s, y - s * 1.8, x + s * 1.6, y - s * .6, x + s, y);
    ctx.quadraticCurveTo(x, y + s * .6, x - s, y); ctx.fill();
    ctx.strokeStyle = '#284f43'; ctx.lineWidth = 1; ctx.stroke();
    ctx.fillStyle = olive ? '#9aab66' : '#79a37a';
    ctx.beginPath(); ctx.ellipse(x - s * .28, y - s * .65, s * .55, s * .28, -.3, 0, Math.PI * 2); ctx.fill();
}

(async () => {
    const source = await JSZip.loadAsync(fs.readFileSync(path.join(work, 'Refinement_Source.ora')));
    const currentProjection = await sharp(path.join(out, 'Sinis_Mappa.png')).raw().toBuffer();
    const sourceProjection = await sharp(await source.file('mergedimage.png').async('nodebuffer')).raw().toBuffer();
    const approved = sourceProjection.equals(currentProjection) ? source : await JSZip.loadAsync(fs.readFileSync(path.join(work, 'Sinis_Mappa.ora')));
    const approvedProjection = await sharp(await approved.file('mergedimage.png').async('nodebuffer')).raw().toBuffer();
    if (!approvedProjection.equals(currentProjection)) throw new Error('The approved layered export no longer matches the current review image.');
    const approvedDoc = xml.xml2js(await approved.file('stack.xml').async('string'));
    const approvedEntries = approvedDoc.elements.find(e=>e.name==='image').elements.find(e=>e.name==='stack').elements.filter(e=>e.name==='layer');
    const document = xml.xml2js(await source.file('stack.xml').async('string'));
    const image = document.elements.find(e => e.name === 'image');
    const stack = image.elements.find(e => e.name === 'stack');
    const generatedNames = new Set(['01b - Profondita marine / illustrativa', '03b - Praterie, coste e rilievi / cromie',
        '06b - Boschetti, macchia e rocce / gruppi', '07b - Acque lagunari e canneti']);
    stack.elements = stack.elements.filter(e => e.name !== 'layer' || !generatedNames.has(e.attributes.name));
    const original = stack.elements.filter(e => e.name === 'layer');
    const reconciled=[];
    for (const node of original) {
        if (!/^(08|09|10|12) -/.test(node.attributes.name)) continue;
        const newer = approvedEntries.find(e=>e.attributes.name===node.attributes.name);
        if (!newer) throw new Error('Approved counterpart is missing: '+node.attributes.name);
        const payload = await approved.file(newer.attributes.src).async('nodebuffer');
        const oldPayload = await source.file(node.attributes.src).async('nodebuffer');
        if (!payload.equals(oldPayload)) reconciled.push(node.attributes.name);
        source.file(node.attributes.src,payload);
        for (const key of ['x','y','opacity','visibility']) node.attributes[key]=newer.attributes[key];
    }
    if (Number(image.attributes.w) !== W || Number(image.attributes.h) !== H) throw new Error('Unexpected map dimensions.');
    const terrain = original.find(e => e.attributes.name.startsWith('03 -'));
    const mask = canvas(), maskCtx = mask.getContext('2d');
    maskCtx.drawImage(await loadImage(await source.file(terrain.attributes.src).async('nodebuffer')),
        Number(terrain.attributes.x || 0), Number(terrain.attributes.y || 0));
    const pixels = maskCtx.getImageData(0, 0, W, H).data;
    const isDry = (x, y) => x >= 0 && y >= 0 && x < W && y < H && pixels[(Math.floor(y) * W + Math.floor(x)) * 4 + 3] > 200;
    const land = polygon(geography.features.find(f => f.properties.kind === 'land').geometry);
    const waters = geography.features.filter(f => f.properties.kind === 'water');
    const layers = [];
    function add(name, drawing, before, clip = false) {
        if (clip) { const c = drawing.getContext('2d'); c.globalCompositeOperation = 'destination-in'; c.drawImage(mask, 0, 0); }
        layers.push({ name, bytes: drawing.toBuffer('image/png'), before });
    }

    const sea = canvas(), sc = sea.getContext('2d');
    sc.fillStyle = '#245769'; sc.fillRect(0, 0, W, H);
    for (const [width, color] of [[310, '#2d6576'], [190, '#357b87'], [100, '#4b9295'], [40, '#6aa7a3']]) {
        sc.lineWidth = width; sc.lineJoin = 'round'; sc.strokeStyle = color; sc.stroke(land);
    }
    for (let i = 0; i < 20000; i++) {
        const x = random() * W, y = random() * H;
        sc.fillStyle = random() > .5 ? 'rgba(230,238,217,.025)' : 'rgba(15,55,68,.03)';
        sc.fillRect(x, y, 2, 1);
    }
    for (let i = 0; i < 90; i++) {
        let x = random() * W, y = random() * H;
        if (sc.isPointInPath(land, x, y, 'evenodd') || !clearOfRoutes(x, y)) continue;
        sc.strokeStyle = 'rgba(202,224,211,.17)'; sc.lineWidth = 1.4;
        sc.beginPath(); sc.moveTo(x - 10, y); sc.quadraticCurveTo(x, y - 3, x + 10, y); sc.stroke();
    }
    add('01b - Profondita marine / illustrativa', sea, '01 -');

    const terrainArt = canvas(), tc = terrainArt.getContext('2d');
    tc.filter = 'blur(26px)';
    tc.fillStyle = 'rgba(169,185,117,.48)'; tc.fillRect(0, 0, W, H);
    tc.lineWidth = 115; tc.lineJoin = 'round'; tc.strokeStyle = 'rgba(222,197,138,.60)'; tc.stroke(land);
    wash(tc, [[1500,0],[3200,0],[3200,550],[2910,600],[2580,480],[2360,550],[2080,320],[1840,340],[1670,170]], 'rgba(150,141,109,.75)');
    wash(tc, [[1520,0],[2160,0],[2450,195],[2360,305],[2050,230],[1810,115],[1650,200]], 'rgba(183,165,122,.70)');
    wash(tc, [[1920,510],[2180,420],[2390,550],[2760,600],[3200,470],[3200,1100],[2790,1230],[2510,1060],[2280,1170],[2030,920]], 'rgba(135,169,103,.56)');
    wash(tc, [[1450,480],[1690,450],[1840,630],[1790,890],[1550,1010],[1420,860],[1270,740]], 'rgba(116,156,105,.43)');
    wash(tc, [[830,1010],[990,900],[1160,1010],[1280,1230],[1110,1550],[880,1720],[750,1540],[700,1300]], 'rgba(199,180,112,.54)');
    wash(tc, [[2000,1330],[2270,1190],[2620,1290],[2860,1590],[3200,1630],[3200,1800],[2030,1800]], 'rgba(198,185,122,.53)');
    tc.filter = 'none';
    for (let i = 0; i < 70; i++) {
        let x = 1700 + random() * 1500, y = 30 + random() * 550;
        if (!isDry(x, y) || !clearOfRoutes(x, y)) continue;
        let s = 22 + random() * 30;
        wash(tc, [[x-s,y+12],[x-s*.38,y-s*.45],[x,y-s],[x+s*.4,y-s*.2],[x+s,y+10]], 'rgba(120,116,86,.28)');
        wash(tc, [[x,y-s],[x+s*.4,y-s*.2],[x+s,y+10],[x+2,y+6]], 'rgba(92,109,87,.31)');
        tc.strokeStyle = 'rgba(82,92,68,.50)'; tc.lineWidth = 1.4;
        tc.beginPath(); tc.moveTo(x-s,y+12); tc.lineTo(x,y-s); tc.lineTo(x+s,y+10); tc.stroke();
    }
    add('03b - Praterie, coste e rilievi / cromie', terrainArt, '04 -', true);

    const plants = canvas(), pc = plants.getContext('2d');
    for (const [cx,cy,rx,ry,count,olive] of [[1750,600,210,160,65,0],[2050,360,280,120,65,1],
        [2570,510,300,170,90,1],[2910,950,240,220,80,0],[2160,1070,190,230,65,0],
        [1090,1190,120,140,38,1],[1570,1500,170,110,42,1]]) {
        for (let i = 0; i < count; i++) {
            const a = random()*Math.PI*2, r = Math.sqrt(random()), x = cx+Math.cos(a)*rx*r, y=cy+Math.sin(a)*ry*r;
            if (isDry(x,y) && clearOfRoutes(x,y)) tree(pc,x,y,6+random()*5,olive);
        }
    }
    for (let i=0;i<90;i++) {
        const x=700+random()*900,y=750+random()*1000;
        if(!isDry(x,y)||!clearOfRoutes(x,y))continue;
        const s=3+random()*5;
        wash(pc,[[x-s,y],[x-s*.5,y-s*.8],[x+s*.5,y-s],[x+s,y],[x,y+s*.4]],'rgba(153,143,108,.65)');
        pc.strokeStyle='rgba(94,110,80,.45)'; pc.lineWidth=1; pc.beginPath();pc.moveTo(x-s,y);pc.lineTo(x+s,y);pc.stroke();
    }
    add('06b - Boschetti, macchia e rocce / gruppi',plants,'07 -',true);

    const lakes=canvas(), lc=lakes.getContext('2d');
    for(const feature of waters) {
        const p=polygon(feature.geometry), name=feature.properties.name;
        lc.fillStyle=/Porcus/.test(name)?'#a9bba3':/Mistras|Sali|Sale/.test(name)?'#83b5ac':'#609b91';
        lc.globalAlpha=.9; lc.fill(p,'evenodd'); lc.globalAlpha=1;
        lc.strokeStyle='#c8d2ad';lc.lineWidth=2;lc.stroke(p);
    }
    for(let i=0;i<500;i++) {
        const x=750+random()*1200,y=420+random()*1000;
        if(!isDry(x,y)||!clearOfRoutes(x,y))continue;
        const nearWater=waters.some(f=>{const bounds=f.geometry.coordinates[0];return bounds.some(([lon,lat])=>{const q=point(lon,lat);return Math.hypot(q[0]-x,q[1]-y)<24;});});
        if(!nearWater)continue;
        lc.strokeStyle='rgba(84,123,77,.65)';lc.lineWidth=1.4;lc.beginPath();lc.moveTo(x-4,y);lc.lineTo(x-6,y-9);lc.moveTo(x,y);lc.lineTo(x,y-13);lc.moveTo(x+4,y);lc.lineTo(x+6,y-8);lc.stroke();
    }
    add('07b - Acque lagunari e canneti',lakes,'08 -');

    // Preserve every existing layer and pixel payload; only the old uniform symbols are hidden.
    const additions = new Map();
    for (let [i,layer] of layers.entries()) {
        const src='data/refinement-'+i+'.png'; source.file(src,layer.bytes);
        const node={type:'element',name:'layer',attributes:{name:layer.name,src,x:'0',y:'0',opacity:'1',visibility:'visible','composite-op':'svg:src-over'}};
        additions.set(layer.before,node);
        fs.writeFileSync(path.join(work,'Refinement_Layer_'+i+'.png'),layer.bytes);
    }
    const merged=[];
    for(const node of stack.elements) {
        if(node.name==='layer') {
            const name=node.attributes.name;
            if(name.startsWith('05 -')||name.startsWith('06 -'))node.attributes.visibility='hidden';
            for(const [prefix,addition] of additions)if(name.startsWith(prefix)) {
                // Add above the old stack position. Original route layers remain above all new artwork.
                if(prefix==='08 -') continue;
                merged.push(addition);
            }
        }
        merged.push(node);
        if(node.name==='layer'&&node.attributes.name.startsWith('08 -'))merged.push(additions.get('08 -'));
    }
    stack.elements=merged;
    source.file('stack.xml',xml.js2xml(document,{spaces:2}));
    source.file('mimetype','image/openraster',{compression:'STORE'});
    async function projection(zip, entries) {
        const overlay=[];
        for(const e of entries.filter(e=>e.name==='layer'&&e.attributes.visibility!=='hidden').reverse())
            overlay.push({input:await zip.file(e.attributes.src).async('nodebuffer'),left:Number(e.attributes.x||0),top:Number(e.attributes.y||0)});
        const mergedImage=await sharp({create:{width:W,height:H,channels:4,background:{r:0,g:0,b:0,alpha:0}}}).composite(overlay).png().toBuffer();
        zip.file('mergedimage.png',mergedImage);
        zip.file('Thumbnails/thumbnail.png',await sharp(mergedImage).resize(256,144).png().toBuffer());
    }
    await projection(source,stack.elements);
    fs.writeFileSync(path.join(work,'Refinement_Review.ora'),await source.generateAsync({type:'nodebuffer',compression:'DEFLATE'}));
    async function exportOra(filename, mode) {
        const copy=await JSZip.loadAsync(await source.generateAsync({type:'nodebuffer'}));
        const doc=xml.xml2js(await copy.file('stack.xml').async('string'));
        const entries=doc.elements.find(e=>e.name==='image').elements.find(e=>e.name==='stack').elements;
        for(const e of entries.filter(e=>e.name==='layer'))
            if(Number.parseInt(e.attributes.name,10)> (mode==='unity'?10:7))e.attributes.visibility='hidden';
        copy.file('stack.xml',xml.js2xml(doc,{spaces:2}));
        await projection(copy,entries);
        fs.writeFileSync(path.join(work,filename),await copy.generateAsync({type:'nodebuffer',compression:'DEFLATE'}));
    }
    await exportOra('Refinement_Unity.ora','unity'); await exportOra('Refinement_Territory.ora','territory');
    fs.writeFileSync(path.join(work,'Refinement_SourceAudit.json'),JSON.stringify({originalLayers:original.length,
        newLayers:layers.map(l=>l.name),reconciledToApprovedExport:reconciled,routesAndGeographyChanged:false},null,2)+'\n');
    console.log(JSON.stringify({originalLayers:original.length,newLayers:layers.map(l=>l.name),reconciledToApprovedExport:reconciled,routesAndGeographyChanged:false}));
})().catch(error=>{console.error(error);process.exitCode=1;});
