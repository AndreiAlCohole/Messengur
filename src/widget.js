(() => {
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
  // Prefer explicit message bodies. Only guess from label text on unmarked rows.
  const excluded='time,abbr[data-utime],[datetime],[role=status],[role=separator],[role=timer],button,[role=button],[data-testid*="timestamp" i],[data-testid*="receipt" i]';
  const bodySelector='[data-message-text],[data-testid="message-text"],[data-testid="message_text"]';
  const receipt=/^(?:sent|sending|delivered|seen|read|wysłano|wysłane|wysyłanie|dostarczono|dostarczone|wyświetlono|odczytano)(?:\s+(?:by|przez)\s+.+|[ ·,]+(?:at |o )?(?:just now|teraz|przed chwilą|(?:\d+\s*(?:s|m|h|d|min|mins|sec|godz\.?|minutes?|hours?|days?)(?: ago| temu)?)|\d{1,2}:\d{2}(?:\s*[ap]m)?))?[.…]*$/i;
  const stamp=/^(?:(?:today|yesterday|dzisiaj|dziś|wczoraj|mon(?:day)?|tue(?:sday)?|wed(?:nesday)?|thu(?:rsday)?|fri(?:day)?|sat(?:urday)?|sun(?:day)?|pon(?:iedziałek)?|wt(?:orek)?|śr(?:oda)?|czw(?:artek)?|pt|piątek|sob(?:ota)?|niedz(?:iela)?|\d{1,4}[./-]\d{1,2}(?:[./-]\d{1,4})?|\d{1,2} (?:sty|lut|mar|kwi|maj|cze|lip|sie|wrz|paź|lis|gru|jan|feb|apr|may|jun|jul|aug|sep|oct|nov|dec)[a-ząćęłńóśźż]*(?: \d{4})?|(?:jan|feb|mar|apr|may|jun|jul|aug|sep|oct|nov|dec)[a-z]* \d{1,2}(?:, \d{4})?)\.?[ ,·]*)?(?:(?:at |o )?\d{1,2}:\d{2}(?::\d{2})?(?:\s*[ap]m)?)?$/i;
  if(!grid && (grids.length>1 || !title || choices.length>1))
    return fail('Wybierz jedną rozmowę w aplikacji.');
  const outgoing=(row,part)=>{
    const label=row.getAttribute('aria-label')||'';
    if(row.matches('[data-is-own=true],[data-outgoing=true]') ||
       /^(?:you sent|sent by you|you replied|you:|ty:|wysłał(?:eś|aś)|odpowiedział(?:eś|aś))(?:\s|$)/i.test(label) ||
       all(row,'h4,h5,[role=heading]').some(n=>/^(?:you|you sent|ty|wysłałeś|wysłałaś):?$/i.test(n.innerText.trim())))return true;
    if(row.matches('[data-is-own=false],[data-outgoing=false]'))return false;
    const frame=(grid||main).getBoundingClientRect();
    const box=part.getBoundingClientRect();
    const left=box.left-frame.left, right=frame.right-box.right;
    return right>=-2 && right<frame.width*.22 && left>right+frame.width*.12;
  };
  const previews=rows.slice(-40).map(row=>{
    if(row.closest(excluded))return '';
    const bodies=all(row,bodySelector);
    const parts=bodies.length?bodies:all(row,'[dir=auto]').filter(el=>!el.querySelector('[dir=auto]'));
    const text=(parts.length?parts:[row]).filter(el=>!el.closest(excluded)).map(el=>{
      const native=el.innerText.trim();
      if(bodies.length && !el.querySelector(excluded))return native;
      return native.split(/\r?\n/).map(line=>line.trim()).filter(line=>{
        const label=line.replace(/[\u200b-\u200f\u202f]/g,' ').replace(/\s+/g,' ').trim();
        return label && !receipt.test(label) && !stamp.test(label);
      }).join(' ');
    }).join(' ').replace(/\s+/g,' ').trim().slice(0,150);
    return text && {text,mine:outgoing(row,parts[0]||row)};
  }).filter(Boolean).slice(-9);
  return {title:title||'Rozmowa',messages:previews.map(x=>x.text),mine:previews.map(x=>x.mine)};
})
