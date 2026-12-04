const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),{execFileSync}=require('node:child_process');
const root=path.resolve(__dirname,'../..'),source=process.argv[2];
if(!source)throw Error('Pass the directory containing the two inspected repository checkouts.');
const packages={
  InteractiveGrass:['Shaders/Grass.shadergraph','Models/Grass.fbx','Textures/T_Grass_BaseColor.png','Textures/T_Terrain_BaseColor.png'],
  StylizedTrees:['Shaders/Leaves.shadergraph','Models/Tree_01_LOD0.fbx','Models/Tree_01_LOD1.fbx','Models/Tree_01_LOD2.fbx','Textures/T_Leaf_01_Mask.png','Textures/T_Trunk_BaseColor.png']
};
function adapt(name,file,bytes){
  if(!((name==='InteractiveGrass'&&file==='Shaders/Grass.shadergraph')||(name==='StylizedTrees'&&file==='Shaders/Leaves.shadergraph')))return bytes;
  // Shader Graph stores one JSON object per blank-line-delimited record.
  const records=bytes.toString('utf8').trim().split(/\r?\n\s*\r?\n/).map(record=>JSON.parse(record));
  if(name==='InteractiveGrass'){
    const property=records.find(record=>record.m_OverrideReferenceName==='_InteractorPosition');
    if(!property)throw Error('Grass graph no longer exposes the expected interactor property.');
    property.m_GeneratePropertyBlock=true;
  }else{
    const target=records.find(record=>record.m_Type==='UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget');
    if(!target)throw Error('Leaves graph no longer has the expected Universal target.');
    target.m_ZTestMode=4;
  }
  return Buffer.from(records.map(record=>JSON.stringify(record,null,4)).join('\n\n')+'\n');
}
for(const [name,files]of Object.entries(packages)){
  const input=path.join(source,name),output=path.join(root,'Assets/ThirdParty',name),hashes={};
  for(const file of [...files.flatMap(f=>[f,f+'.meta']),'../LICENSE']){
    const target=file==='../LICENSE'?'LICENSE.txt':file,origin=file==='../LICENSE'?path.join(input,'LICENSE'):path.join(input,'Assets',file);
    const bytes=fs.readFileSync(origin),installed=adapt(name,file,bytes),destination=path.join(output,target);
    if(fs.existsSync(destination)&&!fs.readFileSync(destination).equals(bytes)&&!fs.readFileSync(destination).equals(installed))throw Error('Preserve edited asset: '+destination);
    fs.mkdirSync(path.dirname(destination),{recursive:true});fs.writeFileSync(destination,installed);
    hashes[target]=crypto.createHash('sha256').update(bytes).digest('hex');
  }
  const report={repository:'https://github.com/mozankatip/'+name,commit:execFileSync('git',['rev-parse','HEAD'],{cwd:input,encoding:'utf8'}).trim(),
    license:name==='InteractiveGrass'?'CC0-1.0':'MIT',copied:hashes,
    adaptations:name==='InteractiveGrass'?['Expose _InteractorPosition as a per-material Shader Graph property for MaterialPropertyBlock interaction.']:['Set Universal target depth test to LEqual (4), not Never (1), so foliage is visible.'],
    excluded:['demo scenes','project settings','package manifests','demo scripts','wind particles']};
  fs.writeFileSync(path.join(output,'Provenance.json'),JSON.stringify(report,null,2));console.log(name,report.commit,Object.keys(hashes).length+' files');
}
