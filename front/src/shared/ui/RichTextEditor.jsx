import { useEffect, useRef } from 'react';
import { useTranslation } from 'react-i18next';

const ALLOWED = new Set(['P', 'BR', 'STRONG', 'B', 'EM', 'I', 'UL', 'OL', 'LI']);

export const sanitizeRichHtml = (raw) => {
  if (!raw || typeof document === 'undefined') return '';
  const doc = new DOMParser().parseFromString(`<div>${raw}</div>`, 'text/html');
  const root = doc.body.firstElementChild;
  if (!root) return '';

  const clean = (parent) => {
    [...parent.childNodes].forEach((node) => {
      if (node.nodeType === Node.COMMENT_NODE) {
        node.remove();
        return;
      }
      if (node.nodeType !== Node.ELEMENT_NODE) return;
      if (!ALLOWED.has(node.tagName)) {
        node.replaceWith(...node.childNodes);
        return;
      }
      [...node.attributes].forEach((attr) => node.removeAttribute(attr.name));
      clean(node);
    });
  };

  clean(root);
  return root.innerHTML;
};

export const RichTextEditor = ({ value = '', onChange, placeholder = '', rows = 4 }) => {
  const { t } = useTranslation('ads');
  const ref = useRef(null);

  useEffect(() => {
    if (ref.current && ref.current.innerHTML !== (value || '')) {
      ref.current.innerHTML = value || '';
    }
  }, [value]);

  const exec = (command) => {
    ref.current?.focus();
    document.execCommand(command, false);
    onChange?.(ref.current?.innerHTML ?? '');
  };

  return (
    <div className="overflow-hidden rounded-xl border border-outline-variant/40 bg-surface-container-low">
      <div className="flex items-center gap-1 border-b border-outline-variant/30 p-1.5">
        <button type="button" onClick={() => exec('bold')} className="h-8 w-8 rounded-lg text-label-sm font-bold hover:bg-surface-container" aria-label={t('inquiry.rich.bold')}>B</button>
        <button type="button" onClick={() => exec('italic')} className="h-8 w-8 rounded-lg text-label-sm italic hover:bg-surface-container" aria-label={t('inquiry.rich.italic')}>I</button>
        <button type="button" onClick={() => exec('insertUnorderedList')} className="h-8 rounded-lg px-2 text-label-sm hover:bg-surface-container" aria-label={t('inquiry.rich.list')}>• list</button>
      </div>
      <div
        ref={ref}
        contentEditable
        role="textbox"
        aria-multiline="true"
        data-placeholder={placeholder}
        onInput={(event) => onChange?.(event.currentTarget.innerHTML)}
        className="min-h-[96px] p-3 text-body-sm outline-none empty:before:text-outline empty:before:content-[attr(data-placeholder)]"
        style={{ minHeight: `${rows * 24}px` }}
        suppressContentEditableWarning
      />
    </div>
  );
};

export default RichTextEditor;
