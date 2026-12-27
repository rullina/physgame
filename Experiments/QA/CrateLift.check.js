(()=>{
 const out=document.createElement("pre");
 out.id="results";
 document.body.append(out);
 let count=0;
 function assert(ok,why){count++; if(!ok)throw new Error(why+' at '+frame)}
 function near(a,b,why){assert(Math.abs(a-b)<1e-8,why+' '+a+' vs '+b)}
 function pass(text){out.textContent+=text+'\n'}
 const value=(id,x,ev='change')=>{$(id).value=x;$(id).dispatchEvent(new Event(ev))};
 const key=code=>document.body.dispatchEvent(new KeyboardEvent("keydown",{code,bubbles:true}));
 try{
 assert(source.length===91&&frame===65&&!playing&&$('time').textContent==='1.30 s','startup');
 assert($('check').textContent.includes('Reversed sign')&&$('fVal').textContent==='−78.10 N'&&$('expected'),'opening evidence');
 assert(document.documentElement.scrollWidth<=innerWidth,'width');
 for(const [i,s] of source.entries()){
    near(s.i,i,'index');near(s.t,.02*i,'time');
    near(s.f-98.1,s.a*10,'force balance');
    if(i<90){
      near((source[i+1].v-s.v)/.02,s.a,'dv/dt');
      near(source[i+1].y-s.y,(s.v+source[i+1].v)*.01,'dy');
    }
 }
 near(source[0].y,.35,'origin');near(source[90].y,1.25,'height');near(source[90].v,0,'stop');
 pass("PASS 91 samples, 90 kinematic intervals, 0.90 m lift, 91 clean force balances");
 for(const type of ['clean','sign','scale']){
    value('fault',type);
    const failed=[];
    for(let i=0;i<91;i++){
       value('scrub',i,'input');
       const row=source[i];
       assert(frame===i&&!playing&&$('time').textContent===row.t.toFixed(2)+' s','scrub');
       const expectedF=row.f*(i===65?{clean:1,sign:-1,scale:.1}[type]:1);
       near(+$('velocity').dataset.span,row.v*110,'velocity');
       near(+$('acceleration').dataset.span,row.a*46,'acceleration');
       near(+$('force').dataset.span,expectedF,'support');
       near(+$('force').querySelector('circle').getAttribute('cy'),376-(row.y-.35)*156,'contact height');
       near(+$('velocity').querySelector('circle').getAttribute('cy'),376-row.y*156,'center height');
       assert($('fVal').textContent===signed(expectedF)+' N','force label');
       if($('check').classList.contains('bad'))failed.push(i);
       if(i===65){
         const e={clean:0,sign:-156.20,scale:-70.29}[type];
         near(film[i].error,e,'residual');
         assert($('check').textContent.includes({clean:'passes',sign:'Reversed sign',scale:'Scale error'}[type]),'fault class');
         pass(type+' 65 '+$('time').textContent+' '+$('fVal').textContent+' '+$('check').textContent.split('Fᵧ')[0]);
       }
    }
    assert(failed.join(',')===(type==='clean'?'':'65'),'flag count');
    pass('PASS '+type+' flags ['+failed+']');
 }
 $('jump').click();key('KeyN');
 assert(model&&frame===65&&!playing&&$('overlay').textContent.includes('0.6 m/s'),'N model');
 for(let i=0;i<91;i++){
   seek(i); const v=source[i].v;
   assert(Boolean($('alineV'))===(v>.15),'cutoff');
   if(v>.15){
      near(+$('alineV').dataset.span,156*.28*v,'ALINE span');
      near(+$('alineV').querySelector('circle').getAttribute('cy'),376-(source[i].y+.9)*156,'ALINE origin');
   }
   assert(!$('force')&&!$('acceleration'),'model excludes inspector arrows');
 }
 pass("PASS 91 ALINE model frames, cutoff, origin and velocity span within trace range");
 key('KeyV');assert(!visible&&!$('overlay').children.length,'hide');
 key('KeyN');assert(!model&&visible,'restore inspector');
 $('next').click();assert(frame===90,'end');
 $('prev').click();assert(frame===89,'previous');
 seek(0);key('ArrowLeft');assert(frame===0,'lower bound');
 key('ArrowRight');assert(frame===1,'right');
 let pending;
 window.requestAnimationFrame=callback=>{pending=callback;return 1};
 window.cancelAnimationFrame=()=>{pending=null};
 for(const rate of [.25,.5,1]){
  seek(0);value('rate',rate);key('Space');
  assert(playing,'play');pending(start+200);
  assert(frame===Math.floor(rate*10),'time mapping');
  let stale=pending;key('Space');stale(start+500);
  assert(!playing&&frame===Math.floor(rate*10)&&$('state').textContent==='Paused','frozen pause');
 }
 $('play').click();pending(start+2000);assert(!playing&&frame===90,'auto-stop');
 $('play').click();assert(playing&&frame===0,'restart');
 value('scrub',65,'input');assert(frame===65&&!playing&&!pending,'scrub pauses');
 $('play').click();$('aline').click();assert(!playing&&frame===65,'compare pauses');
 pass('PASS playback at 0.25x, 0.5x, 1x with controlled clock, pause, bounds, restart, scrub, step, N, V');
 pass('ALL PASS '+count+' assertions');
 }catch(e){pass('FAIL '+e.stack)}
})();
