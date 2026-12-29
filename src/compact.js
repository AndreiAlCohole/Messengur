(() => {
  window.__deskChatUndo?.();
  if (!document.head || !/^\/messages(?:\/|$)/.test(location.pathname)) return;
  const dark = OLED_ENABLED;
  const palette = document.createElement('style');
  const bg=dark?'#000000':'#ffffff', fg=dark?'#f2f2f2':'#141619';
  const sub=dark?'#b9bdc6':'#555b65', edge=dark?'#262626':'#e0e3e7';
  const field=dark?'#121212':'#f1f3f6';
  palette.textContent=`
    :root,body,body .__fb-dark-mode,body .__fb-light-mode,body [role=main],body [role=navigation] {
      color-scheme:${dark?'dark':'light'}!important;
      --web-wash:${bg}!important;--wash:${bg}!important;--card-background:${bg}!important;
      --surface-background:${bg}!important;--nav-bar-background:${bg}!important;
      --messenger-card-background:${bg}!important;--messenger-reply-background:${field}!important;
      --messenger-incoming-message-background:${field}!important;--comment-background:${field}!important;
      --primary-text:${fg}!important;--secondary-text:${sub}!important;
      --primary-icon:${fg}!important;--secondary-icon:${sub}!important;
      --divider:${edge}!important;--input-background:${field}!important;
      --secondary-button-background:${field}!important;--placeholder-text:${sub}!important;
      --hover-overlay:${dark?'#ffffff1c':'#0000000c'}!important;
    }
    html,body,body [role=main],body main,body [role=navigation],body [data-dc-frame],body [role=grid],body [role=log] {
      background-color:${bg}!important;color:${fg}!important;scrollbar-color:${sub} ${bg};
    }
    body [contenteditable=true][role=textbox],body input[type=search]{
      color:${fg}!important;caret-color:${fg}!important;background-color:${field}!important
    }
  `;
  document.head.append(palette);
  window.__deskChatUndo=()=>{palette.remove();delete window.__deskChatUndo;};
  if (!COMPACT_ENABLED) return;
  const css = document.createElement('style');
  css.textContent = `
    [role=banner]:not([role=main] *) {display:none!important}
    body {--header-height:0px!important;margin:0!important}
    html[data-dc-fit],html[data-dc-fit] body {overflow:hidden!important;height:100dvh!important}
    [data-dc-column] {margin-block:0!important;padding-block:0!important;
      min-height:0!important;box-sizing:border-box!important;max-height:none!important;
      height:var(--dc-height)!important;}
    [data-dc-scroll] {scrollbar-width:thin!important;overscroll-behavior:contain}
    [role=navigation] [role=row], [role=navigation] a[href*="/messages/"] {border-radius:14px!important}
    [role=main] input[type=search], [role=navigation] input[type=search] {border-radius:24px!important}
    [data-dc-frame] {margin-block:0!important;padding-block:0!important;
      min-height:0!important;height:100dvh!important;max-height:100dvh!important;box-sizing:border-box!important}
    [data-dc-wide] {margin-inline:0!important;padding-inline:0!important;
      max-width:none!important;width:100%!important;border-radius:0!important;box-sizing:border-box!important}
  `;
  document.head.append(css);
  let marked = [], timer, lastEditor;
  function clear() {
    document.documentElement.removeAttribute('data-dc-fit');
    for(const node of marked) {
      if(node.hasAttribute('data-dc-column'))node.style.removeProperty('--dc-height');
      node.removeAttribute('data-dc-column');
      node.removeAttribute('data-dc-scroll');
      node.removeAttribute('data-dc-frame');
      node.removeAttribute('data-dc-wide');
    }
    marked = [];
  }
  function fit() {
    if (!/^\/messages(?:\/|$)/.test(location.pathname)) return window.__deskChatUndo();
    if (document.querySelector('[role=dialog]')) return;
    clear();
    const h = innerHeight, w = document.documentElement.clientWidth;
    const main = [...document.querySelectorAll('[role=main],main')].find(el=>el.offsetHeight>h*.6);
    const editor = [...document.querySelectorAll('[contenteditable=true][role=textbox]')]
      .filter(el=>el.offsetWidth && !el.closest('[role=dialog],[role=navigation]'))
      .sort((a,b)=>b.getBoundingClientRect().top-a.getBoundingClientRect().top)[0];
    lastEditor=editor;
    const changes = [];
    for(let n=main || editor; n && n!==document.body; n=n.parentElement) {
      const r=n.getBoundingClientRect();
      if(r.height<h*.68 || r.height>h*1.35 || r.top < -8 || r.top>Math.min(96,h*.2)) continue;
      if(r.width < Math.min(280,w*.7)) continue;
      const wide = Math.abs(r.left)<42 && Math.abs(w-r.right)<42 && r.width>=w*.83;
      if(!wide && n!==main)continue;
      changes.push([n,wide]);
    }
    for(const [n,wide] of changes) {
      marked.push(n);
      n.setAttribute('data-dc-frame','');
      if(wide)n.setAttribute('data-dc-wide','');
    }
    if(!editor || editor.getBoundingClientRect().bottom<h*.5)return;
    const column=[];
    for(let n=editor.parentElement;n && n!==document.body;n=n.parentElement){
      const r=n.getBoundingClientRect();
      if(r.height<h*.62 || r.top>h*.25 || r.width<Math.min(220,w*.6))continue;
      if(n.matches('[role=grid],[role=log]'))continue;
      if(n.scrollHeight>n.clientHeight+1 && /auto|scroll/.test(getComputedStyle(n).overflowY)){
        n.setAttribute('data-dc-scroll','');marked.push(n);
      }
      if(r.top>=-8 && r.bottom>=h*.72 && r.bottom<=h*1.35)column.push(n);
    }
    // Fit outer wrappers first, preserving space for the conversation header.
    for(const n of column.reverse()){
      const top=Math.max(0,n.getBoundingClientRect().top);
      n.style.setProperty('--dc-height',Math.max(1,h-top)+'px');
      n.setAttribute('data-dc-column','');marked.push(n);
    }
    const box=editor.getBoundingClientRect();
    if(column.length && box.bottom<=h+1 && box.top>=h*.6){
      document.documentElement.setAttribute('data-dc-fit','');
    }
  }
  function refresh(){clearTimeout(timer); timer=setTimeout(fit,130);}
  const observer=new MutationObserver(()=>{
    if(!marked.length || marked.some(n=>!n.isConnected) || (lastEditor && !lastEditor.isConnected) ||
       (!lastEditor && document.querySelector('[contenteditable=true][role=textbox]')))refresh();
  });
  observer.observe(document.documentElement,{childList:true,subtree:true});
  window.addEventListener('resize',refresh);
  window.__deskChatUndo=()=>{
    observer.disconnect();clearTimeout(timer);removeEventListener('resize',refresh);
    clear();css.remove();palette.remove();delete window.__deskChatUndo;
  };
  fit();
})();
