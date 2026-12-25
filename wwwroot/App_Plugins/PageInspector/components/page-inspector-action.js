// Page Inspector button in the document workspace footer, registered through Umbraco's own
// "workspaceAction" extension point. It only opens the read-only panel.
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { UMB_DOCUMENT_WORKSPACE_CONTEXT } from '@umbraco-cms/backoffice/document';

export class PageInspectorWorkspaceActionApi extends UmbControllerBase {
  async execute() {
    const workspace = await this.getContext(UMB_DOCUMENT_WORKSPACE_CONTEXT);
    const key = workspace?.getUnique();
    if (key) window.PageInspectorOpenModal?.(key);
  }
}

export class PageInspectorWorkspaceActionElement extends UmbElementMixin(HTMLElement) {
  // Property fields only exist on the Content view, so the button is hidden on Info and other views.
  #updateVisibility = () => {
    this.style.display = /\/view\/(?!content)/i.test(window.location.pathname) ? 'none' : '';
  };

  connectedCallback() {
    super.connectedCallback();
    if (!this.firstChild) this.#render();
    this.#updateVisibility();
    window.addEventListener('changestate', this.#updateVisibility);
  }

  disconnectedCallback() {
    super.disconnectedCallback();
    window.removeEventListener('changestate', this.#updateVisibility);
  }

  #render() {
    this.innerHTML = `
      <uui-button look="secondary" compact label="Page Inspector" style="font-weight: 600;">
        <span style="display: inline-flex; align-items: center; gap: 5px; color: #4338ca; font-weight: 600; font-size: 13px;">
          <span style="font-size: 15px;">✨</span>
          <span>Page Inspector</span>
        </span>
      </uui-button>
    `;
    this.firstElementChild.addEventListener('click', () => this.api?.execute());
  }
}

if (!customElements.get('page-inspector-action')) {
  customElements.define('page-inspector-action', PageInspectorWorkspaceActionElement);
}

export { PageInspectorWorkspaceActionApi as api, PageInspectorWorkspaceActionElement as element };
