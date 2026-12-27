const pages=new Map();
let metadataTimer,serial=0;
let host,retry,last='',current,connected=false;
function badge(text,title){
  chrome.action.setBadgeText({text});
  chrome.action.setTitle({title});
}
function publish(){
  const best=[...pages.values()].sort((a,b)=>b.priority-a.priority)[0];
  if(!best)return;
  const {priority,diagnostic,...activity}=best;
  current=diagnostic||activity.details;
  if(!host){
    const p=host=chrome.runtime.connectNative('bz.atlantic.presence');
    p.onMessage.addListener(m=>{
      if(p!==host || !m.ok || m.serial!==serial)return;
      const title=m.info ? current.split(' | ')[0]+' | '+m.info : current;
      const wait=m.retrySeconds;
      const note=wait?'Retrying in '+wait+'s':'';
      badge(wait?'!':'ON',title==='Browsing Movies'?title:[title,m.artwork,note].filter(Boolean).join('\n'));
      if(wait)metadataTimer=setTimeout(()=>{
        if(p===host){last='';publish();}
      },wait*1000+250);
    });
    p.onDisconnect.addListener(()=>{
      const message=chrome.runtime.lastError?.message;
      if(p!==host)return;
      host=null;last='';connected=false;
      badge('!',message||'Check Discord desktop');
      retry=setTimeout(publish,15000);
    });
  }

  const key=JSON.stringify(activity);
  if(last!==key){clearTimeout(metadataTimer);host.postMessage({...activity,serial:++serial});last=key;}
}
chrome.runtime.onConnect.addListener(page=>{
  if(page.name!=='atlantic'||!page.sender.tab||page.sender.tab.incognito)return;
  page.onMessage.addListener(data=>{pages.delete(page);pages.set(page,data);publish();});
  page.onDisconnect.addListener(()=>{
    pages.delete(page);
    if(pages.size)return publish();
    clearTimeout(retry);clearTimeout(metadataTimer);
    const old=host;
    host=null;last='';connected=false;
    if(old){
      old.onMessage.addListener(()=>old.disconnect());
      old.postMessage({clear:true});
      setTimeout(()=>old.disconnect(),1500);
    }
    badge('','Movie Presence');
  });
});



