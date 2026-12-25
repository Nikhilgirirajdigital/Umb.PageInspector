// ═══════════════════════════════════════════════════════════════════════════════
// Umb.PageInspector — Document Workspace Action Element
// ═══════════════════════════════════════════════════════════════════════════════

class PageInspectorWorkspaceAction extends HTMLElement {
  connectedCallback() {
    this._render();
  }

  _resolveContentKey() {
    const fullUrl = window.location.pathname + window.location.hash;
    const match = fullUrl.match(/([a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12})/i);
    if (match) return match[1];

    if (typeof window.PageInspectorFindKey === 'function') {
      return window.PageInspectorFindKey();
    }
    return null;
  }

  _render() {
    this.innerHTML = `
      <uui-button id="umb-page-inspector-workspace-action-btn" look="secondary" compact label="Page Inspector" style="margin-right: 8px; font-weight: 600; vertical-align: middle; display: inline-flex;">
        <span style="display: inline-flex; align-items: center; gap: 5px; color: #4338ca; font-weight: 600; font-size: 13px;">
          <span style="font-size: 15px;">✨</span>
          <span>Page Inspector</span>
        </span>
      </uui-button>
    `;

    const btn = this.querySelector('uui-button');
    if (btn) {
      btn.addEventListener('click', (e) => {
        e.preventDefault();
        e.stopPropagation();
        const key = this._resolveContentKey();
        if (key && window.PageInspectorOpenModal) {
          window.PageInspectorOpenModal(key);
        }
      });
    }
  }
}

if (!customElements.get('page-inspector-action')) {
  customElements.define('page-inspector-action', PageInspectorWorkspaceAction);
}

export default PageInspectorWorkspaceAction;
