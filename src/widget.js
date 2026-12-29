(request => {
  const fail = status => ({status});
  if(location.origin!=='https://www.facebook.com' ||
     !/^\/messages\/(?:e2ee\/)?t\/[\w.-]+\/?$/.test(location.pathname))
    return fail('Wybierz rozmowę w aplikacji.');
  const visible = n => !!(n && n.getClientRects().length && !n.closest('[aria-hidden=true],[role=dialog],[role=navigation]'));
  const all = (root,query) => [...root.querySelectorAll(query)].filter(visible);
  const editors=all(document,'[contenteditable=true][role=textbox], [contenteditable=true][data-lexical-editor=true]');
  if(editors.length!==1 || document.querySelector('[role=dialog]'))return fail('Otwórz jeden czat i zamknij dodatkowe okna.');
  const editor=editors[0];
  const main=editor.closest('[role=main],main') || document.body;
  const titleNode=all(main,'h1,h2,h3,[role=heading]').find(n=>n.innerText.trim() && !/^(chats|czaty|messenger|wiadomości|messages)$/i.test(n.innerText.trim()));
  const grid=all(main,'[role=grid],[role=log]').filter(n=>!n.contains(editor)).pop();
  const gridName=grid?.getAttribute('aria-label')?.replace(/^(messages? (in|with)|wiadomości (w|z))\s*/i,'');
  const title=(titleNode?.innerText.trim() || gridName || '').split('\n')[0].slice(0,90);
  const rows=all(grid||main,'[role=row],[data-message-id]').filter(n=>!n.contains(editor) && !n.querySelector('[role=row],[data-message-id]'));
  const messages=rows.slice(-10).map(row=>{
    const parts=all(row,'[dir=auto]').filter(el=>!el.querySelector('[dir=auto]')&&!el.closest('button,[role=button]'));
    return (parts.map(el=>el.innerText).join(' ').trim() || row.innerText || row.getAttribute('aria-label') || '').replace(/\s+/g,' ').trim().slice(0,150);
  }).filter(Boolean).slice(-4);
  if(!title)return fail('Nie rozpoznano nazwy rozmowy. Otwórz czat w aplikacji.');
  const key=location.pathname+'\n'+title;
  if(request.action==='read')return {title,messages,key};
  if(request.key!==key)return fail('Rozmowa się zmieniła. Odśwież widżet.');
  const text=request.text;
  if(!text || text.length>500 || !text.trim())return fail('Wpisz odpowiedź do 500 znaków.');
  const contents=()=>editor.innerText.replace(/\u200B/g,'').trim();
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
    n.getAttribute('aria-disabled')!=='true' && !n.disabled);
  if(buttons.length!==1)return fail('Odpowiedź w szkicu. Wyślij ją w aplikacji.');
  buttons[0].click();
  return {clicked:true};
})
