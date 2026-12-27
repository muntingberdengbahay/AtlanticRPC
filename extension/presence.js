const clean = value => String(value || '').replace(/\s+/g,' ').trim();
function movie() {
  const browsing = {details:'Browsing Movies',priority:0};
  if (!/^\/watch\/[^/]+/.test(location.pathname)) return browsing;
  const meta = key => document.querySelector('meta[property="'+key+'"],meta[name="'+key+'"]')?.content;
  let data = {};
  for (const script of document.querySelectorAll('script[type="application/ld+json"]')) {
    try {
      const obj = JSON.parse(script.textContent);
      const item = [].concat(obj, obj?.['@graph'] || []).find(i => i?.['@type']==='Movie');
      if (item) { data=item; break; }
    } catch {}
  }
  const videos = [...document.querySelectorAll('video')];
  const playing = v => !v.paused && !v.ended && !v.seeking && v.readyState>=2;
  const v = videos.find(playing) || videos[0];
  const watching = clean(document.title).match(/^Watching\s+(.+?)\s+[—–|-]\s+Atlantic(?:\.bz)?$/i)?.[1];
  const raw = [watching,data.name,document.querySelector('main h1,h1')?.textContent,meta('og:title'),document.title,navigator.mediaSession?.metadata?.title];
  let title,year=clean(data.datePublished || meta('video:release_date') || document.querySelector('[itemprop=datePublished]')?.getAttribute('datetime') || document.querySelector('[itemprop=datePublished]')?.content).match(/^(19|20)\d\d/)?.[0];
  for(const input of raw) {
    let s=watching && input===watching ? watching : clean(input).split(/\s*[|–—:-]\s*Atlantic\b/i)[0].replace(/^Atlantic(?:\.bz)?\s*[|–—:-]\s*/i,'').replace(/^Watch(?:ing)?\s+/i,'').replace(/\s+(?:online|for free|free online).*$/i,'').trim();
    if (!s || /atlantic\.bz|^atlantic\b|^watch$|^loading|^movies$|^watch movies|^movies and tv/i.test(s)) continue;
    const date=s.match(/\s+\(((?:19|20)\d\d)\)/);
    if(date){year ||= date[1];s=s.slice(0,date.index);}
    title=s.slice(0,128).trim(); break;
  }
  if (!title) return {...browsing,diagnostic:'No movie title detected'};
  const active=v && playing(v);
  const result={details:title,priority:active?3:document.visibilityState==='visible'?2:1};
  const id=Number(location.pathname.match(/^\/watch\/(\d+)(?:\/|$)/)?.[1]);
  if(id>0 && id<=2147483647) result.movieId=id;
  const duration=Number(v?.duration || meta('video:duration'));
  const minutes=Number.isFinite(duration)&&duration>0 ? Math.floor(duration/60) : 0;
  const state=[year, minutes ? minutes+' minutes' : '',v?.paused && v.currentTime>0?'Paused':''].filter(Boolean).join(' • ');
  if(state) result.state=state;
  if(active && minutes && v.playbackRate>0 && v.currentTime<duration){
    const now=Date.now()/1000;
    result.start=Math.round(now-v.currentTime/v.playbackRate);
    result.end=Math.round(now+(duration-v.currentTime)/v.playbackRate);
  }
  const poster=[data.image?.url,data.image?.[0]?.url,Array.isArray(data.image)?data.image[0]:data.image,meta('og:image'),v?.poster,meta('twitter:image'),...Array.from(navigator.mediaSession?.metadata?.artwork || [],a=>a.src),...Array.from(document.querySelectorAll('img[alt]')).filter(i=>clean(i.alt).includes(title)).map(i=>i.src)].find(url=>typeof url==='string' && /^https:\/\/image\.tmdb\.org\/t\/p\/(?:original|w\d+)\/[\w-]+\.(jpg|png|webp)$/i.test(url));
  if(poster) result.poster=poster;
  result.diagnostic=[title,state,v ? active?'Playing':'Idle':'No accessible video',poster?'Poster':'No poster'].filter(Boolean).join(' | ');
  return result;
}
let port,previous,enabled=true;
function refresh(){
  if(!enabled || !chrome.runtime?.id) return;
  if(!port){
    const p=port=chrome.runtime.connect({name:'atlantic'});
    p.onDisconnect.addListener(()=>{void chrome.runtime.lastError;if(port===p)port=null;});
    previous=null;
  }
  const next=movie();
  if(previous && Math.abs(previous.start-next.start)<=2 && Math.abs(previous.end-next.end)<=2){
    next.start=previous.start; next.end=previous.end;
  }
  if(JSON.stringify(next)!==JSON.stringify(previous)){port.postMessage(next);previous=next;}
}
window.addEventListener('pagehide',()=>{enabled=false;port?.disconnect();port=null;});
window.addEventListener('pageshow',()=>{enabled=true;refresh();});
setInterval(refresh,2000);
refresh();


