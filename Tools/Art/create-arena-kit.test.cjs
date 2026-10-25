const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const {test} = require('node:test');
const {names} = require('./create-arena-kit.cjs');
const root = process.env.DIVINIUM_ART_TEST_PROJECT || path.resolve(__dirname, '../..');

for(const name of names) test(name+': native convex surfaces face outward and retain textured UVs',()=>{
  const project=JSON.parse(fs.readFileSync(path.join(root,'Assets/Art/Environment/Chapter01/Arena/Sources',name+'.bbmodel'),'utf8'));
  for(const mesh of project.elements.filter(element=>element.type==='mesh')) {
    const values=Object.values(mesh.vertices);
    const center=[0,1,2].map(k=>values.reduce((sum,v)=>sum+v[k],0)/values.length);
    for(const [key,face] of Object.entries(mesh.faces)) {
      const points=face.vertices.map(v=>mesh.vertices[v]);
      const a=points[0],u=points[1].map((v,k)=>v-a[k]),v=points[2].map((v,k)=>v-a[k]);
      const normal=[u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]];
      const length=Math.hypot(...normal);
      assert.ok(length>1e-10,mesh.name+'/'+key+': degenerate face');
      const midpoint=[0,1,2].map(k=>points.reduce((sum,p)=>sum+p[k],0)/points.length);
      const dot=normal.reduce((sum,n,k)=>sum+n/length*(midpoint[k]-center[k]),0);
      assert.ok(dot>=-1e-5,mesh.name+'/'+key+': inverted face disappears with backface culling');
      assert.ok(project.textures[face.texture],mesh.name+': missing texture');
      for(const vertex of face.vertices) {
        const uv=face.uv[vertex];
        assert.ok(uv&&uv.length===2&&uv.every(Number.isFinite),mesh.name+': incomplete UVs');
        assert.ok(uv[0]>=0&&uv[0]<=256&&uv[1]>=0&&uv[1]<=128,mesh.name+': UV outside atlas');
      }
    }
  }
});
