// ═══════════════════════════════════════════════════════════════════════════════
// Umb.PageInspector — Backoffice Entry Point & Universal Modal
// ═══════════════════════════════════════════════════════════════════════════════

import { apiFetch, initApi } from './components/api.js?v=17.0.0';

export const onInit = (host) => initApi(host);

function deepFindElements(predicate, root = document.body) {
  const elements = [];
  const walk = (node) => {
    if (!node) return;
    try {
      if (predicate(node)) elements.push(node);
      if (node.shadowRoot) walk(node.shadowRoot);
      if (node.children) {
        for (let i = 0; i < node.children.length; i++) {
          walk(node.children[i]);
        }
      }
    } catch (_) { }
  };
  walk(root);
  return elements;
}

// ─── Register the Page Inspector Modal Custom Element ────────────────────
if (!customElements.get('page-inspector-panel-v17')) {
  customElements.define('page-inspector-panel-v17', class PageInspectorView extends HTMLElement {
    constructor() {
      super();
      this.attachShadow({ mode: 'open' });
      this._contentKey = null;
      this._data = null;
      this._loading = false;
      this._error = null;
    }

    set contentKey(val) {
      this._contentKey = val;
      if (val) this._analyze();
    }

    get contentKey() {
      return this._contentKey;
    }

    connectedCallback() {
      this._render();
    }

    async _analyze() {
      this._loading = true;
      this._error = null;
      this._data = null;
      this._render();

      try {
        const res = await apiFetch('/analyze', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ contentKey: this._contentKey })
        });

        if (!res.ok) {
          const errData = await res.json().catch(() => null);
          throw new Error(errData?.message || `HTTP ${res.status}`);
        }

        this._data = await res.json();
        this._loading = false;
        this._render();
      } catch (err) {
        this._loading = false;
        this._error = err.message || 'Unable to analyze this page.';
        this._render();
      }
    }

    _render() {
      const sr = this.shadowRoot;
      sr.innerHTML = `
        <style>
          :host {
            display: flex;
            flex-direction: column;
            height: 100%;
            width: 100%;
            font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Oxygen, Ubuntu, sans-serif;
            color: #1e293b;
            box-sizing: border-box;
            overflow: hidden;
          }
          .inspector-container {
            flex: 1;
            height: 100%;
            overflow-y: auto;
            padding: 16px 18px 36px;
            background: #f8fafc;
            box-sizing: border-box;
          }
          .inspector-header {
            display: flex;
            align-items: center;
            justify-content: space-between;
            margin-bottom: 16px;
            padding-bottom: 12px;
            border-bottom: 1px solid #e2e8f0;
          }
          .inspector-header .page-name {
            font-size: 13px;
            color: #4338ca;
            font-weight: 700;
            background: #e0e7ff;
            padding: 4px 12px;
            border-radius: 6px;
            border: 1px solid #c7d2fe;
          }
          .section {
            background: #ffffff;
            border-radius: 12px;
            margin-bottom: 16px;
            box-shadow: 0 1px 3px rgba(0,0,0,0.06);
            border: 1px solid #e2e8f0;
            overflow: hidden;
          }
          .section-header {
            background: #f1f5f9;
            padding: 10px 16px;
            font-weight: 700;
            font-size: 12px;
            letter-spacing: 0.05em;
            text-transform: uppercase;
            color: #475569;
            display: flex;
            align-items: center;
            gap: 8px;
          }
          .section-body {
            padding: 14px 16px;
          }
          .summary-bar {
            display: grid;
            grid-template-columns: repeat(4, 1fr);
            gap: 10px;
            margin-bottom: 20px;
          }
          .summary-card {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 10px;
            padding: 12px;
            text-align: center;
          }
          .summary-badge {
            font-size: 20px;
            font-weight: 800;
            border-radius: 6px;
            padding: 2px 8px;
            display: inline-block;
          }
          .badge-success { color: #16a34a; background: #dcfce7; }
          .badge-warning { color: #d97706; background: #fef3c7; }
          .badge-error { color: #dc2626; background: #fee2e2; }
          .badge-info { color: #2563eb; background: #dbeafe; }
          .summary-label {
            font-size: 11px;
            color: #64748b;
            font-weight: 600;
            text-transform: uppercase;
            margin-top: 4px;
          }

          /* Interactive Row & Jump Styles */
          .interactive-row {
            display: flex;
            align-items: center;
            justify-content: space-between;
            padding: 11px 14px;
            border-bottom: 1px solid #f1f5f9;
            font-size: 13px;
            cursor: pointer;
            transition: all 0.15s ease-in-out;
            gap: 16px;
            border-radius: 6px;
          }
          .interactive-row:last-child { border-bottom: none; }
          .interactive-row:hover {
            background: #f5f3ff;
          }
          .interactive-row:hover .prop-name,
          .interactive-row:hover .item-title {
            color: #4f46e5;
          }

          /* Tab Sections & Group Layout */
          .tab-section-container {
            margin-bottom: 20px;
          }
          .tab-section-container:last-child {
            margin-bottom: 0;
          }
          .tab-section-header {
            display: flex;
            align-items: center;
            gap: 6px;
            font-size: 13px;
            font-weight: 700;
            color: #334155;
            padding: 4px 2px 8px 2px;
            border-bottom: 2px solid #e2e8f0;
            margin-bottom: 10px;
            letter-spacing: 0.02em;
          }
          .tab-section-header .tab-badge {
            font-size: 11px;
            font-weight: 700;
            background: #e0e7ff;
            color: #4338ca;
            padding: 2px 8px;
            border-radius: 6px;
          }

          /* Group & Properties Visual Card Design */
          .group-container {
            margin-bottom: 12px;
            border: 1px solid #e2e8f0;
            border-radius: 10px;
            background: #ffffff;
            overflow: hidden;
            box-shadow: 0 1px 2px rgba(0,0,0,0.03);
          }
          .group-container:last-child { margin-bottom: 0; }
          .group-header {
            background: #f8fafc;
            padding: 8px 12px;
            font-weight: 700;
            font-size: 12px;
            color: #334155;
            display: flex;
            align-items: center;
            gap: 6px;
            border-bottom: 1px solid #e2e8f0;
          }
          .group-tab-badge {
            font-size: 10px;
            font-weight: 600;
            background: #e2e8f0;
            color: #475569;
            padding: 2px 8px;
            border-radius: 12px;
            margin-left: auto;
          }
          .prop-name-box {
            display: flex;
            align-items: center;
            gap: 6px;
            min-width: 190px;
          }
          .prop-name {
            font-weight: 600;
            color: #1e293b;
            transition: color 0.15s;
          }
          .prop-mandatory {
            color: #dc2626;
            font-weight: 800;
            font-size: 14px;
          }
          .prop-alias {
            font-size: 11px;
            color: #94a3b8;
            font-family: ui-monospace, monospace;
          }
          .prop-val-box {
            flex: 1;
            display: flex;
            align-items: center;
            justify-content: flex-end;
            gap: 8px;
            overflow: hidden;
          }
          .val-badge {
            font-size: 12px;
            padding: 4px 10px;
            border-radius: 6px;
            max-width: 340px;
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
            display: inline-flex;
            align-items: center;
            gap: 4px;
          }
          .val-badge.val-multiline {
            display: inline-flex;
            flex-direction: column;
            align-items: flex-end;
            text-align: right;
            line-height: 1.25;
            padding: 4px 8px;
            white-space: normal;
          }
          .val-line-primary {
            font-weight: 600;
            font-size: 12px;
            color: #1e293b;
          }
          .val-line-secondary {
            font-size: 11px;
            color: #64748b;
            font-family: ui-monospace, monospace;
            margin-top: 1px;
          }
          .val-filled {
            background: #f1f5f9;
            color: #1e293b;
            border: 1px solid #cbd5e1;
            font-weight: 500;
          }
          .val-empty {
            background: #fffbeb;
            color: #b45309;
            border: 1px solid #fde68a;
            font-weight: 700;
          }
          .val-error {
            background: #fee2e2;
            color: #b91c1c;
            border: 1px solid #fecaca;
            font-weight: 700;
          }
          .val-success {
            background: #dcfce7;
            color: #15803d;
            border: 1px solid #bbf7d0;
            font-weight: 700;
          }
          .val-toggle-on {
            background: #dcfce7;
            color: #15803d;
            border: 1px solid #bbf7d0;
            font-weight: 700;
          }
          .val-toggle-off {
            background: #f1f5f9;
            color: #64748b;
            border: 1px solid #e2e8f0;
            font-weight: 600;
          }
          .val-blocks {
            background: #ede9fe;
            color: #6d28d9;
            border: 1px solid #ddd6fe;
            font-weight: 700;
          }
          .nested-blocks-container {
            background: #faf5ff;
            border-top: 1px dashed #e9d5ff;
            padding: 8px 14px 8px 32px;
            font-size: 12px;
          }
          .nested-block-item {
            display: flex;
            align-items: center;
            gap: 6px;
            padding: 4px 0;
            color: #581c87;
          }
          .nested-block-count {
            background: #d8b4fe;
            color: #4c1d95;
            font-weight: 700;
            padding: 1px 6px;
            border-radius: 4px;
            font-size: 11px;
          }

          /* Cards list style for Media, Links, Content Status */
          .card-list {
            display: flex;
            flex-direction: column;
            gap: 8px;
          }
          .status-info-card {
            display: flex;
            align-items: center;
            padding: 10px 14px;
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            gap: 12px;
            cursor: default;
          }
          .item-card {
            display: flex;
            align-items: center;
            padding: 10px 14px;
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            gap: 12px;
            cursor: pointer;
            transition: all 0.15s ease-in-out;
          }
          .item-card:hover {
            background: #f5f3ff;
            border-color: #c7d2fe;
          }
          .item-icon {
            font-size: 18px;
            flex-shrink: 0;
          }
          .item-content {
            flex: 1;
            min-width: 0;
          }
          .item-title {
            font-weight: 600;
            color: #1e293b;
            font-size: 13px;
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
          }
          .item-subtitle {
            font-size: 11px;
            color: #64748b;
            margin-top: 2px;
            display: flex;
            align-items: center;
            gap: 6px;
          }
          .tag-pill {
            font-size: 10px;
            padding: 1px 6px;
            border-radius: 4px;
            font-weight: 600;
            text-transform: uppercase;
          }
          .tag-internal { background: #e0e7ff; color: #3730a3; }
          .tag-external { background: #f1f5f9; color: #475569; }
          .tag-media { background: #fef3c7; color: #92400e; }
          .status-indicator-badge {
            font-size: 11px;
            font-weight: 600;
            padding: 3px 8px;
            border-radius: 6px;
            display: inline-flex;
            align-items: center;
            gap: 4px;
            flex-shrink: 0;
          }

          .loading-container {
            text-align: center;
            padding: 40px 20px;
          }
          .loading-spinner {
            width: 36px;
            height: 36px;
            border: 3px solid #e2e8f0;
            border-top-color: #6366f1;
            border-radius: 50%;
            animation: spin 0.8s linear infinite;
            margin: 0 auto 12px;
          }
          @keyframes spin { to { transform: rotate(360deg); } }
          .loading-title {
            font-size: 14px;
            font-weight: 600;
            color: #334155;
            margin-bottom: 6px;
          }
          .loading-steps {
            font-size: 12px;
            color: #94a3b8;
            line-height: 1.6;
          }
          .error-container {
            text-align: center;
            padding: 30px 20px;
            color: #dc2626;
          }
        </style>
        <div class="inspector-container">
          ${this._data ? `
            <div class="inspector-header">
              <span style="font-size: 11px; font-weight: 700; color: #64748b; text-transform: uppercase; letter-spacing: 0.05em;">Current Document</span>
              <span class="page-name">${this._escapeHtml(this._data.page?.name || 'Document')}</span>
            </div>
          ` : ''}
          ${this._renderContent()}
        </div>
      `;

      // Event delegation on ShadowRoot for all interactive items
      sr.onclick = (e) => {
        const path = e.composedPath ? e.composedPath() : [e.target];
        const target = path.find(el => el.classList && (el.classList.contains('interactive-row') || el.classList.contains('item-card')));
        if (target) {
          e.preventDefault();
          e.stopPropagation();
          const alias = target.getAttribute('data-alias') || '';
          const tab = target.getAttribute('data-tab') || '';
          const fallback = target.getAttribute('data-fallback') || target.querySelector('.item-title')?.textContent || target.querySelector('.prop-name')?.textContent || '';
          console.log('[PageInspector] Clicked item:', { alias, tab, fallback });
          if (window.PageInspectorJumpToField) {
            window.PageInspectorJumpToField(alias, tab, fallback);
          }
        }
      };

      // Also attach direct click handlers on all interactive items
      sr.querySelectorAll('.interactive-row, .item-card').forEach(item => {
        item.style.cursor = 'pointer';
        item.addEventListener('click', (e) => {
          e.preventDefault();
          e.stopPropagation();
          const alias = item.getAttribute('data-alias') || '';
          const tab = item.getAttribute('data-tab') || '';
          const fallback = item.getAttribute('data-fallback') || item.querySelector('.item-title')?.textContent || item.querySelector('.prop-name')?.textContent || '';
          console.log('[PageInspector] Direct item click:', { alias, tab, fallback });
          if (window.PageInspectorJumpToField) {
            window.PageInspectorJumpToField(alias, tab, fallback);
          }
        });
      });
    }

    _renderContent() {
      if (this._loading) {
        return `
          <div class="loading-container">
            <div class="loading-spinner"></div>
            <div class="loading-title">Analyzing page content & properties...</div>
            <div class="loading-steps">
              Reading all properties • Status • Validation • SEO • Media • Links
            </div>
          </div>
        `;
      }

      if (this._error) {
        return `
          <div class="error-container">
            <p style="font-size:24px;margin:0 0 8px;">⚠️</p>
            <p><strong>${this._escapeHtml(this._error)}</strong></p>
          </div>
        `;
      }

      if (!this._data) return '';

      const d = this._data;
      return `
        ${this._renderStructureSection(d.structure)}
        ${this._renderContentStatusSection(d.contentStatus)}
        ${this._renderSeoSection(d.seo)}
        ${this._renderMediaSection(d.media)}
        ${this._renderLinkSection(d.links)}
      `;
    }

    _renderStructureSection(structure) {
      if (!structure || !structure.children || structure.children.length === 0) {
        return `
          <div class="section">
            <div class="section-header">📐 PAGE CONTENT & PROPERTIES</div>
            <div class="section-body" style="color: #64748b; font-size: 13px;">
              No properties found on this document.
            </div>
          </div>
        `;
      }

      const renderPropRow = (prop, group, tabName) => {
        const isEmpty = prop.isEmpty;
        const valSummary = prop.valueSummary || (isEmpty ? '(empty)' : 'Set');
        const isBlocks = prop.nodeType === 'BlockList' || prop.nodeType === 'BlockGrid';
        const isBoolean = prop.nodeType === 'Boolean';

        let badgeClass = 'val-filled';
        if (isEmpty) {
          badgeClass = prop.isMandatory ? 'val-error' : 'val-empty';
        } else if (isBoolean) {
          badgeClass = valSummary === 'Toggle ON' ? 'val-toggle-on' : 'val-toggle-off';
        } else if (isBlocks) {
          badgeClass = 'val-blocks';
        }

        let nestedBlocksHtml = '';
        if (prop.children && prop.children.length > 0) {
          nestedBlocksHtml = `
            <div class="nested-blocks-container">
              ${prop.children.map(c => `
                <div class="nested-block-item">
                  <span>🧩</span>
                  <strong>${this._escapeHtml(c.name)}</strong>
                  ${c.count && c.count > 1 ? `<span class="nested-block-count">× ${c.count}</span>` : ''}
                </div>
              `).join('')}
            </div>
          `;
        }

        let valBadgeContent = this._escapeHtml(valSummary);
        let currentBadgeClass = badgeClass;
        if (valSummary.includes('\n')) {
          const parts = valSummary.split('\n');
          valBadgeContent = `
            <span class="val-line-primary">${this._escapeHtml(parts[0])}</span>
            <span class="val-line-secondary">${this._escapeHtml(parts[1])}</span>
          `;
          currentBadgeClass += ' val-multiline';
        }

        const resolvedTab = (prop.tabName || group?.tabName || tabName || '').trim();

        return `
          <div class="interactive-row" data-alias="${this._escapeHtml(prop.propertyAlias || '')}" data-tab="${this._escapeHtml(resolvedTab)}" data-fallback="${this._escapeHtml(prop.name || '')}" onclick="event.preventDefault(); event.stopPropagation(); window.PageInspectorJumpToField('${this._escapeHtml(prop.propertyAlias || '')}', '${this._escapeHtml(resolvedTab)}', '${this._escapeHtml(prop.name || '')}')" style="cursor: pointer;" title="Click to jump to ${this._escapeHtml(prop.name)} in the editor">
            <div class="prop-name-box">
              <span class="prop-name">${this._escapeHtml(prop.name)}</span>
              ${prop.isMandatory ? '<span class="prop-mandatory" title="Required field">*</span>' : ''}
              <span class="prop-alias">(${this._escapeHtml(prop.propertyAlias || '')})</span>
            </div>
            <div class="prop-val-box">
              <span class="val-badge ${currentBadgeClass}">${valBadgeContent}</span>
            </div>
          </div>
          ${nestedBlocksHtml}
        `;
      };

      // 1. Group structure items by Tab
      const tabMap = new Map();

      for (const group of structure.children) {
        let tabName = (group.tabName || '').trim();
        const isRoot = !tabName || tabName.toLowerCase() === 'generic' || tabName.toLowerCase() === 'general';
        const displayTab = isRoot ? 'Generic' : tabName;

        if (!tabMap.has(displayTab)) {
          tabMap.set(displayTab, {
            name: displayTab,
            isRoot: isRoot,
            directProps: [],
            groups: []
          });
        }

        const entry = tabMap.get(displayTab);
        // If group is general or matches tab name (meaning root ungrouped properties on this tab)
        const isDirect = group.name.toLowerCase() === 'general' || group.name.toLowerCase() === displayTab.toLowerCase();
        if (isDirect) {
          entry.directProps.push(...(group.children || []));
        } else {
          entry.groups.push(group);
        }
      }

      // Ensure Generic is always first
      const sortedTabs = Array.from(tabMap.values()).sort((a, b) => {
        if (a.isRoot && !b.isRoot) return -1;
        if (!a.isRoot && b.isRoot) return 1;
        return 0;
      });

      let tabsHtml = '';
      for (const tab of sortedTabs) {
        let tabContentHtml = '';

        // Direct properties under this Tab
        if (tab.directProps.length > 0) {
          tabContentHtml += `
            <div class="group-container">
              ${tab.directProps.map(p => renderPropRow(p, null, tab.name)).join('')}
            </div>
          `;
        }

        // Sub-groups under this Tab
        for (const grp of tab.groups) {
          tabContentHtml += `
            <div class="group-container">
              <div class="group-header">
                <span>📁</span>
                <span>${this._escapeHtml(grp.name)}</span>
              </div>
              ${(grp.children || []).map(p => renderPropRow(p, grp, tab.name)).join('')}
            </div>
          `;
        }

        tabsHtml += `
          <div class="tab-section-container">
            <div class="tab-section-header">
              <span>🗂️</span>
              <span>${this._escapeHtml(tab.name)}</span>
              <span class="tab-badge">Tab</span>
            </div>
            ${tabContentHtml}
          </div>
        `;
      }

      return `
        <div class="section">
          <div class="section-header">
            <span>📐 PAGE CONTENT & PROPERTIES</span>
            <span style="font-size: 11px; font-weight: normal; margin-left: auto; text-transform: none; color: #64748b;">(Click any field to jump directly to it)</span>
          </div>
          <div class="section-body">
            ${tabsHtml}
          </div>
        </div>
      `;
    }

    _renderContentStatusSection(contentStatus) {
      if (!contentStatus) return '';

      const isPublished = this._data?.page?.published ?? true;
      const issues = contentStatus.issues || [];
      const optionalEmpty = issues.filter(i => i.code === 'OPTIONAL_PROPERTY_EMPTY');

      return `
        <div class="section">
          <div class="section-header">
            <span>📋 CONTENT STATUS</span>
            <span style="font-size: 11px; font-weight: normal; margin-left: auto; text-transform: none; color: #64748b;">(Click issue to jump to field)</span>
          </div>
          <div class="section-body">
            <div class="card-list">
              <!-- Published State Card (Static Summary) -->
              <div class="status-info-card">
                <div class="item-icon">${isPublished ? '✓' : '⚠️'}</div>
                <div class="item-content">
                  <div class="item-title">${isPublished ? 'Page is Published' : 'Page is Unpublished / Draft'}</div>
                  <div class="item-subtitle">${isPublished ? 'Visible on live website' : 'Not yet published to live site'}</div>
                </div>
                <div class="status-indicator-badge ${isPublished ? 'val-success' : 'val-empty'}">
                  ${isPublished ? 'Published' : 'Draft'}
                </div>
              </div>

              <!-- Empty Optional Fields List -->
              ${optionalEmpty.length > 0 ? `
                <div style="margin-top: 6px; padding-top: 8px; border-top: 1px dashed #e2e8f0;">
                  <div style="font-size: 11px; font-weight: 700; color: #64748b; margin-bottom: 6px; text-transform: uppercase;">
                    Empty Optional Fields (${optionalEmpty.length}):
                  </div>
                  <div class="card-list">
                    ${optionalEmpty.map(opt => `
                      <div class="item-card" data-alias="${this._escapeHtml(opt.propertyAlias || '')}" data-tab="${this._escapeHtml(opt.tabName || '')}" data-fallback="${this._escapeHtml(opt.propertyName || '')}" onclick="event.preventDefault(); event.stopPropagation(); window.PageInspectorJumpToField('${this._escapeHtml(opt.propertyAlias || '')}', '${this._escapeHtml(opt.tabName || '')}', '${this._escapeHtml(opt.propertyName || '')}')" style="cursor: pointer;" title="Click to fill ${this._escapeHtml(opt.propertyName || 'field')}">
                        <div class="item-icon" style="color: #d97706; font-size: 14px;">○</div>
                        <div class="item-content">
                          <div class="item-title">${this._escapeHtml(opt.propertyName || opt.message)}</div>
                          <div class="item-subtitle">
                            <code>${this._escapeHtml(opt.propertyAlias || '')}</code>
                            ${opt.tabName ? `<span>• Tab: ${this._escapeHtml(opt.tabName)}</span>` : ''}
                          </div>
                        </div>
                        <div class="status-indicator-badge val-empty">Empty Optional</div>
                      </div>
                    `).join('')}
                  </div>
                </div>
              ` : ''}
            </div>
          </div>
        </div>
      `;
    }

    _renderSeoSection(seo) {
      if (!seo) return '';
      const issues = seo.issues || [];

      // Check if there is an informative composition-level message
      const notUsedIssue = issues.find(i => i.code === 'SEO_COMPOSITION_NOT_USED');
      const notConfiguredIssue = issues.find(i => i.code === 'SEO_COMPOSITION_NOT_CONFIGURED');
      const regularIssues = issues.filter(i => i.code !== 'SEO_COMPOSITION_NOT_USED' && i.code !== 'SEO_COMPOSITION_NOT_CONFIGURED');

      if (notConfiguredIssue) {
        return `
          <div class="section">
            <div class="section-header">🔍 SEO METADATA</div>
            <div class="section-body">
              <div style="background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 14px; font-size: 13px; color: #475569; line-height: 1.5;">
                <div style="font-weight: 700; color: #0f172a; margin-bottom: 4px; display: flex; align-items: center; gap: 6px;">
                  <span>ℹ️</span> <span>No SEO Composition Selected</span>
                </div>
                <div>Select your central SEO Composition in <strong>Settings &gt; Third Party &gt; Page Inspector Configuration</strong> to enable SEO inspection.</div>
              </div>
            </div>
          </div>
        `;
      }

      if (notUsedIssue) {
        return `
          <div class="section">
            <div class="section-header">🔍 SEO METADATA</div>
            <div class="section-body">
              <div style="background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 14px; font-size: 13px; color: #475569; line-height: 1.5;">
                <div style="font-weight: 700; color: #0f172a; margin-bottom: 4px; display: flex; align-items: center; gap: 6px;">
                  <span>ℹ️</span> <span>SEO Composition Not Included</span>
                </div>
                <div>${this._escapeHtml(notUsedIssue.message || '')}</div>
                <div style="margin-top: 6px; font-size: 12px; color: #64748b;">
                  To inspect SEO on this page, add the configured Composition to this Document Type in <em>Settings &gt; Document Types</em>.
                </div>
              </div>
            </div>
          </div>
        `;
      }

      if (regularIssues.length === 0) {
        return `
          <div class="section">
            <div class="section-header">🔍 SEO METADATA</div>
            <div class="section-body">
              <div style="background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 14px; font-size: 13px; color: #475569; line-height: 1.5;">
                <div style="font-weight: 700; color: #0f172a; margin-bottom: 4px; display: flex; align-items: center; gap: 6px;">
                  <span>ℹ️</span> <span>No SEO Properties Mapped</span>
                </div>
                <div>The SEO Composition is selected, but all property mappings are currently set to <em>(Not Mapped / Optional)</em>.</div>
                <div style="margin-top: 6px; font-size: 12px; color: #64748b;">
                  Map your SEO properties in <strong>Settings &gt; Third Party &gt; Page Inspector Configuration</strong> to inspect them here.
                </div>
              </div>
            </div>
          </div>
        `;
      }

      return `
        <div class="section">
          <div class="section-header">
            <span>🔍 SEO METADATA</span>
            <span style="font-size: 11px; font-weight: normal; margin-left: auto; text-transform: none; color: #64748b;">(Click to edit SEO fields)</span>
          </div>
          <div class="section-body">
            <div class="card-list">
              ${regularIssues.map(i => {
        const isPass = i.severity === 0 || i.severity === 'Success' || i.severity === '0';
        return `
                  <div class="item-card" data-alias="${this._escapeHtml(i.propertyAlias || '')}" data-tab="${this._escapeHtml(i.tabName || 'SEO')}" data-fallback="${this._escapeHtml(i.propertyName || '')}" onclick="event.preventDefault(); event.stopPropagation(); window.PageInspectorJumpToField('${this._escapeHtml(i.propertyAlias || '')}', '${this._escapeHtml(i.tabName || 'SEO')}', '${this._escapeHtml(i.propertyName || '')}')" style="cursor: pointer;" title="Click to edit ${this._escapeHtml(i.propertyName || 'SEO field')}">
                    <div class="item-icon" style="color: ${isPass ? '#16a34a' : '#d97706'};">${isPass ? '✓' : '⚠️'}</div>
                    <div class="item-content">
                      <div class="item-title">${this._escapeHtml(i.propertyName || i.message)}</div>
                      <div class="item-subtitle">
                        <code>${this._escapeHtml(i.propertyAlias || '')}</code>
                        ${i.tabName ? `<span>• Tab: ${this._escapeHtml(i.tabName)}</span>` : ''}
                      </div>
                    </div>
                    <div class="status-indicator-badge ${isPass ? 'val-success' : 'val-empty'}">
                      ${isPass ? 'Configured' : 'Missing'}
                    </div>
                  </div>
                `;
      }).join('')}
            </div>
          </div>
        </div>
      `;
    }

    _renderMediaSection(media) {
      if (!media) return '';
      const items = media.mediaItems || [];
      const trashedCount = media.trashedImages || items.filter(i => i.isTrashed).length;
      const missingCount = media.missingImages || items.filter(i => i.isMissing).length;

      return `
        <div class="section">
          <div class="section-header">
            <span>🖼️ MEDIA & IMAGES (${media.totalImages || items.length})</span>
            <span style="font-size: 11px; font-weight: normal; margin-left: auto; text-transform: none; color: #64748b;">(Click image to jump to media field)</span>
          </div>
          <div class="section-body">
            ${items.length === 0 ? `
              <div style="color: #64748b; font-size: 13px;">No media references found on this page.</div>
            ` : `
              <div class="card-list">
                ${items.map(m => {
        const isTrashed = m.isTrashed || m.status === 'Trashed';
        const isMissing = m.isMissing || m.status === 'Missing';
        const isNoFile = m.status === 'NoFile';
        const ext = (m.extension || '').replace('.', '').toUpperCase();

        let statusBadge = '<div class="status-indicator-badge val-success">✓ Available</div>';
        let icon = '🖼️';

        if (isTrashed) {
          statusBadge = '<div class="status-indicator-badge val-error">⛔ In Recycle Bin</div>';
          icon = '🗑️';
        } else if (isMissing) {
          statusBadge = '<div class="status-indicator-badge val-error">❌ Missing / Deleted</div>';
          icon = '❌';
        } else if (isNoFile) {
          statusBadge = '<div class="status-indicator-badge val-empty">⚠️ No File Uploaded</div>';
          icon = '📁';
        }

        let metaParts = [];
        if (ext) metaParts.push(`<span class="tag-pill tag-media">${this._escapeHtml(ext)}</span>`);
        if (m.width && m.height) metaParts.push(`<span>${m.width}×${m.height}</span>`);
        if (m.fileSizeBytes) metaParts.push(`<span>${this._formatBytes(m.fileSizeBytes)}</span>`);
        metaParts.push(`<span>In: <strong>${this._escapeHtml(m.foundInProperty || 'Media')}</strong></span>`);
        if (m.tabName) metaParts.push(`<span>• Tab: ${this._escapeHtml(m.tabName)}</span>`);

        return `
                    <div class="item-card" data-alias="${this._escapeHtml(m.propertyAlias || '')}" data-tab="${this._escapeHtml(m.tabName || '')}" data-fallback="${this._escapeHtml(m.foundInProperty || m.name || '')}" title="Click to jump to ${this._escapeHtml(m.name)} in editor">
                      <div class="item-icon">${icon}</div>
                      <div class="item-content">
                        <div class="item-title">${this._escapeHtml(m.name)}</div>
                        <div class="item-subtitle">
                          ${metaParts.join(' ')}
                        </div>
                      </div>
                      ${statusBadge}
                    </div>
                  `;
      }).join('')}
              </div>
            `}
          </div>
        </div>
      `;
    }

    _formatBytes(bytes) {
      if (!bytes || bytes <= 0) return '';
      const sizes = ['B', 'KB', 'MB', 'GB'];
      const i = Math.floor(Math.log(bytes) / Math.log(1024));
      return `${(bytes / Math.pow(1024, i)).toFixed(1)} ${sizes[i]}`;
    }

    _renderLinkSection(links) {
      if (!links) return '';
      const items = links.linkItems || [];
      const invalidCount = links.invalidLinks || 0;

      return `
        <div class="section">
          <div class="section-header">
            <span>🔗 LINKS & NAVIGATION (${links.totalLinks || items.length})</span>
            <span style="font-size: 11px; font-weight: normal; margin-left: auto; text-transform: none; color: #64748b;">(Click link to jump to picker field)</span>
          </div>
          <div class="section-body">
            ${items.length === 0 ? `
              <div style="color: #64748b; font-size: 13px;">No links found on this page.</div>
            ` : `
              <div class="card-list">
                ${items.map(l => {
        const isValid = l.isValid;
        const isInternal = (l.linkType || '').toLowerCase() === 'internal';
        return `
                    <div class="item-card" data-alias="${this._escapeHtml(l.propertyAlias || '')}" data-tab="${this._escapeHtml(l.tabName || '')}" data-fallback="${this._escapeHtml(l.foundInProperty || l.name || '')}" title="Click to jump to link property in editor">
                      <div class="item-icon">🔗</div>
                      <div class="item-content">
                        <div class="item-title">${this._escapeHtml(l.name || l.url || 'Link')}</div>
                        <div class="item-subtitle">
                          <span class="tag-pill ${isInternal ? 'tag-internal' : 'tag-external'}">${this._escapeHtml(l.linkType || 'Link')}</span>
                          ${l.url ? `<span>Target: <code>${this._escapeHtml(l.url)}</code></span>` : ''}
                          <span>• In: <strong>${this._escapeHtml(l.foundInProperty || 'Content')}</strong></span>
                        </div>
                      </div>
                      <div class="status-indicator-badge ${isValid ? 'val-success' : 'val-error'}">
                        ${isValid ? '✓ Valid Target' : '⚠️ Broken / Empty'}
                      </div>
                    </div>
                  `;
      }).join('')}
              </div>
            `}
          </div>
        </div>
      `;
    }

    _escapeHtml(str) {
      if (!str) return '';
      return str.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
    }
  });
}

// ─── Workspace Bounds & Layout Adjustment Helpers ─────────────────────────
function getWorkspaceBounds() {
  const bottomInset = 6; // Lift slightly up above the bottom line
  let top = 175; // Base below Generic / SEO / Check property tab bar
  let bottom = 48; // Base above Save & Publish footer bar

  try {
    // 1. Locate the property tabs bar (Generic, SEO, Check) or the inner editor scroll container
    const propertyTabBars = deepFindElements(el => {
      if (el.closest && el.closest('#page-inspector-drawer')) return false;
      const tag = el.tagName?.toLowerCase();
      if (tag === 'uui-tab-bar') {
        const host = (el.getRootNode()?.host?.tagName || '').toLowerCase();
        if (host.includes('content') || host.includes('view') || host.includes('entity')) {
          return true;
        }
        const hasContentTab = el.querySelector?.('uui-tab[data-mark^="content-tab:"]') || el.shadowRoot?.querySelector?.('uui-tab[data-mark^="content-tab:"]');
        if (hasContentTab) return true;
      }
      return false;
    });

    if (propertyTabBars.length > 0) {
      const rect = propertyTabBars[0].getBoundingClientRect();
      if (rect.bottom >= 140) {
        top = Math.round(rect.bottom);
      }
    } else {
      // Secondary detection: find the inner active editor scroll container
      const scrollContainers = deepFindElements(el => {
        if (el.tagName?.toLowerCase() !== 'uui-scroll-container') return false;
        if (el.closest && el.closest('#page-inspector-drawer')) return false;
        if (el.id === 'scroll-container') return false; // Exclude left sidebar
        return true;
      });

      const activeScrolls = scrollContainers
        .map(el => el.getBoundingClientRect())
        .filter(r => r.top >= 140 && r.height > 100);

      if (activeScrolls.length > 0) {
        top = Math.round(activeScrolls[0].top);
      }
    }

    // 2. Locate workspace footer (where Save and publish, Save and preview sit)
    const footers = deepFindElements(el => {
      const tag = el.tagName?.toLowerCase();
      return tag === 'umb-footer-layout' || tag === 'umb-workspace-footer' || el.getAttribute?.('slot') === 'footer' || el.classList?.contains('workspace-footer');
    });

    if (footers.length > 0) {
      const rect = footers[0].getBoundingClientRect();
      if (rect.top > 0 && rect.top < window.innerHeight) {
        bottom = Math.round(window.innerHeight - rect.top);
      }
    }
  } catch (e) {
    console.warn('[PageInspector] Error computing workspace bounds', e);
  }

  return { top, bottom: bottom + bottomInset };
}

// ─── Universal Right-Side Slide-in Panel ──────────────────────────────────
let activeDrawer = null;
let resizeHandler = null;

function getPanelWidth() {
  const vw = window.innerWidth;
  if (vw >= 1440) return 500;
  if (vw >= 1280) return 460;
  if (vw >= 1024) return 400;
  return Math.min(360, vw - 80);
}

function getPanelContentMargin() {
  const vw = window.innerWidth;
  if (vw >= 1440) return 244;
  if (vw >= 1280) return 204;
  if (vw >= 1024) return 160;
  return 100;
}

// Compress uui-scroll-container#main so editor content wraps beside the panel
function adjustWorkspaceContent(isOpen) {
  try {
    const marginAmount = getPanelContentMargin();

    // Find the single main editor scroll container (uui-scroll-container with id="main")
    let targetContainers = deepFindElements(el => {
      if (el.tagName?.toLowerCase() !== 'uui-scroll-container') return false;
      if (el.closest && el.closest('#page-inspector-drawer')) return false;
      if (el.id === 'scroll-container') return false; // Exclude sidebar navigation
      return el.id === 'main';
    });

    // Fallback if id='main' is not used: take only the first workspace view container
    if (targetContainers.length === 0) {
      const views = deepFindElements(el => el.tagName?.toLowerCase() === 'umb-workspace-view');
      if (views.length > 0) targetContainers = [views[0]];
    }

    targetContainers.forEach(container => {
      container.style.setProperty('transition', 'margin-right 0.25s cubic-bezier(0.16, 1, 0.3, 1)', 'important');
      if (!isOpen) {
        // Restore original margin
        const original = container.getAttribute('data-original-margin');
        if (original !== null) {
          container.style.setProperty('margin-right', original, 'important');
          container.removeAttribute('data-original-margin');
        } else {
          container.style.removeProperty('margin-right');
        }
      } else {
        // Save original margin before modifying
        if (!container.hasAttribute('data-original-margin')) {
          const current = parseInt(getComputedStyle(container).marginRight, 10) || 0;
          container.setAttribute('data-original-margin', `${current}px`);
        }
        const original = parseInt(container.getAttribute('data-original-margin'), 10) || 0;
        container.style.setProperty('margin-right', `${original + marginAmount}px`, 'important');
      }
    });
  } catch (e) {
    console.warn('[PageInspector] Error adjusting content area', e);
  }
}

window.PageInspectorCloseModal = function () {
  if (activeDrawer) {
    adjustWorkspaceContent(false);
    activeDrawer.remove();
    activeDrawer = null;
    if (resizeHandler) {
      window.removeEventListener('resize', resizeHandler);
      resizeHandler = null;
    }
  }
};

window.PageInspectorOpenModal = function (contentKey) {
  if (activeDrawer) {
    const isSameKey = activeDrawer.getAttribute('data-content-key') === contentKey;
    window.PageInspectorCloseModal();
    if (isSameKey) return;
  }

  const bounds = getWorkspaceBounds();
  const panelWidth = getPanelWidth();

  const drawer = document.createElement('div');
  drawer.id = 'page-inspector-drawer';
  drawer.setAttribute('data-content-key', contentKey);
  drawer.style.cssText = `
    position: fixed;
    top: ${bounds.top}px;
    bottom: ${bounds.bottom}px;
    right: 0;
    width: ${panelWidth}px;
    max-width: calc(100vw - 80px);
    height: calc(100vh - ${bounds.top + bounds.bottom}px);
    background: #ffffff;
    z-index: 9999;
    display: flex;
    flex-direction: column;
    box-shadow: -4px 0 24px rgba(15, 23, 42, 0.12);
    border-left: 1px solid #e2e8f0;
    border-top: 1px solid #e2e8f0;
    border-bottom: 1px solid #e2e8f0;
    border-radius: 12px 0 0 12px;
    animation: inspectorSlideIn 0.22s cubic-bezier(0.16, 1, 0.3, 1);
    box-sizing: border-box;
    overflow: hidden;
  `;

  if (!document.getElementById('page-inspector-drawer-styles')) {
    const styleEl = document.createElement('style');
    styleEl.id = 'page-inspector-drawer-styles';
    styleEl.textContent = `
      @keyframes inspectorSlideIn {
        from { transform: translateX(100%); }
        to { transform: translateX(0); }
      }
    `;
    document.head.appendChild(styleEl);
  }

  // Top Header Bar
  const topBar = document.createElement('div');
  topBar.style.cssText = `
    display: flex;
    align-items: center;
    justify-content: space-between;
    padding: 8px 12px;
    background: #ffffff;
    border-bottom: 1px solid #e2e8f0;
    flex-shrink: 0;
    z-index: 10;
  `;

  topBar.innerHTML = `
    <div style="display: flex; align-items: center; gap: 6px; font-weight: 700; font-size: 13px; color: #1e293b;">
      <span style="font-size: 14px;">✨</span>
      <span>Page Inspector</span>
    </div>
  `;

  const closeBtn = document.createElement('button');
  closeBtn.innerHTML = '✕';
  closeBtn.title = 'Close Page Inspector';
  closeBtn.style.cssText = `
    background: #f1f5f9;
    border: none;
    font-size: 12px;
    font-weight: 700;
    cursor: pointer;
    color: #64748b;
    width: 24px;
    height: 24px;
    border-radius: 50%;
    display: flex;
    align-items: center;
    justify-content: center;
    transition: all 0.15s;
  `;
  closeBtn.addEventListener('mouseenter', () => { closeBtn.style.background = '#e2e8f0'; closeBtn.style.color = '#0f172a'; });
  closeBtn.addEventListener('mouseleave', () => { closeBtn.style.background = '#f1f5f9'; closeBtn.style.color = '#64748b'; });
  closeBtn.addEventListener('click', () => {
    window.PageInspectorCloseModal();
  });

  topBar.appendChild(closeBtn);

  const inspector = document.createElement('page-inspector-panel-v17');
  inspector.contentKey = contentKey;
  inspector.style.cssText = `
    flex: 1;
    height: 100%;
    overflow-y: auto;
    overflow-x: hidden;
    display: flex;
    flex-direction: column;
  `;

  drawer.appendChild(topBar);
  drawer.appendChild(inspector);
  document.body.appendChild(drawer);
  activeDrawer = drawer;

  // Compress the content area to make room for the panel
  adjustWorkspaceContent(true);

  resizeHandler = () => {
    if (!activeDrawer) return;
    const newBounds = getWorkspaceBounds();
    const newWidth = getPanelWidth();
    activeDrawer.style.top = `${newBounds.top}px`;
    activeDrawer.style.bottom = `${newBounds.bottom}px`;
    activeDrawer.style.height = `calc(100vh - ${newBounds.top + newBounds.bottom}px)`;
    activeDrawer.style.width = `${newWidth}px`;
    adjustWorkspaceContent(true);
  };
  window.addEventListener('resize', resizeHandler);
};

// ─── Jump To Field Helper with Clean Light Blue Background ─────────────
window.PageInspectorJumpToField = async function (propertyAlias, tabName, fallbackLabel) {
  const aliasToFind = (propertyAlias || '').trim().toLowerCase();
  const labelToFind = (fallbackLabel || '').trim().toLowerCase();
  const targetTab = (tabName || '').trim().toLowerCase();
  if (!aliasToFind && !labelToFind) return;

  const cleanAlias = aliasToFind.replace(/[^a-z0-9]/g, '');
  const cleanLabel = labelToFind.replace(/[^a-z0-9]/g, '');

  // Helper to collect all DOM & ShadowDOM elements outside Page Inspector drawer
  const getAllEditorElements = () => {
    const elements = [];
    const walk = (node) => {
      if (!node) return;
      try {
        if (node.id === 'page-inspector-drawer' || node.closest?.('#page-inspector-drawer')) return;
        elements.push(node);
        if (node.shadowRoot) walk(node.shadowRoot);
        if (node.children) {
          for (let i = 0; i < node.children.length; i++) {
            walk(node.children[i]);
          }
        }
      } catch (_) { }
    };
    walk(document.body);
    return elements;
  };

  // Helper to find the property container matching alias or label across all DOM nodes
  const findPropertyContainer = (editorElements) => {
    const cleanAlias = (aliasToFind || '').replace(/[^a-z0-9]/g, '').toLowerCase();
    const cleanLabel = (labelToFind || '').replace(/[^a-z0-9]/g, '').toLowerCase();

    // Strategy 1: Strict Exact Alias match on property custom element
    for (const el of editorElements) {
      if (!el || !el.tagName) continue;
      const tag = el.tagName.toLowerCase();
      const isPropTag = tag === 'umb-property-type-based-property' || tag === 'umb-property-layout' || tag === 'umb-property' || tag.includes('property');

      const elAlias = (el.getAttribute?.('alias') || el.getAttribute?.('data-alias') || el.getAttribute?.('property-alias') || el.alias || el.property?.alias || el.config?.alias || '').toString().trim().toLowerCase();
      if (cleanAlias && elAlias) {
        if (elAlias === aliasToFind || elAlias.replace(/[^a-z0-9]/g, '') === cleanAlias) {
          return el;
        }
      }
    }

    // Strategy 2: Exact Label match on property element
    for (const el of editorElements) {
      if (!el || !el.tagName) continue;
      const tag = el.tagName.toLowerCase();
      const isPropTag = tag === 'umb-property-type-based-property' || tag === 'umb-property-layout' || tag === 'umb-property' || tag.includes('property');
      if (!isPropTag) continue;

      const elLabel = (el.getAttribute?.('label') || el.getAttribute?.('data-label') || el.label || el.property?.label || '').toString().trim().toLowerCase();
      if (cleanLabel && elLabel) {
        if (elLabel === labelToFind || elLabel.replace(/[^a-z0-9]/g, '') === cleanLabel) {
          return el;
        }
      }
    }

    // Strategy 3: Exact Label Element match inside Property Layout
    for (const el of editorElements) {
      if (!el || !el.tagName) continue;
      const tag = el.tagName.toLowerCase();
      const isLabelEl = tag === 'uui-label' || tag === 'label' || el.getAttribute?.('slot') === 'label' || tag === 'span' || tag === 'h3';
      if (!isLabelEl) continue;

      // Check direct text of label element only
      const directText = (el.textContent || '').trim().replace(/[^a-z0-9]/g, '').toLowerCase();
      if ((cleanLabel && directText === cleanLabel) || (cleanAlias && directText === cleanAlias)) {
        let p = el;
        while (p && p !== document.body) {
          const ptag = (p.tagName || '').toLowerCase();
          if (ptag === 'umb-property-layout' || ptag === 'umb-property-type-based-property' || ptag === 'umb-property') {
            return p;
          }
          p = p.parentElement || p.getRootNode()?.host;
        }
        return el;
      }
    }

    // Strategy 4: Exact Input/Control match with aria-label or name/id (Strict Equality Only)
    for (const el of editorElements) {
      if (!el || !el.tagName) continue;
      const tag = el.tagName.toLowerCase();
      const isControl = tag === 'input' || tag === 'textarea' || tag === 'uui-input' || tag === 'uui-textarea' || tag.includes('input');
      if (!isControl) continue;

      const name = (el.getAttribute?.('name') || el.getAttribute?.('id') || el.getAttribute?.('data-alias') || '').toString().trim().toLowerCase();
      const ariaLabel = (el.getAttribute?.('aria-label') || '').toString().trim().toLowerCase();

      const matchesAlias = cleanAlias && (name === aliasToFind || name.replace(/[^a-z0-9]/g, '') === cleanAlias);
      const matchesAria = cleanLabel && (ariaLabel === `field for ${labelToFind}` || ariaLabel === `field for ${cleanLabel}`);

      if (matchesAlias || matchesAria) {
        let p = el;
        while (p && p !== document.body) {
          const ptag = (p.tagName || '').toLowerCase();
          if (ptag === 'umb-property-layout' || ptag === 'umb-property-type-based-property' || ptag === 'umb-property') {
            return p;
          }
          p = p.parentElement || p.getRootNode()?.host;
        }
        return el;
      }
    }

    return null;
  };

  // Helper to highlight a found element
  const highlightElement = (matchedTarget) => {
    let target = matchedTarget;
    let curr = matchedTarget;
    while (curr && curr !== document.body) {
      const tag = (curr.tagName || '').toLowerCase();
      if (tag === 'umb-property-layout' || tag === 'umb-property-type-based-property' || tag === 'umb-property') {
        target = curr;
        break;
      }
      curr = curr.parentElement || curr.getRootNode()?.host;
    }

    console.log('[PageInspector] Highlighting target element:', target, 'for property:', { aliasToFind, labelToFind });

    // Center the element in viewport smoothly
    try {
      target.scrollIntoView({ behavior: 'smooth', block: 'center' });
    } catch (_) {
      try { target.scrollIntoView(); } catch (_) { }
    }

    // After the scroll completes (400ms), highlight the area and focus the control
    setTimeout(() => {
      // Find and focus any inner input or interactive control
      try {
        let innerInput = target.querySelector('input, textarea, select, uui-input, uui-textarea, uui-button, button, [contenteditable]');
        if (!innerInput && target.shadowRoot) {
          innerInput = target.shadowRoot.querySelector('input, textarea, select, uui-input, uui-textarea, uui-button, button, [contenteditable]');
        }
        if (innerInput) {
          if (innerInput.shadowRoot) {
            const deepInput = innerInput.shadowRoot.querySelector('input, textarea');
            if (deepInput && typeof deepInput.focus === 'function') {
              deepInput.focus();
            }
          }
          if (typeof innerInput.focus === 'function') {
            innerInput.focus();
          }
        }
      } catch (_) { }

      // Find strictly ONLY the element with id="headerColumn"
      let headerColumnEl = null;
      const findHeaderColumn = (root) => {
        if (!root || headerColumnEl) return;
        const walk = (node) => {
          if (!node || headerColumnEl) return;
          try {
            const id = (node.id || '').toLowerCase();
            const slot = (node.getAttribute?.('slot') || '').toLowerCase();
            if (id === 'headercolumn' || id === 'header' || id === 'label' || slot === 'label') {
              headerColumnEl = node;
              return;
            }

            if (node.shadowRoot) walk(node.shadowRoot);
            if (node.children) {
              for (let i = 0; i < node.children.length; i++) {
                walk(node.children[i]);
              }
            }
          } catch (_) { }
        };
        walk(root);
      };

      if (target) findHeaderColumn(target);
      if (!headerColumnEl && matchedTarget && matchedTarget !== target) findHeaderColumn(matchedTarget);

      // Apply light blue highlight strictly to id="headerColumn"
      const elementsToStyle = new Set();
      if (headerColumnEl) {
        elementsToStyle.add(headerColumnEl);
        if (headerColumnEl.shadowRoot) {
          Array.from(headerColumnEl.shadowRoot.children).forEach(c => elementsToStyle.add(c));
        }
      } else {
        if (target) elementsToStyle.add(target);
        if (matchedTarget) elementsToStyle.add(matchedTarget);
      }

      elementsToStyle.forEach(el => {
        if (!el || !el.style) return;
        try {
          el.style.transition = 'background-color 0.3s ease';
          el.style.backgroundColor = '#bae6fd';
        } catch (_) { }
      });

      setTimeout(() => {
        elementsToStyle.forEach(el => {
          if (!el || !el.style) return;
          try {
            el.style.transition = 'background-color 0.8s ease-out';
            el.style.backgroundColor = '';
          } catch (_) { }
        });
      }, 2200);
    }, 400);
  };

  // Helper to get active tab name
  const getActiveTabName = () => {
    const tabs = deepFindElements(el => {
      if (el.closest && el.closest('#page-inspector-drawer')) return false;
      const tag = el.tagName?.toLowerCase();
      const role = el.getAttribute?.('role');
      return tag === 'uui-tab' || role === 'tab' || tag === 'umb-workspace-editor-tab';
    });
    for (const tab of tabs) {
      const isActive = tab.hasAttribute?.('active') || tab.active || tab.getAttribute?.('aria-selected') === 'true';
      if (isActive) {
        return (tab.getAttribute?.('label') || tab.label || tab.textContent || '').replace(/[^a-z0-9]/g, '').toLowerCase();
      }
    }
    return '';
  };

  // Helper to switch tab dynamically by name matching (without triggering top-level section reloads)
  const findAndSwitchTab = (tabQuery) => {
    const cleanQuery = (tabQuery || '').replace(/[^a-z0-9]/g, '').toLowerCase();
    const isTargetRootTab = !cleanQuery || cleanQuery === 'generic' || cleanQuery === 'general' || cleanQuery === 'root' || cleanQuery === 'content';

    // Collect content workspace tabs (uui-tab elements strictly belonging to the content workspace view)
    const tabs = deepFindElements(el => {
      if (!el || !el.tagName) return false;
      const tag = el.tagName.toLowerCase();
      if (tag !== 'uui-tab' && el.getAttribute?.('role') !== 'tab') return false;

      // Exclude inspector drawer itself
      if (el.closest && el.closest('#page-inspector-drawer')) return false;

      // Exclude top-level backoffice section header tabs (Content, Media, Settings, Packages, etc.)
      const host = (el.getRootNode()?.host?.tagName || '').toLowerCase();
      if (host.includes('header-sections') || host.includes('backoffice') || host.includes('app-header')) return false;
      if (el.closest && (el.closest('umb-app-header') || el.closest('umb-section-sidebar') || el.closest('umb-app-layout-header') || el.closest('umb-backoffice-header'))) return false;

      // Exclude workspace view switcher tabs (Content vs Info views in UMB-WORKSPACE-EDITOR)
      const dataMark = (el.getAttribute?.('data-mark') || '').toLowerCase();
      if (dataMark.startsWith('workspace:view-link:') || host === 'umb-workspace-editor') return false;
      if (dataMark.startsWith('section-link:')) return false;

      const href = (el.getAttribute?.('href') || el.href || '').toLowerCase();
      if (href && (href.startsWith('section/') || href.startsWith('/umbraco/section/')) && !href.includes('/workspace/')) return false;

      return true;
    });

    if (tabs.length === 0) return false;

    const activateTab = (tab) => {
      try {
        // Clicking the inner <a> anchor of the uui-tab natively triggers the local Vaadin router-slot navigation
        const innerLink = tab.shadowRoot?.querySelector('a') || tab.querySelector('a');
        if (innerLink && typeof innerLink.click === 'function') {
          innerLink.click();
        } else {
          tab.click();
        }
      } catch (_) {
        try { tab.click(); } catch (_) { }
      }
    };

    // Pass 1: If target is root / Generic tab, match content-tab:root or label 'Generic'/'General'
    if (isTargetRootTab) {
      for (const tab of tabs) {
        const dataMark = (tab.getAttribute?.('data-mark') || '').toLowerCase();
        const rawLabel = (tab.getAttribute?.('label') || tab.label || tab.innerText || tab.textContent || '').trim().toLowerCase();
        const href = (tab.getAttribute?.('href') || tab.href || '').toLowerCase();

        if (dataMark === 'content-tab:root' || dataMark.includes(':root') || rawLabel === 'generic' || rawLabel === 'general' || href.endsWith('/root') || href.endsWith('/view/content')) {
          console.log('[PageInspector] Switching to root (Generic) tab:', rawLabel || dataMark);
          activateTab(tab);
          return true;
        }
      }
      // Fallback for root: activate the first content tab
      if (tabs[0]) {
        console.log('[PageInspector] Switching to first content workspace tab');
        activateTab(tabs[0]);
        return true;
      }
    }

    // Pass 2: Specific tab query (e.g. 'seo', 'check')
    if (cleanQuery) {
      for (const tab of tabs) {
        let rawText = tab.getAttribute?.('label') || tab.label || tab.getAttribute?.('data-mark') || tab.getAttribute?.('title') || '';
        if (!rawText && tab.innerText) rawText = tab.innerText;
        if (!rawText && tab.textContent) rawText = tab.textContent;
        if (!rawText && tab.shadowRoot) rawText = tab.shadowRoot.textContent || '';

        const href = (tab.getAttribute?.('href') || tab.href || '').toLowerCase();
        const dataMark = (tab.getAttribute?.('data-mark') || '').toLowerCase();
        const label = rawText.replace(/[^a-z0-9]/g, '').toLowerCase();

        if (!label && !href && !dataMark) continue;

        const isMatch = (label && (label === cleanQuery || label.includes(cleanQuery) || cleanQuery.includes(label))) ||
          (href && href.includes('/tab/' + cleanQuery)) ||
          (dataMark && (dataMark.includes('tab/' + cleanQuery) || dataMark.includes(cleanQuery)));

        if (isMatch) {
          console.log('[PageInspector] Switching to tab:', label || href || dataMark);
          activateTab(tab);
          return true;
        }
      }
    }

    return false;
  };

  // Helper to highlight a found element strictly after scrolling settles
  const highlightTargetElement = async (matchedTarget) => {
    let target = matchedTarget;
    let curr = matchedTarget;
    while (curr && curr !== document.body) {
      const tag = (curr.tagName || '').toLowerCase();
      if (tag === 'umb-property-layout' || tag === 'umb-property-type-based-property' || tag === 'umb-property') {
        target = curr;
        break;
      }
      curr = curr.parentElement || curr.getRootNode()?.host;
    }

    console.log('[PageInspector] Found target property element:', target, 'for property:', { aliasToFind, labelToFind });

    // STEP 2: SCROLL INTO VIEW (smoothly centered)
    try {
      target.scrollIntoView({ behavior: 'smooth', block: 'center' });
    } catch (_) {
      try { target.scrollIntoView(); } catch (_) { }
    }

    // Wait for the smooth scroll animation to finish completely before highlighting
    await new Promise(r => setTimeout(r, 500));

    // STEP 3: HIGHLIGHT strictly id="headerColumn" (Property Name header on left)
    let headerColumnEl = null;
    const findHeaderColumn = (root) => {
      if (!root || headerColumnEl) return;
      const walk = (node) => {
        if (!node || headerColumnEl) return;
        try {
          const id = (node.id || '').toLowerCase();
          const slot = (node.getAttribute?.('slot') || '').toLowerCase();
          if (id === 'headercolumn' || slot === 'label') {
            headerColumnEl = node;
            return;
          }

          if (node.shadowRoot) walk(node.shadowRoot);
          if (node.children) {
            for (let i = 0; i < node.children.length; i++) {
              walk(node.children[i]);
            }
          }
        } catch (_) { }
      };
      walk(root);
    };

    if (target) findHeaderColumn(target);
    if (!headerColumnEl && matchedTarget && matchedTarget !== target) findHeaderColumn(matchedTarget);

    const elementsToStyle = new Set();
    if (headerColumnEl) {
      elementsToStyle.add(headerColumnEl);
      if (headerColumnEl.shadowRoot) {
        Array.from(headerColumnEl.shadowRoot.children).forEach(c => elementsToStyle.add(c));
      }
    } else {
      if (target) elementsToStyle.add(target);
      if (matchedTarget) elementsToStyle.add(matchedTarget);
    }

    elementsToStyle.forEach(el => {
      if (!el || !el.style) return;
      try {
        el.style.transition = 'background-color 0.3s ease';
        el.style.backgroundColor = '#bae6fd';
      } catch (_) { }
    });

    setTimeout(() => {
      elementsToStyle.forEach(el => {
        if (!el || !el.style) return;
        try {
          el.style.transition = 'background-color 0.8s ease-out';
          el.style.backgroundColor = '';
        } catch (_) { }
      });
    }, 2000);
  };

  // Helper to poll for property container in DOM
  const pollForProperty = async (maxAttempts = 25, interval = 80) => {
    for (let attempt = 0; attempt < maxAttempts; attempt++) {
      const editorElements = getAllEditorElements();
      const el = findPropertyContainer(editorElements);
      if (el) return el;
      await new Promise(r => setTimeout(r, interval));
    }
    return null;
  };

  // STEP 1: Check if property is already visible in the current active view
  let found = findPropertyContainer(getAllEditorElements());

  // STEP 2: If not found on current view and targetTab is provided, switch to that tab
  if (!found && targetTab) {
    console.log('[PageInspector] Property not on current view, switching to tab:', targetTab);
    const switched = findAndSwitchTab(targetTab);
    if (switched) {
      await new Promise(r => setTimeout(r, 400));
      found = await pollForProperty(25, 80);
    }
  }

  // STEP 3: Fallback - If still not found and targetTab is empty (root group), switch to Root workspace tab
  if (!found && !targetTab) {
    const currentUrl = (window.location.pathname + window.location.hash).toLowerCase();
    const isCurrentlyRoot = !currentUrl.includes('/tab/');
    if (!isCurrentlyRoot) {
      console.log('[PageInspector] Property not found on active tab, switching to default root tab...');
      const switchedRoot = findAndSwitchTab('');
      if (switchedRoot) {
        await new Promise(r => setTimeout(r, 400));
        found = await pollForProperty(25, 80);
      }
    }
  }

  // STEP 4: Fallback scan through all other available workspace tabs if still not found
  if (!found) {
    const allWorkspaceTabs = deepFindElements(el => {
      if (!el || !el.tagName) return false;
      const tag = el.tagName.toLowerCase();
      if (tag !== 'uui-tab' && el.getAttribute?.('role') !== 'tab') return false;
      if (el.closest && el.closest('#page-inspector-drawer')) return false;

      const host = (el.getRootNode()?.host?.tagName || '').toLowerCase();
      if (host.includes('header-sections') || host.includes('backoffice') || host.includes('app-header')) return false;
      if (el.closest && (el.closest('umb-app-header') || el.closest('umb-section-sidebar') || el.closest('umb-app-layout-header') || el.closest('umb-backoffice-header'))) return false;

      const dataMark = (el.getAttribute?.('data-mark') || '').toLowerCase();
      if (dataMark.startsWith('workspace:view-link:') || host === 'umb-workspace-editor') return false;
      if (dataMark.startsWith('section-link:')) return false;

      const href = (el.getAttribute?.('href') || el.href || '').toLowerCase();
      if (href && (href.startsWith('section/') || href.startsWith('/umbraco/section/')) && !href.includes('/workspace/')) return false;

      return true;
    });

    for (const tab of allWorkspaceTabs) {
      const isAlreadyActive = tab.hasAttribute?.('active') || tab.active || tab.getAttribute?.('aria-selected') === 'true';
      if (isAlreadyActive) continue;

      try {
        const innerLink = tab.shadowRoot?.querySelector('a') || tab.querySelector('a');
        if (innerLink && typeof innerLink.click === 'function') {
          innerLink.click();
        } else {
          tab.click();
        }
        await new Promise(r => setTimeout(r, 400));
        found = await pollForProperty(15, 80);
        if (found) break;
      } catch (_) { }
    }
  }

  // If found, execute STEP 2 (Scroll) followed by STEP 3 (Highlight)
  if (found) {
    await highlightTargetElement(found);
  }
};

// ─── Content Key & Context Detection ─────────────────────────────────────
let lastValidContentKey = null;

function findActiveContentKey() {
  const fullUrl = window.location.pathname + window.location.hash;
  const guidRegex = /([a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12})/i;
  const match = fullUrl.match(guidRegex);
  if (match) {
    lastValidContentKey = match[1];
    return match[1];
  }

  const elements = deepFindElements((el) => {
    if (el.closest && el.closest('#page-inspector-drawer')) return false;
    const u = el.getAttribute?.('unique') || el.getAttribute?.('data-unique') || el.unique || el.dataset?.unique;
    return u && typeof u === 'string' && guidRegex.test(u);
  });
  if (elements.length > 0) {
    const key = elements[0].getAttribute?.('unique') || elements[0].getAttribute?.('data-unique') || elements[0].unique || elements[0].dataset?.unique;
    if (key) {
      lastValidContentKey = key;
      return key;
    }
  }

  return null;
}

window.PageInspectorFindKey = findActiveContentKey;

function isContentDocumentWorkspace() {
  const path = (window.location.pathname + window.location.hash).toLowerCase();

  // If explicitly in other sections or non-document views, return false
  if (path.includes('/section/settings') || path.includes('/section/media') || path.includes('/section/packages') ||
    path.includes('/section/users') || path.includes('/section/members') || path.includes('/section/translation') ||
    path.includes('/view/info') || path.includes('/view/history') || path.includes('/view/recycle-bin') || path.includes('/view/collection')) {
    return false;
  }

  // A document edit workspace MUST have a document GUID or /workspace/document or /document/edit in URL
  const guidRegex = /([a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12})/i;
  const hasDocGuid = guidRegex.test(path);
  const isDocWorkspaceUrl = path.includes('/workspace/document') || path.includes('/document/edit') || path.includes('/workspace/doc');

  if (hasDocGuid && isDocWorkspaceUrl) {
    return true;
  }

  // Fallback check: ONLY if we have a document GUID and save action buttons exist
  if (hasDocGuid) {
    const actions = deepFindElements(el => {
      if (el.closest && el.closest('#page-inspector-drawer')) return false;
      const t = (el.textContent || el.getAttribute?.('label') || '').toLowerCase();
      return t.includes('save and preview') || t.includes('save and publish');
    });
    return actions.length > 0;
  }

  return false;
}

window.PageInspectorIsContentWorkspace = isContentDocumentWorkspace;

// ─── Ensure Page Inspector Button is Placed Robustly on Content Workspace ─────
function injectPageInspectorButton() {
  const isContentDoc = isContentDocumentWorkspace();

  // If not on the Content tab/view of document workspace, remove button and close drawer
  if (!isContentDoc) {
    const existingBtns = deepFindElements(el => el.id === 'umb-page-inspector-action-btn');
    existingBtns.forEach(btn => btn.remove());
    if (activeDrawer) {
      window.PageInspectorCloseModal();
    }
    return;
  }

  // If native extension workspace action is already present, do not duplicate
  const nativeBtns = deepFindElements(el => (el.id === 'umb-page-inspector-workspace-action-btn' || el.tagName?.toLowerCase() === 'page-inspector-action') && el.isConnected);
  if (nativeBtns.length > 0) return;

  const previewButtons = deepFindElements((node) => {
    if (!node || !node.tagName) return false;
    const tag = node.tagName.toLowerCase();
    const isBtn = tag === 'uui-button' || tag === 'umb-button' || tag === 'button';
    if (!isBtn) return false;

    const label = (node.getAttribute?.('label') || node.textContent || '').trim().toLowerCase();
    return label.includes('save and preview') || label === 'preview' || label.includes('save and publish') || label === 'save';
  });

  if (previewButtons.length === 0) return;
  let targetBtn = previewButtons[0];

  const previewBtn = previewButtons.find(b => {
    const l = (b.getAttribute?.('label') || b.textContent || '').toLowerCase();
    return l.includes('preview');
  });
  if (previewBtn) targetBtn = previewBtn;

  if (targetBtn && targetBtn.parentNode) {
    let insertReference = targetBtn;
    if (targetBtn.parentElement && targetBtn.parentElement.tagName.toLowerCase().includes('workspace-action')) {
      insertReference = targetBtn.parentElement;
    }

    const container = insertReference.parentNode;
    if (container) {
      // If already correctly present and connected inside this container, nothing to do
      const existingInContainer = container.querySelector('#umb-page-inspector-action-btn');
      if (existingInContainer && existingInContainer.isConnected) {
        return;
      }

      // Remove any stale / duplicate buttons elsewhere
      document.querySelectorAll('#umb-page-inspector-action-btn').forEach(b => {
        if (b !== existingInContainer) b.remove();
      });

      const btn = document.createElement('uui-button');
      btn.id = 'umb-page-inspector-action-btn';
      btn.setAttribute('look', 'secondary');
      btn.setAttribute('label', 'Page Inspector');
      btn.setAttribute('compact', '');
      btn.style.cssText = 'margin-right: 8px; font-weight: 600; display: inline-flex; vertical-align: middle; cursor: pointer;';
      btn.innerHTML = `
        <span style="display: inline-flex; align-items: center; gap: 5px; color: #4338ca; font-weight: 600; font-size: 13px;">
          <span style="font-size: 15px;">✨</span>
          <span>Page Inspector</span>
        </span>
      `;

      btn.addEventListener('click', (e) => {
        e.preventDefault();
        e.stopPropagation();
        const key = findActiveContentKey();
        if (key && window.PageInspectorOpenModal) {
          window.PageInspectorOpenModal(key);
        }
      });

      container.insertBefore(btn, insertReference);
    }
  }
}

setInterval(injectPageInspectorButton, 200);

// ─── Close Page Inspector Drawer When User Navigates to Section Dashboard or Changes Document Node ──
let trackedContentKey = null;

function handleLocationOrNodeChange() {
  const isContentDoc = isContentDocumentWorkspace();
  const currentKey = isContentDoc ? findActiveContentKey() : null;

  if (activeDrawer) {
    // If not a document workspace OR user switched to a DIFFERENT document, close inspector immediately!
    if (!isContentDoc || !currentKey || (trackedContentKey && currentKey !== trackedContentKey)) {
      console.log('[PageInspector] Navigated away from document workspace — closing inspector drawer');
      window.PageInspectorCloseModal();
    }
  }
  trackedContentKey = currentKey;
  injectPageInspectorButton();
}

const originalPushState = history.pushState;
history.pushState = function () {
  originalPushState.apply(this, arguments);
  setTimeout(handleLocationOrNodeChange, 30);
  setTimeout(injectPageInspectorButton, 60);
};

const originalReplaceState = history.replaceState;
history.replaceState = function () {
  originalReplaceState.apply(this, arguments);
  setTimeout(handleLocationOrNodeChange, 30);
  setTimeout(injectPageInspectorButton, 60);
};

window.addEventListener('popstate', () => {
  setTimeout(handleLocationOrNodeChange, 30);
  setTimeout(injectPageInspectorButton, 60);
});

document.addEventListener('click', (e) => {
  const target = e.target;
  const isSectionClick = target && (
    target.closest?.('uui-tab[data-mark^="section-link:"]') ||
    target.closest?.('umb-backoffice-header-sections') ||
    target.closest?.('umb-app-header') ||
    target.closest?.('a[href*="/section/"]')
  );
  if (isSectionClick) {
    setTimeout(handleLocationOrNodeChange, 20);
    setTimeout(handleLocationOrNodeChange, 100);
  }
}, true);

setInterval(handleLocationOrNodeChange, 200);

console.log('[PageInspector] ✨ Page Inspector ready with 1-click jump for all sections and tab switching');

