const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const assert = require('node:assert/strict');
const {test} = require('node:test');
const {packageRevision,rootName} = require('./package_c1_revision.cjs');

function fixture(t) {
  const root = fs.mkdtempSync(path.join(os.tmpdir(),'divinium-revision-package-'));
  t.after(()=>fs.rmSync(root,{recursive:true,force:true}));
  const options = {output:path.join(root,'Release'),commit:'a'.repeat(40),epoch:'0'};
  for (const system of ['linux','windows']) {
    const build = path.join(root,rootName(system)); fs.mkdirSync(build);
    const executable = system==='linux'?'DIVINIUM_Shardana.x86_64':'DIVINIUM_Shardana.exe';
    const header = Buffer.alloc(128);
    if(system==='linux') {Buffer.from('7f454c46','hex').copy(header);header[4]=2;header.writeUInt16LE(62,18);}
    else {header.writeUInt16LE(0x5a4d,0);header.writeUInt32LE(64,60);header.writeUInt32LE(0x4550,64);header.writeUInt16LE(0x8664,68);}
    fs.writeFileSync(path.join(build,executable),header,{mode:0o755});
    for (const name of [system==='linux'?'UnityPlayer.so':'UnityPlayer.dll','DIVINIUM_Shardana_Data/globalgamemanagers',
      'DIVINIUM_Shardana_Data/Managed/Assembly-CSharp.dll','Licenses/test.txt','Project_DoNotShip/private.txt','Code.pdb']) {
      const file = path.join(build,name);fs.mkdirSync(path.dirname(file),{recursive:true});fs.writeFileSync(file,name);
    }
    const report = path.join(root,system+'.json');
    fs.writeFileSync(report,JSON.stringify({result:'Succeeded',errors:0,warnings:4,output:build,
      platform:system==='linux'?'Linux x86_64':'Windows x86_64',unity:'6000.3.8f1',scenes:['menu','cells','arena','veins','home','territory']}));
    options[system]=build;options[system+'Report']=report;
  }
  return options;
}

test('both archives are checked without payload copies or inherited native PASS claims',t=>{
  const options=fixture(t),results=packageRevision(options);
  assert.equal(results.length,2);
  for(const result of results) {
    assert(fs.existsSync(result.archive));assert(result.bytes>0);
    const name=result.system==='linux'?'SHA256SUMS-Linux.txt':'SHA256SUMS-Windows.txt';
    assert.equal(fs.readFileSync(path.join(options.output,name),'utf8'),result.sha256+'  '+path.basename(result.archive)+'\n');
    const info=JSON.parse(fs.readFileSync(path.join(options[result.system],'BuildInfo.json')));
    assert.equal(info.verification.compilation,'PASS');assert.equal(info.verification.standaloneNewGame,undefined);
    assert.equal(info.revision,'R38');assert.equal(info.verification.editModeTests.passed,210);
    assert.equal(info.verification.creatureBattleFacing,'PASS');assert.deepEqual(info.knownIssues,[]);
    assert(!JSON.stringify(info).includes(os.tmpdir()));assert(!Object.keys(info.sha256).some(name=>name.includes('DoNotShip')||name.endsWith('.pdb')));
  }
  assert.throws(()=>packageRevision(options),/Explicit replacement/);
  assert.equal(fs.readdirSync(options.output).length,4);
});

test('failed second package leaves the four existing release assets unchanged',t=>{
  const options=fixture(t),results=packageRevision(options);
  const original=results.map(r=>fs.readFileSync(r.archive));
  fs.writeFileSync(path.join(options.windows,'DIVINIUM_Shardana.exe'),Buffer.alloc(128));
  assert.throws(()=>packageRevision({...options,replace:true}));
  results.forEach((result,index)=>assert.deepEqual(fs.readFileSync(result.archive),original[index]));
  assert.equal(fs.readdirSync(options.output).length,4);
});
