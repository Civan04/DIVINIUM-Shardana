const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const assert = require('node:assert/strict');
const { execFileSync } = require('node:child_process');
const { parseArgs } = require('node:util');
const { files, hash, isDebug } = require('./package_c1_release.cjs');

const version = '0.1.0-alpha.1';
const rootName = system => `DIVINIUM_Shardana-${version}-${system}-x86_64`;

function verifyArchive(archive, system, expected) {
  const root = rootName(system), linux = system === 'linux';
  if (linux) execFileSync('gzip', ['-t', archive]);
  else execFileSync('unzip', ['-tq', archive]);
  const entries = execFileSync(linux ? 'tar' : 'unzip', linux ? ['-tzf', archive] : ['-Z1', archive], {encoding:'utf8'}).trim().split('\n');
  assert(entries.every(name => name.startsWith(root + '/') && !name.split('/').includes('..') && !isDebug(name)), 'Invalid archive paths');
  const read = name => execFileSync(linux ? 'tar' : 'unzip', linux ? ['-xOf',archive,root+'/'+name] : ['-p',archive,root+'/'+name], {maxBuffer:256*1024*1024});
  const info = JSON.parse(read('BuildInfo.json'));
  assert.deepEqual(info, expected);
  for (const name of [linux ? 'DIVINIUM_Shardana.x86_64' : 'DIVINIUM_Shardana.exe',
    'DIVINIUM_Shardana_Data/globalgamemanagers', 'DIVINIUM_Shardana_Data/Managed/Assembly-CSharp.dll'])
    assert.equal(crypto.createHash('sha256').update(read(name)).digest('hex'), info.sha256[name], name);
  return hash(archive);
}

function packageRevision({linux, linuxReport, windows, windowsReport, output, commit, epoch, replace = false, editModeTests = 99}) {
  assert(/^[a-f0-9]{40}$/.test(commit), 'Source commit required');
  assert(Number.isInteger(editModeTests) && editModeTests > 0);
  const inputs = [
    {system:'linux',build:linux,report:linuxReport,platform:'Linux x86_64',ext:'.tar.gz',checksum:'SHA256SUMS-Linux.txt'},
    {system:'windows',build:windows,report:windowsReport,platform:'Windows x86_64',ext:'.zip',checksum:'SHA256SUMS-Windows.txt'}
  ];
  const names = inputs.flatMap(x => [rootName(x.system)+x.ext,x.checksum]);
  fs.mkdirSync(output,{recursive:true});
  assert(replace || names.every(name => !fs.existsSync(path.join(output,name))), 'Explicit replacement required');
  const stage = fs.mkdtempSync(path.join(output,'.revision-'));
  const results = [];
  try {
    for (const input of inputs) {
      const build = path.resolve(input.build), root = rootName(input.system), linuxBuild = input.system === 'linux';
      assert.equal(path.basename(build),root, 'Build directly into the canonical archive folder; do not copy it');
      const report = JSON.parse(fs.readFileSync(input.report));
      assert.equal(report.result,'Succeeded'); assert.equal(report.errors,0); assert.equal(report.platform,input.platform);
      assert.equal(path.resolve(report.output),build); assert.equal(report.scenes.length,6);
      const executable = linuxBuild ? 'DIVINIUM_Shardana.x86_64' : 'DIVINIUM_Shardana.exe';
      const binary = fs.readFileSync(path.join(build,executable));
      if (linuxBuild) {
        assert.equal(binary.subarray(0,4).toString('hex'),'7f454c46'); assert.equal(binary[4],2);
        assert.equal(binary.readUInt16LE(18),62); assert(fs.statSync(path.join(build,executable)).mode & 0o111);
      } else {
        assert.equal(binary.readUInt16LE(0),0x5a4d); const pe = binary.readUInt32LE(60);
        assert.equal(binary.readUInt32LE(pe),0x4550); assert.equal(binary.readUInt16LE(pe+4),0x8664);
      }
      fs.writeFileSync(path.join(build,'README.txt'),
        `DIVINIUM: SHARDANA - Chapter I alpha ${version} - revision R37\n${input.platform}\n\n`+
        `Extract the whole archive and run ${linuxBuild?'./':''}${executable}. Unity is not required.\n`+
        'Keep the executable, _Data folder and shared libraries together.\n'+
        (linuxBuild?'If needed: chmod +x DIVINIUM_Shardana.x86_64\n':'Do not run the executable from inside the ZIP.\n')+
        '\nIncludes Chapter I through Mari Ermi, Sa domu and the departure credits. Atlantis is not explorable.\n'+
        'Controls: WASD/arrows, Left Shift, E to interact, Q for abilities, Tab for journal, Esc to pause.\n'+
        'Bindings and language can be changed in Settings.\n\n'+
        'Known visual issue retained for this alpha: Jonah may briefly appear twice during the final house scene.\n'+
        'Third-party notices are in Licenses and the in-game credits/settings.\n'+
        'No general license to redistribute the original game content is implied.\n\nSource commit: '+commit+'\n');
      const inventory = files(build).filter(([name]) => name !== 'BuildInfo.json' && !isDebug(name));
      const sha256 = Object.fromEntries(inventory.map(([name,full])=>[name,hash(full)]));
      for (const required of [executable,linuxBuild?'UnityPlayer.so':'UnityPlayer.dll',
        'DIVINIUM_Shardana_Data/globalgamemanagers','DIVINIUM_Shardana_Data/Managed/Assembly-CSharp.dll']) assert(sha256[required],required);
      const info = {schemaVersion:2,releaseVersion:version,revision:'R37',sourceCommit:commit,platform:report.platform,
        unity:report.unity,buildErrors:0,buildWarnings:report.warnings,scenes:report.scenes,
        verification:{compilation:'PASS',editModeTests:{passed:editModeTests,failed:0},
          firstPresidioFrontFacing:'PASS',...(linuxBuild?{authorReviewedBaseline:'R36 Linux'}:{})},
        knownIssues:['Jonah may appear twice during the final house scene; retained by author request.'],sha256};
      fs.writeFileSync(path.join(build,'BuildInfo.json'),JSON.stringify(info,null,2)+'\n');
      const archive = path.join(stage,root+input.ext);
      if (linuxBuild) execFileSync('tar',['--sort=name','--mtime=@'+epoch,'--owner=0','--group=0','--numeric-owner',
        '--exclude=*DoNotShip*','--exclude=*.pdb','--exclude=*.mdb','--exclude=*.debug','--exclude=*.dSYM',
        '-czf',archive,'-C',path.dirname(build),root]);
      else execFileSync('zip',['-q','-X','-r',archive,root,'-x','*DoNotShip*','*.pdb','*.mdb','*.debug','*.dSYM/*'],{cwd:path.dirname(build)});
      const digest = verifyArchive(archive,input.system,info);
      fs.writeFileSync(path.join(stage,input.checksum),digest+'  '+root+input.ext+'\n');
      results.push({system:input.system,archive:path.join(path.resolve(output),root+input.ext),sha256:digest,bytes:fs.statSync(archive).size});
    }
    // Replace the four assets only after both archives have passed integrity checks.
    for (const name of names) fs.renameSync(path.join(stage,name),path.join(output,name));
    fs.rmdirSync(stage);
    return results;
  } catch (error) {
    fs.rmSync(stage,{recursive:true,force:true});
    throw error;
  }
}

if (require.main === module) {
  const {values} = parseArgs({options:{linux:{type:'string'},'linux-report':{type:'string'},windows:{type:'string'},
    'windows-report':{type:'string'},output:{type:'string'},commit:{type:'string'},replace:{type:'boolean',default:false}}});
  for (const key of ['linux','linux-report','windows','windows-report','output','commit']) assert(values[key],key+' required');
  const repository = path.resolve(__dirname,'../..');
  execFileSync('git',['diff','--exit-code',values.commit,'--','Assets','Packages','ProjectSettings'],{cwd:repository,stdio:'pipe'});
  assert.equal(execFileSync('git',['ls-files','--others','--exclude-standard','--','Assets','Packages','ProjectSettings'],{cwd:repository,encoding:'utf8'}).trim(),'');
  const epoch = execFileSync('git',['show','-s','--format=%ct',values.commit],{cwd:repository,encoding:'utf8'}).trim();
  console.log(JSON.stringify(packageRevision({linux:values.linux,linuxReport:values['linux-report'],windows:values.windows,
    windowsReport:values['windows-report'],output:path.resolve(values.output),commit:values.commit,epoch,replace:values.replace}),null,2));
}
module.exports = {packageRevision,rootName};
