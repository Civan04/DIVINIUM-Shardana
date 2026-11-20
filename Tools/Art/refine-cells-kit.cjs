// Refine canonical architectural modules through native Blockbench.
const fs = require('node:fs'), path = require('node:path'), os = require('node:os');
const { spawn, execFileSync } = require('node:child_process');
const { PNG } = require('pngjs');
const { connect } = require('./create-c1-blockbench-pilot.cjs');
const index = process.argv.indexOf('--project');
const root = index < 0 ? path.resolve(__dirname, '../..') : path.resolve(process.argv[index + 1]);
const folder = path.join(root, 'Assets/Art/Environment/Chapter01/Cells');
const modules = ['CellsWall4', 'CellsWall2', 'CellsCorner4', 'CellsPortal4', 'CellsFloor4', 'CellsFloor4x2', 'CellsGate2', 'CellsCameraEnclosure'];
const names = process.argv.includes('--only-enclosure') ? ['CellsCameraEnclosure'] : modules;
async function evaluate(client, expression) {
    const result = await client.call('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
    if (result.exceptionDetails) throw Error(JSON.stringify(result.exceptionDetails));
    return result.result.value;
}
async function main() {
    const paletteFile = path.join(folder, 'Textures/CellsPalette.png');
    const palette = PNG.sync.read(fs.readFileSync(paletteFile));
    for (let y = 0; y < 144; y++) for (let x = 0; x < 256; x++) {
        const color = x < 128 ? [76, 86, 89] : [46, 57, 61];
        const grain = (x * 17 + y * 23 + x * y) % 127;
        const delta = grain === 0 ? -5 : grain === 126 ? 4 : 0;
        palette.data.set([...color.map(v => v + delta), 255], (y * 256 + x) * 4);
    }
    fs.writeFileSync(paletteFile, PNG.sync.write(palette));
    const dataURL = 'data:image/png;base64,' + fs.readFileSync(paletteFile).toString('base64');
    let app, client;
    const report = [];
    try {
        try { if ((await fetch('http://127.0.0.1:9333/json/list')).ok) throw Error('Debug port occupied'); }
        catch (error) { if (error.message === 'Debug port occupied') throw error; }
        const install = execFileSync('flatpak', ['info', '--show-location', 'net.blockbench.Blockbench'], { encoding: 'utf8' }).trim();
        const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'divinium-cells-blockbench-'));
        app = spawn(path.join(install, 'files/bin/Blockbench/blockbench'), ['--no-sandbox', '--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--remote-debugging-port=9333', '--user-data-dir=' + profile], { stdio: 'ignore' });
        for (let i = 0; i < 100; i++) { try { client = await connect(); break; } catch {} await new Promise(r => setTimeout(r, 200)); }
        if (!client) throw Error('Blockbench unavailable');
        for (let i = 0; i < 100; i++) {
            if (await evaluate(client, "typeof Codecs !== 'undefined' && typeof newProject === 'function' && !!Interface.tab_bar")) break;
            if (i === 99) throw Error('Blockbench did not mount');
            await new Promise(r => setTimeout(r, 100));
        }
        for (const name of names) {
            const source = path.join(folder, 'Sources', name + '.bbmodel');
            const project = fs.existsSync(source) ? JSON.parse(fs.readFileSync(source)) : null;
            await evaluate(client, `(async()=>{
                ${project ? `Codecs.project.load(${JSON.stringify(project)}, {path:${JSON.stringify(source)},no_file:true});` : `newProject(Formats.free); Project.name=${JSON.stringify(name)};`}
                const texture=Texture.all[0]||new Texture({name:'CellsPalette.png'}).add(false); texture.fromDataURL(${JSON.stringify(dataURL)});
                texture.uv_width=Project.texture_width=256;texture.uv_height=Project.texture_height=256;
                if(!texture.img.complete||!texture.img.naturalWidth)await new Promise(r=>texture.img.addEventListener('load',r,{once:true}));
                for(const element of [...Outliner.elements])element.remove();
                const group=Group.all[0]||new Group({name:${JSON.stringify(name)}}).init();
                const box=(label,a,b,material='stone')=>{
                    const cube=new Cube({name:label,from:a.map(v=>v*16),to:b.map(v=>v*16),autouv:0,box_uv:false}).addTo(group).init();
                    const origin=material==='mortar'?[128,8]:material==='bronze'?[8,152]:[0,8];
                    for(const [side,face]of Object.entries(cube.faces)){
                        const axes=side==='up'||side==='down'?[0,2]:side==='east'||side==='west'?[2,1]:[0,1];
                        face.texture=texture.uuid;face.uv=[...origin,origin[0]+(b[axes[0]]-a[axes[0]])*32,origin[1]+(b[axes[1]]-a[axes[1]])*32];
                    }
                    return cube;
                };
                const wall=(label,width,convert=(a,b)=>[a,b])=>{
                    const add=(name,a,b,mat)=>{const points=convert(a,b);box(label+' '+name,...points,mat);};
                    add('recessed joints',[-width/2,0,-.15],[width/2,3.25,.15],'mortar');
                    add('plinth',[-width/2,0,-.2],[width/2,.28,.2]);
                    add('crown',[-width/2,3.03,-.2],[width/2,3.25,.2]);
                    const gap=.015625, rowHeight=(3.03-.28)/4;
                    for(let row=0;row<4;row++){
                        const y=.28+row*rowHeight,step=1,shift=row%2?.5:0;
                        for(let x=-width/2-shift;x<width/2;x+=step){
                            const left=Math.max(-width/2,x),right=Math.min(width/2,x+step);
                            if(right-left<.05)continue;
                            add('ashlar '+row+' '+x,[left+gap/2,y+gap/2,-.18],[right-gap/2,y+rowHeight-gap/2,.18]);
                        }
                    }
                };
                const name=${JSON.stringify(name)};
                if(name==='CellsCameraEnclosure'){
                    // Outside the unchanged solid rear wall: a visual return, never extra playable space.
                    box('West camera return',[-2.2,0,-8.6],[-1.8,3.25,-7]);
                    box('East camera return',[1.8,0,-8.6],[2.2,3.25,-7]);
                    box('Camera floor return',[-1.8,-.25,-8.6],[1.8,0,-7]);
                    for(let i=0;i<2;i++)box('Interior ceiling '+i,[-2,3.25,-8.6+i*3.8],[2,3.45,-4.8+i*3.8]);
                }else if(name==='CellsWall4'||name==='CellsWall2')wall('Wall',name==='CellsWall4'?4:2);
                else if(name==='CellsCorner4'){
                    wall('Rear wall',4,(a,b)=>[[a[0],a[1],a[2]+1.8],[b[0],b[1],b[2]+1.8]]);
                    wall('Return wall',3.6,(a,b)=>[[-1.8+a[2],a[1],a[0]-.2],[-1.8+b[2],b[1],b[0]-.2]]);
                }else if(name==='CellsPortal4'){
                    box('Recessed lintel',[-2,2.7,-.15],[2,3.25,.15],'mortar');
                    for(const sign of [-1,1]){
                        const left=sign<0?-2:1.6,right=left+.4;
                        box('Recessed pier '+sign,[left,0,-.15],[right,2.7,.15],'mortar');
                        for(let row=0;row<4;row++)box('Pier block '+sign+' '+row,[left+.008,row*.675+.008,-.18],[right-.008,(row+1)*.675-.008,.18]);
                        box('Pier foot '+sign,[left,0,-.2],[right,.25,.2]);
                        for(const z of [-.2,.18])box('Hinge plate '+sign+' '+z,[left+.1,.91,z],[right-.1,1.1,z+.02],'bronze');
                    }
                    for(let i=0;i<4;i++)box('Lintel block '+i,[-2+i+.008,2.708,-.18],[-1+i-.008,3.03,.18]);
                    box('Portal crown',[-2,3.03,-.2],[2,3.25,.2]);
                }else if(name.startsWith('CellsFloor')){
                    const depth=name==='CellsFloor4'?4:2;
                    box('Recessed floor joints',[-2,-.25,-depth/2],[2,-.04,depth/2],'mortar');
                    for(let z=-depth/2;z<depth/2;z++)for(let x=-2;x<2;x++)
                        box('Paving '+x+' '+z,[x+(x===-2?0:.008),-.04,z+(z===-depth/2?0:.008)],[x+1-(x===1?0:.008),0,z+1-(z===depth/2-1?0:.008)]);
                }else{
                    box('Gate left frame',[-1.6,0,-.08],[-1.5,2.7,.08],'bronze');
                    box('Gate right frame',[1.5,0,-.08],[1.6,2.7,.08],'bronze');
                    box('Gate lower beam',[-1.5,0,-.08],[1.5,.12,.08],'bronze');
                    box('Gate upper beam',[-1.5,2.54,-.08],[1.5,2.7,.08],'bronze');
                    for(let i=0;i<11;i++){const x=-1.4+i*.28;box('Gate bar '+i,[x-.028,.12,-.035],[x+.028,2.54,.035],'bronze');}
                    box('Gate brace',[-1.5,.93,-.055],[1.5,1.01,.055],'bronze');
                    box('Lock housing',[-.09,.9,-.075],[.09,1.1,.075],'bronze');
                }
                Canvas.updateAll();return true;
            })()`);
            const exportExpression = `(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);const out=Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(name+'.mtl')}});return{project:Codecs.project.compile({absolute_paths:false}),obj:out.obj,mtl:out.mtl,version:Blockbench.version,elements:Outliner.elements.length};})()`;
            const out = await evaluate(client, exportExpression);
            await evaluate(client, `(async()=>{Codecs.project.load(${out.project},{path:${JSON.stringify(source)},no_file:true});for(const t of Texture.all)if(!t.img.complete||!t.img.naturalWidth)await new Promise(r=>t.img.addEventListener('load',r,{once:true}));return true;})()`);
            const round = await evaluate(client, exportExpression), a=out.obj.trim().split(/\s+/),b=round.obj.trim().split(/\s+/);
            if(a.length!==b.length||!a.every((v,i)=>v===b[i]||Number.isFinite(+v)&&Number.isFinite(+b[i])&&Math.abs(+v-+b[i])<1e-5))throw Error('Native roundtrip failed: '+name);
            fs.writeFileSync(source,JSON.stringify(JSON.parse(out.project),null,2)+'\n');
            fs.writeFileSync(path.join(folder,'Exports',name+'.obj'),out.obj+'\n');
            fs.writeFileSync(path.join(folder,'Exports',name+'.mtl'),out.mtl.split('\n').map(line=>line.startsWith('map_Kd ')?'map_Kd ../Textures/CellsPalette.png':line).join('\n')+'\n');
            report.push({name,version:out.version,elements:out.elements,nativeRoundtrip:true});
            console.log(name+' refined and reopened in Blockbench');
        }
        const reportFile=path.join(root,'CellsKitAuthoring.json');
        const previous=fs.existsSync(reportFile)?JSON.parse(fs.readFileSync(reportFile)):[];
        fs.writeFileSync(reportFile,JSON.stringify([...previous.filter(p=>!names.includes(p.name)),...report],null,2));
    }finally{
        if(client)client.close();
        if(app){app.kill();await new Promise(r=>{if(app.exitCode!==null)return r();app.once('exit',r);setTimeout(r,5000);});}
    }
}
main().catch(error=>{console.error(error);process.exitCode=1;});
