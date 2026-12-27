// Run with Node.js and a trusted local EGE folder. No packages or browser required.
'use strict'
const fs = require('node:fs')
const path = require('node:path')
const vm = require('node:vm')
const assert = require('node:assert/strict')
const root = process.argv[2] || path.join(__dirname,'..','EGE')
assert.match(fs.readFileSync(path.join(root,'33.html'),'utf8'), /As the warm water cools to 0 °C, it releases heat/)
const close = (x, y) => assert.ok(Math.abs(x - y) < 1e-8, x + ' differs from ' + y)

// Run the lesson's calculation blocks, stubbing only browser services and drawing.
function model(id, ranges, api) {
  const src = fs.readFileSync(path.join(root, id + '.html'), 'utf8')
  const blocks = ranges.map(([a,b]) => {
    const i = src.indexOf(a), j = src.indexOf(b, i + a.length)
    assert.ok(i >= 0 && j > i, 'Check source markers in ' + id + ' near ' + a)
    return src.slice(i,j)
  })
  const elements = new Map()
  const noop = () => {}
  const context = {
    document: { getElementById(id) {
      if (!elements.has(id)) elements.set(id, {style:{}, setAttribute:noop, setPointerCapture:noop,
        classList:{toggle:noop}, getBoundingClientRect:()=>({width:720})})
      return elements.get(id)
    }},
    matchMedia:()=>({matches:true}), performance:{now:()=>0},
    cancelAnimationFrame:noop, requestAnimationFrame:noop,
    render:noop, draw:noop, drawParticles:noop, tick:noop, traceTo:noop, status:noop,
    paint:noop, report:noop, record:noop
  }
  return vm.runInNewContext(['"use strict"', ...blocks, api].join('\n'),context,
    {filename:id+'.html', timeout:1000})
}

const heat = model(33, [['const $=id','function paint('],['function ready()', 'function choose(']],
  `(j,x) => {
    index=j
    mode=modes[j]
    slider.value=x
    ready()
    return run
  }`)
const wins = []
for (let j=0; j<=1; j++) {
  for (let x=j?40:5; x<=(j?240:80); x++) {
    const r=heat(j,x)
    const water=(j?351:250)/1000, ice=(j?x:140)/1000, start=j?45:x
    assert.equal(r.win,x===(j?168:44))
    if (r.win) wins.push([x,r.heat])
    assert.ok(r.left>=0 && r.left<=1000*ice && r.final>=0 && r.final<=start)
    close(r.left*r.final,0)
    close(r.heat,4200*water*(start-r.final))
    close(r.heat,(ice-r.left/1000)*(330000+4200*r.final))
  }
}
close(wins[0][1],46200)
close(wins[1][1],58968)
close(heat(0,43).left,35/11)
close(heat(0,45).final,25/39)
console.log('33 PASS 277 settings, unique wins [input, J]', wins)

const fluid = model(31, [['const $=id','function drawFrame('],['function tell(', '$("tank").oninput']],
  `(brine,depth,ballast,count,dive=0,speed=0) => {
    reset(brine)
    const initial=liftAt(d), caps=[-radius,0,radius].map(liftAt)
    if(depth!==null) d=depth
    v=speed
    adjust(ballast)
    if(dive) {
      for(let i=0;i<dive;i++) step()
      adjust(balance())
    }
    for(let i=0;i<count && phase==='live';i++) step()
    paint()
    return {initial,caps,d,p:pressure(d),v,hold,phase,trim:balance(),
      display:[$('depth').textContent,$('pressure').textContent,$('title').textContent].join(' / ')}
  }`)
for (const j of [0,1]) {
  const density=j?1200:1000, trim=j?8:5, depth=j?100/3:40
  const s=fluid(j,depth,trim,359)
  close(s.initial,100)
  for(let k=0;k<3;k++) close(s.caps[k],density*10*15e-3*k/2)
  close(s.p,400)
  close(s.trim,trim)
  assert.equal(s.hold,359)
  assert.equal(s.phase,'live')
  assert.equal(fluid(j,depth,trim,360).phase,'won')
  for(const delta of [-1,1]) {
    const a=fluid(j,depth,trim+delta,1)
    assert.equal(Math.sign(a.v),delta)
    assert.equal(a.hold,0)
  }
  assert.equal(fluid(j,depth,trim,1,0,.4).hold,0)
  for(const pa of [379999,380000,420000,420001]) {
    const a=fluid(j,pa/(density*10),trim,360)
    close(a.p,pa/1000)
    assert.equal(a.phase,pa<380000||pa>420000?'live':'won')
  }
}
console.log('31 PASS both liquids, cap limits, ballast, band, speed and hold')
for(const [j,b,n] of [[0,9,3108],[0,11,2304]]) {
  const a=fluid(j,null,b,1200,n)
  assert.ok(a.p<380 || a.p>420)
  assert.equal(a.hold,0)
  assert.ok(a.display.includes(a.p<380?'<380.0 kPa':'>420.0 kPa'))
  console.log('31 PASS',b,'kg for',n,'steps then trim:',a.p,'kPa ->',a.display)
}

const lever = model(35, [['const $=id','let ticks='],['function setValue(', 'function start('],
  ['function release(', 'window.addEventListener(']],
  `(j,x,pixels=0) => {
    round=j
    cfg=trials[j]
    setValue(x,true)
    if(pixels){
      const el=$('basket')
      el.onpointerdown({button:0,pointerId:1,clientX:300,clientY:0,preventDefault(){}})
      el.onpointermove({pointerId:1,clientX:300-pixels,clientY:0})
      grip=null
    }
    return {value,phase,...loads(value)}
  }`)
for(const j of [0,1]) {
  for(let k=20;k<=(j?220:90);k+=j?10:5) {
    const x=j?k:k/100, a=lever(j,x)
    close(a.value,x)
    const left=(j?40:60)*(j?80:k), right=(j?k:120)*20
    close(a.l*100,left)
    close(a.r*100,right)
    assert.equal(a.phase,left===right?'level':'tilt')
  }
}
console.log('35 PASS 36 settings, balance at 0.40 m and 160 N')
const snaps=[8.49,8.5,8.51].map(px=>lever(0,.35,px).value)
close(snaps[0],.35)
close(snaps[2],.40)
close(snaps[1],.40)
console.log('35 PASS from 0.35 m, left drag 8.49 / 8.50 / 8.51 px ->',snaps,'m')
const ties=[]
for(let cm=20;cm<90;cm+=5) {
  const mid=(cm+2.5)/100
  if(lever(0,mid).value < mid) ties.push(mid)
}
assert.deepEqual(ties,[])
for(let x=25;x<220;x+=10)close(lever(1,x).value,x+5)
console.log('35 PASS all 14 distance and 20 force ties select the higher value')

const gas=model(18,[['const $=id','function svg('],['const x=v=>','const grid='],
  ['function state(', 'function addPoint('],['const num=n=>','function stopReplay(']],
  `let mode,v,t,success,path=[];
  (j,litres,K)=>{mode=j;v=litres;t=K;render();return {success,p:state(v,t).p}}`)
for(const j of [0,1]) {
  for(let dl=8;dl<=60;dl++) for(let K=j?300:60;K<=300;K+=5) {
    const a=gas(j,dl/10,K)
    close(a.p*dl/10,2*K)
    assert.equal(a.success,j?dl===12:dl===10&&K===100)
  }
}
console.log('18 PASS 2650 gas settings, unique wins at 1 L / 100 K and 1.2 L / 300 K')
