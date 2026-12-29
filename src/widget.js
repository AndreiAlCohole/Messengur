(request => {
  const fail = status => ({status});
  if(location.origin!=='https://www.facebook.com' ||
     !/^\/messages\/(?:e2ee\/)?t\/[\w.-]+\/?$/.test(location.pathname))
    return fail('Wybierz rozmowę w aplikacji. [adres]');
  const shown = n => {
    if(!n || n.closest('[hidden],[inert],[aria-hidden=true]'))return false;
    const r=n.getBoundingClientRect();
    if(r.width<=0 || r.height<=0 || r.right<=0 || r.left>=innerWidth || r.bottom<=0 || r.top>=innerHeight)return false;
    return n.checkVisibility ? n.checkVisibility({checkOpacity:true,checkVisibilityCSS:true}) :
        getComputedStyle(n).visibility==='visible';
  };
  const nav='nav,[role=navigation],[role=search],[role=searchbox],[role=listbox],[role=menu],aside';
  const visible = n => shown(n) && !n.closest(nav);
  const all = (root,query) => [...root.querySelectorAll(query)].filter(visible);
  const mainSelector='main,[role=main]';
  const editable='[contenteditable=true],[contenteditable=""],[contenteditable=plaintext-only],textarea';
  const activeDialogs=all(document,'[role=dialog],[role=alertdialog],dialog[open]');
  const modal=activeDialogs.some(n=>n.matches('[aria-modal=true],dialog[open],[role=alertdialog]') && !n.querySelector(mainSelector));
  const attr = n=>['aria-label','placeholder','aria-placeholder','data-placeholder'].map(a=>n.getAttribute(a)||'').join(' ').trim();
  const candidates=all(document,editable).filter(n=>{
    if(n.disabled || n.readOnly || n.closest('[aria-disabled=true],[aria-readonly=true]') ||
       n.parentElement?.closest(editable) || /search|szukaj|wyszuk|comment|komentarz|filter|filtr/i.test(attr(n)))return false;
    const dialog=n.closest('[role=dialog]');
    if(dialog && !dialog.querySelector(mainSelector))return false;
    return n.matches('[role=textbox],[data-lexical-editor=true],textarea') || /message|wiadomo|napisz/i.test(attr(n));
  });
  const mains=all(document,mainSelector);
  const inMain=candidates.filter(n=>n.closest(mainSelector));
  const pool=inMain.length?inMain:candidates;
  const named=pool.filter(n=>/message|wiadomo|napisz/i.test(attr(n)));
  const choices=named.length?named:pool;
  const editor=choices.length===1 ? choices[0] : null;
  const main=editor?.closest(mainSelector) || (mains.length===1?mains[0]:null) || (!mains.length?document.body:null);
  if(!main)return fail('Nie rozpoznano panelu rozmowy. [panel '+mains.length+']');
  const inside = n=>!n.closest('[role=dialog]') || n.closest('[role=dialog]')?.contains(main);
  const grids=all(main,'[role=grid],[role=log]').filter(n=>inside(n) && (!editor || !n.contains(editor)) && !/^(chats|czaty|rozmowy|contacts|kontakty)/i.test(attr(n)));
  const titleNode=all(main,'h1,h2,h3,[role=heading]').find(n=>inside(n) && !n.closest('[role=row],[role=log],[role=grid]') && n.innerText.trim() && !/^(chats|czaty|messenger|wiadomości|messages|rozmowy)$/i.test(n.innerText.trim()));
  const grid=grids.find(n=>n.matches('[role=log]') || /messages|wiadomości/i.test(attr(n))) || (grids.length===1?grids[0]:null);
  const gridName=grid?.getAttribute('aria-label')?.replace(/^(messages? (in|with)|wiadomości (w|z))\s*/i,'');
  const title=(titleNode?.innerText.trim() || gridName || '').split('\n')[0].slice(0,90);
  const rows=all(grid||main,'[role=row],[data-message-id]').filter(n=>inside(n) && (!editor || !n.contains(editor)) &&
    !n.querySelector('[role=row],[data-message-id],a[href^="/messages/"]'));
  const messages=rows.slice(-10).map(row=>{
    const parts=all(row,'[dir=auto]').filter(el=>!el.querySelector('[dir=auto]')&&!el.closest('button,[role=button]'));
    return (parts.map(el=>el.innerText).join(' ').trim() || row.innerText || row.getAttribute('aria-label') || '').replace(/\s+/g,' ').trim().slice(0,150);
  }).filter(Boolean).slice(-4);
  const diagnostic=' [pola '+choices.length+', okna '+activeDialogs.length+', wiersze '+rows.length+']';
  const reason=modal?'Zamknij okno zasłaniające rozmowę.':
    !editor?(choices.length?'Wykryto kilka pól odpowiedzi.':'Nie znaleziono pola odpowiedzi.'):
    !title?'Nie rozpoznano nazwy rozmowy.':
    !grid && grids.length>1?'Nie rozpoznano listy wiadomości.':'';
  if(reason){
    if(request.action==='read' && grid && messages.length)
      return {title:title||'Podgląd',messages,status:reason+diagnostic};
    return fail(reason+diagnostic);
  }
  const key=location.pathname+'\n'+title;
  if(request.action==='read')return {title,messages,key};
  if(request.key!==key)return fail('Rozmowa się zmieniła. Odśwież widżet.');
  const text=request.text;
  if(!text || text.length>500 || !text.trim())return fail('Wpisz odpowiedź do 500 znaków.');
  const contents=()=>(editor.tagName==='TEXTAREA'?editor.value:editor.innerText).replace(/\u200B/g,'').trim();
  if(request.action==='insert'){
    if(contents() || editor.querySelector('img,video'))return fail('W aplikacji masz już szkic. Dokończ go tam.');
    editor.focus();
    if(!document.execCommand('insertText',false,text) || contents()!==text.trim())
      return fail('Sprawdź szkic w aplikacji. Nie kliknięto Wyślij.');
    return {inserted:true};
  }
  if(request.action!=='send' || contents()!==text.trim())return fail('Sprawdź szkic w aplikacji.');
  const buttons=all(main,'[role=button][aria-label],button[aria-label]').filter(n=>
    /^(send|wyślij)( message| wiadomość)?( \((enter|return)\))?$/i.test(n.getAttribute('aria-label').trim()) &&
    inside(n) && n.getAttribute('aria-disabled')!=='true' && !n.disabled);
  if(buttons.length!==1)return fail('Odpowiedź w szkicu. Wyślij ją w aplikacji.');
  buttons[0].click();
  return {clicked:true};
})
