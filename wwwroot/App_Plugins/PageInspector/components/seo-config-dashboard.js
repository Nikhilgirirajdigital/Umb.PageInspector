// ═══════════════════════════════════════════════════════════════════════════════
// Umb.PageInspector — Composition-Based SEO Configuration Dashboard
// Built for Umbraco 17, 18 and 19 with Visual Composition Picker & Icon Rendering
// ═══════════════════════════════════════════════════════════════════════════════

import { LitElement, html, css } from '@umbraco-cms/backoffice/external/lit';
import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { apiFetch } from './api.js?v=17.0.0';

export class PageInspectorSeoConfigDashboard extends UmbElementMixin(LitElement) {
  static properties = {
    _config: { state: true },
    _compositions: { state: true },
    _roles: { state: true },
    _selectedCompAlias: { state: true },
    _showPicker: { state: true },
    _pickerFilter: { state: true },
    _loading: { state: true },
    _saving: { state: true },
    _statusMessage: { state: true }
  };

  constructor() {
    super();
    this._config = null;
    this._compositions = [];
    this._roles = [];
    this._selectedCompAlias = '';
    this._showPicker = false;
    this._pickerFilter = '';
    this._loading = true;
    this._saving = false;
    this._statusMessage = null;
  }

  firstUpdated() {
    super.firstUpdated?.();
    this._loadData();
  }

  async _loadData() {
    this._loading = true;
    this.requestUpdate();

    try {
      const [configRes, compRes, rolesRes] = await Promise.all([
        apiFetch('/seo/config'),
        apiFetch('/seo/compositions'),
        apiFetch('/seo/roles')
      ]);

      if (configRes.ok && compRes.ok && rolesRes.ok) {
        this._config = await configRes.json();
        this._compositions = await compRes.json();
        this._roles = await rolesRes.json();
        this._selectedCompAlias = this._config.compositionAlias || (this._compositions[0]?.alias || '');
      } else {
        this._statusMessage = { type: 'error', text: 'Failed to load SEO configuration from server.' };
      }
    } catch (err) {
      console.error('[PageInspector] Error loading SEO config:', err);
      this._statusMessage = { type: 'error', text: 'Network error loading SEO configuration.' };
    } finally {
      this._loading = false;
      this.requestUpdate();
    }
  }

  async _saveData() {
    if (this._saving) return;
    this._saving = true;
    this._statusMessage = null;
    this.requestUpdate();

    try {
      const comp = this._compositions.find(c => c.alias === this._selectedCompAlias);
      const mappings = {};

      for (const role of this._roles) {
        const sel = this.shadowRoot?.getElementById(`role-${role.key}`);
        if (sel && sel.value) {
          mappings[role.key] = sel.value;
        }
      }

      const payload = {
        compositionAlias: this._selectedCompAlias,
        compositionName: comp?.name || this._selectedCompAlias,
        mappings: mappings
      };

      const res = await apiFetch('/seo/config', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload)
      });

      if (res.ok) {
        this._config = payload;
        this._statusMessage = { type: 'success', text: '✓ SEO Composition Configuration saved successfully!' };
      } else {
        const err = await res.json().catch(() => ({}));
        this._statusMessage = { type: 'error', text: err.message || 'Failed to save configuration.' };
      }
    } catch (err) {
      console.error('[PageInspector] Error saving SEO config:', err);
      this._statusMessage = { type: 'error', text: 'Network error saving configuration.' };
    } finally {
      this._saving = false;
      this.requestUpdate();

      if (this._statusMessage?.type === 'success') {
        setTimeout(() => {
          this._statusMessage = null;
          this.requestUpdate();
        }, 4000);
      }
    }
  }

  _parseIcon(iconStr) {
    if (!iconStr) return { name: 'icon-nodes', color: '#4f46e5' };
    const parts = iconStr.trim().split(/\s+/);
    const iconName = parts[0] || 'icon-nodes';
    let color = '#4f46e5';

    const colorPart = parts.find(p => p.startsWith('color-'));
    if (colorPart) {
      const c = colorPart.replace('color-', '').toLowerCase();
      const colorMap = {
        black: '#1e293b',
        blue: '#2563eb',
        red: '#dc2626',
        green: '#16a34a',
        indigo: '#4f46e5',
        purple: '#7c3aed',
        pink: '#db2777',
        orange: '#ea580c',
        amber: '#d97706',
        yellow: '#ca8a04',
        cyan: '#0891b2',
        gray: '#64748b',
        grey: '#64748b'
      };
      if (colorMap[c]) color = colorMap[c];
    }
    return { name: iconName, color };
  }

  _selectComposition(alias) {
    const isChanged = this._selectedCompAlias !== alias;
    this._selectedCompAlias = alias;
    this._showPicker = false;
    this._pickerFilter = '';

    if (isChanged) {
      // When composition changes, reset all mappings to unmapped (Not Mapped / Optional)
      this._config = {
        ...this._config,
        compositionAlias: alias,
        mappings: {}
      };
    }
    this.requestUpdate();
  }

  render() {
    if (this._loading) {
      return html`
        <div class="container">
          <div class="loading-box">
            <div class="spinner"></div>
            <span>Loading SEO Configuration &amp; Compositions...</span>
          </div>
        </div>
      `;
    }

    const selectedComp = this._compositions.find(c => c.alias === this._selectedCompAlias);
    const selectedIcon = this._parseIcon(selectedComp?.icon);
    const availableProperties = selectedComp?.properties || [];
    const savedMappings = this._config?.mappings || {};

    const categories = ['Core SEO', 'Open Graph / Social', 'Robots & Indexing', 'Twitter Cards'];
    const rolesByCategory = {};
    for (const cat of categories) {
      rolesByCategory[cat] = this._roles.filter(r => r.category === cat);
    }

    const filteredCompositions = this._compositions.filter(c => {
      if (!this._pickerFilter) return true;
      const q = this._pickerFilter.toLowerCase();
      return c.name.toLowerCase().includes(q) || c.alias.toLowerCase().includes(q);
    });

    return html`
      <div class="container">
        
        <!-- Header -->
        <div class="header">
          <div class="header-left">
            <h1 class="header-title">Page Inspector</h1>
            <p class="header-desc">
              Select your central <strong>SEO Composition</strong> once and map its properties to SEO roles. Page Inspector will automatically recognize and analyze these SEO properties on every content page that includes this Composition.
            </p>
          </div>
        </div>

        ${this._statusMessage ? html`
          <div class="status-banner status-${this._statusMessage.type}">
            ${this._statusMessage.text}
          </div>
        ` : ''}

        <!-- Step 1: Select SEO Composition (Visual Picker) -->
        <div class="card step-card">
          <div class="card-header">
            <span class="step-num">1</span>
            <div class="card-title-box">
              <h2 class="card-title">Central SEO Composition</h2>
              <p class="card-subtitle">The Umbraco Composition that holds your SEO properties across document types.</p>
            </div>
            ${selectedComp && !this._showPicker ? html`
              <button class="btn btn-secondary" @click="${() => { this._showPicker = true; this.requestUpdate(); }}">
                🔄 Change Composition
              </button>
            ` : ''}
          </div>
          <div class="card-body">
            
            ${selectedComp && !this._showPicker ? html`
              <!-- Selected Composition Card -->
              <div class="selected-comp-card">
                <div class="comp-icon-box" style="color: ${selectedIcon.color}; background: ${selectedIcon.color}15;">
                  <umb-icon name="${selectedIcon.name}"></umb-icon>
                </div>
                <div class="selected-comp-details">
                  <div class="selected-comp-title-row">
                    <span class="selected-comp-name">${selectedComp.name}</span>
                    <span class="selected-comp-alias">(${selectedComp.alias})</span>
                    <span class="badge badge-props">${selectedComp.properties.length} Properties</span>
                    ${selectedComp.isElement ? html`<span class="badge badge-element">Element Type</span>` : ''}
                  </div>
                  <div class="selected-comp-usage">
                    ${selectedComp.usedInDocumentTypes && selectedComp.usedInDocumentTypes.length > 0 
                      ? html`Included in <strong>${selectedComp.usedInDocumentTypes.length} Document Types</strong>: ${selectedComp.usedInDocumentTypes.join(', ')}`
                      : html`<em>Not yet added to any Document Types. Add this Composition under Document Types in Settings to use it.</em>`
                    }
                  </div>
                </div>
              </div>
            ` : html`
              <!-- Visual Composition Picker Grid -->
              <div class="picker-container">
                <div class="picker-header">
                  <input 
                    type="text" 
                    class="picker-search" 
                    placeholder="🔍 Filter compositions..." 
                    .value="${this._pickerFilter}"
                    @input="${e => { this._pickerFilter = e.target.value; this.requestUpdate(); }}"
                  />
                  ${this._showPicker && selectedComp ? html`
                    <button class="btn btn-secondary" @click="${() => { this._showPicker = false; this.requestUpdate(); }}">
                      Cancel
                    </button>
                  ` : ''}
                </div>

                <div class="picker-grid">
                  ${filteredCompositions.map(c => {
                    const isSelected = c.alias === this._selectedCompAlias;
                    const icon = this._parseIcon(c.icon);
                    return html`
                      <div class="picker-item ${isSelected ? 'is-selected' : ''}" @click="${() => this._selectComposition(c.alias)}">
                        <div class="picker-item-icon" style="color: ${icon.color}; background: ${icon.color}15;">
                          <umb-icon name="${icon.name}"></umb-icon>
                        </div>
                        <div class="picker-item-info">
                          <div class="picker-item-name">${c.name}</div>
                          <div class="picker-item-alias">${c.alias}</div>
                          <div class="picker-item-meta">
                            <span class="badge badge-props">${c.properties.length} props</span>
                            ${c.usedInDocumentTypes?.length ? html`<span class="badge badge-used">In ${c.usedInDocumentTypes.length} types</span>` : ''}
                          </div>
                        </div>
                        ${isSelected ? html`<span class="picker-check">✓ Active</span>` : ''}
                      </div>
                    `;
                  })}
                </div>
              </div>
            `}

          </div>
        </div>

        <!-- Step 2: Map SEO Properties -->
        <div class="card step-card">
          <div class="card-header">
            <span class="step-num">2</span>
            <div class="card-title-box">
              <h2 class="card-title">Map SEO Roles to Composition Properties</h2>
              <p class="card-subtitle">
                Assign each SEO role to a property from <strong>${selectedComp?.name || 'the selected Composition'}</strong>.
              </p>
            </div>
          </div>
          <div class="card-body">
            
            ${availableProperties.length === 0 ? html`
              <div class="empty-state">
                No properties found on the selected Composition (${this._selectedCompAlias}). Add properties to this Composition in Settings &gt; Document Types.
              </div>
            ` : html`
              <div class="categories-container">
                ${categories.map(cat => {
                  const roles = rolesByCategory[cat] || [];
                  if (roles.length === 0) return '';

                  return html`
                    <div class="category-block">
                      <h3 class="category-title">${cat}</h3>
                      <div class="roles-grid">
                        ${roles.map(role => this._renderRoleCard(role, availableProperties, savedMappings))}
                      </div>
                    </div>
                  `;
                })}
              </div>
            `}

          </div>
        </div>

        <!-- Sticky Footer Bar -->
        <div class="footer-bar">
          <div class="footer-left">
            <span class="footer-info">
              ✓ Page Inspector will dynamically inspect pages using the <strong>${selectedComp?.name || this._selectedCompAlias}</strong> composition.
            </span>
          </div>
          <div class="footer-right">
            <button id="btn-save-bottom" class="btn btn-primary" ?disabled="${this._saving}" @click="${this._saveData}">
              ${this._saving ? 'Saving...' : '💾 Save SEO Configuration'}
            </button>
          </div>
        </div>

      </div>
    `;
  }

  _renderRoleCard(role, availableProperties, savedMappings) {
    // Only use explicitly saved/selected mappings; no auto-guessing
    const effectiveValue = savedMappings[role.key] || '';

    return html`
      <div class="role-card ${effectiveValue ? 'is-mapped' : ''}">
        <div class="role-header">
          <label class="role-label" for="role-${role.key}">
            <span>${role.label}</span>
            ${role.key === 'seoTitle' || role.key === 'metaDescription' ? html`<span class="req-star">*</span>` : ''}
          </label>
          <span class="role-key-tag">${role.key}</span>
        </div>
        <p class="role-desc">${role.description}</p>
        <div class="role-select-box">
          <select id="role-${role.key}" class="form-select role-select">
            <option value="">(Not Mapped / Optional)</option>
            ${availableProperties.map(p => html`
              <option value="${p.alias}" ?selected="${p.alias === effectiveValue}">
                ${p.name} (${p.alias}) ${p.groupName ? `— ${p.groupName}` : ''}
              </option>
            `)}
          </select>
        </div>
      </div>
    `;
  }

  static styles = css`
    :host {
      display: block;
      font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif;
      color: #1e293b;
      background: #f8fafc;
      height: 100%;
      min-height: 100%;
      max-height: 100%;
      overflow-y: auto;
      overflow-x: hidden;
      box-sizing: border-box;
    }
    * {
      box-sizing: border-box;
    }
    .container {
      max-width: 1100px;
      margin: 0 auto;
      padding: 32px 24px 80px 24px;
    }
    .header {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: 20px;
      margin-bottom: 24px;
    }
    .header-badge {
      display: inline-block;
      font-size: 11px;
      font-weight: 700;
      letter-spacing: 0.08em;
      text-transform: uppercase;
      color: #4f46e5;
      background: #eef2ff;
      padding: 3px 8px;
      border-radius: 4px;
      margin-bottom: 6px;
    }
    .header-title {
      font-size: 24px;
      font-weight: 700;
      color: #0f172a;
      margin: 0 0 6px 0;
    }
    .header-desc {
      font-size: 14px;
      color: #64748b;
      margin: 0;
      max-width: 720px;
      line-height: 1.5;
    }
    .header-desc strong {
      color: #334155;
    }
    .btn {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      font-size: 13px;
      font-weight: 600;
      padding: 8px 16px;
      border-radius: 6px;
      border: 1px solid transparent;
      cursor: pointer;
      transition: all 0.15s ease;
    }
    .btn-primary {
      background: #4f46e5;
      color: #ffffff;
      box-shadow: 0 1px 3px rgba(79, 70, 229, 0.25);
    }
    .btn-primary:hover {
      background: #4338ca;
    }
    .btn-secondary {
      background: #ffffff;
      color: #334155;
      border-color: #cbd5e1;
    }
    .btn-secondary:hover {
      background: #f1f5f9;
      border-color: #94a3b8;
    }
    .btn:disabled {
      opacity: 0.6;
      cursor: not-allowed;
    }
    .status-banner {
      padding: 12px 16px;
      border-radius: 6px;
      font-size: 13px;
      font-weight: 500;
      margin-bottom: 20px;
      display: flex;
      align-items: center;
    }
    .status-success {
      background: #f0fdf4;
      color: #166534;
      border: 1px solid #bbf7d0;
    }
    .status-error {
      background: #fef2f2;
      color: #991b1b;
      border: 1px solid #fecaca;
    }
    .card {
      background: #ffffff;
      border: 1px solid #e2e8f0;
      border-radius: 8px;
      margin-bottom: 24px;
      box-shadow: 0 1px 3px rgba(0,0,0,0.03);
    }
    .card-header {
      padding: 18px 22px;
      border-bottom: 1px solid #f1f5f9;
      display: flex;
      align-items: center;
      gap: 14px;
    }
    .step-num {
      width: 28px;
      height: 28px;
      border-radius: 50%;
      background: #4f46e5;
      color: #ffffff;
      font-weight: 700;
      font-size: 14px;
      display: flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
    }
    .card-title-box {
      flex: 1;
    }
    .card-title {
      font-size: 16px;
      font-weight: 700;
      color: #0f172a;
      margin: 0 0 2px 0;
    }
    .card-subtitle {
      font-size: 12px;
      color: #64748b;
      margin: 0;
    }
    .card-body {
      padding: 22px;
    }
    
    /* Selected Composition Card */
    .selected-comp-card {
      display: flex;
      align-items: center;
      gap: 18px;
      background: #f8fafc;
      border: 1px solid #e2e8f0;
      border-radius: 8px;
      padding: 18px 20px;
    }
    .comp-icon-box {
      width: 52px;
      height: 52px;
      border-radius: 10px;
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 26px;
      flex-shrink: 0;
    }
    .selected-comp-details {
      flex: 1;
    }
    .selected-comp-title-row {
      display: flex;
      align-items: center;
      gap: 10px;
      margin-bottom: 6px;
      flex-wrap: wrap;
    }
    .selected-comp-name {
      font-size: 16px;
      font-weight: 700;
      color: #0f172a;
    }
    .selected-comp-alias {
      font-size: 13px;
      color: #64748b;
      font-family: ui-monospace, monospace;
    }
    .badge {
      font-size: 11px;
      font-weight: 600;
      padding: 2px 8px;
      border-radius: 4px;
    }
    .badge-props {
      background: #eef2ff;
      color: #4f46e5;
    }
    .badge-element {
      background: #f1f5f9;
      color: #64748b;
    }
    .badge-used {
      background: #ecfdf5;
      color: #059669;
    }
    .selected-comp-usage {
      font-size: 13px;
      color: #475569;
      line-height: 1.4;
    }

    /* Picker Grid */
    .picker-container {
      display: flex;
      flex-direction: column;
      gap: 16px;
    }
    .picker-header {
      display: flex;
      gap: 12px;
      align-items: center;
    }
    .picker-search {
      flex: 1;
      font-size: 13px;
      font-family: inherit;
      padding: 9px 12px;
      border: 1px solid #cbd5e1;
      border-radius: 6px;
      background: #ffffff;
      color: #1e293b;
      outline: none;
    }
    .picker-search:focus {
      border-color: #6366f1;
      box-shadow: 0 0 0 3px rgba(99, 102, 241, 0.15);
    }
    .picker-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
      gap: 14px;
      max-height: 380px;
      overflow-y: auto;
      padding: 4px 2px;
    }
    .picker-item {
      display: flex;
      align-items: center;
      gap: 12px;
      background: #ffffff;
      border: 1px solid #e2e8f0;
      border-radius: 8px;
      padding: 14px;
      cursor: pointer;
      transition: all 0.15s ease;
      position: relative;
    }
    .picker-item:hover {
      border-color: #818cf8;
      background: #faf5ff;
      transform: translateY(-1px);
      box-shadow: 0 2px 6px rgba(0,0,0,0.05);
    }
    .picker-item.is-selected {
      border-color: #4f46e5;
      background: #eef2ff;
      box-shadow: 0 0 0 2px rgba(79, 70, 229, 0.2);
    }
    .picker-item-icon {
      width: 40px;
      height: 40px;
      border-radius: 8px;
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 20px;
      flex-shrink: 0;
    }
    .picker-item-info {
      flex: 1;
      overflow: hidden;
    }
    .picker-item-name {
      font-size: 14px;
      font-weight: 700;
      color: #0f172a;
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
    }
    .picker-item-alias {
      font-size: 11px;
      color: #64748b;
      font-family: ui-monospace, monospace;
      margin-bottom: 4px;
    }
    .picker-item-meta {
      display: flex;
      gap: 6px;
    }
    .picker-check {
      font-size: 11px;
      font-weight: 700;
      color: #4f46e5;
      background: #e0e7ff;
      padding: 2px 6px;
      border-radius: 4px;
    }

    /* Role Mapping Section */
    .categories-container {
      display: flex;
      flex-direction: column;
      gap: 24px;
    }
    .category-block {
      display: flex;
      flex-direction: column;
      gap: 12px;
    }
    .category-title {
      font-size: 13px;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.06em;
      color: #64748b;
      margin: 0;
      padding-bottom: 6px;
      border-bottom: 1px solid #e2e8f0;
    }
    .roles-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(310px, 1fr));
      gap: 16px;
    }
    .role-card {
      background: #ffffff;
      border: 1px solid #e2e8f0;
      border-radius: 6px;
      padding: 14px 16px;
      display: flex;
      flex-direction: column;
      gap: 6px;
      transition: all 0.15s ease;
    }
    .role-card.is-mapped {
      border-color: #cbd5e1;
      background: #fafafa;
    }
    .role-header {
      display: flex;
      align-items: center;
      justify-content: space-between;
    }
    .role-label {
      font-size: 13px;
      font-weight: 700;
      color: #0f172a;
    }
    .req-star {
      color: #dc2626;
      font-weight: 800;
    }
    .role-key-tag {
      font-size: 11px;
      font-family: ui-monospace, monospace;
      color: #94a3b8;
    }
    .role-desc {
      font-size: 12px;
      color: #64748b;
      margin: 0 0 4px 0;
      line-height: 1.35;
      min-height: 32px;
    }
    .form-select {
      font-size: 12px;
      font-family: inherit;
      padding: 8px 10px;
      border: 1px solid #cbd5e1;
      border-radius: 6px;
      background: #ffffff;
      color: #1e293b;
      outline: none;
      transition: border-color 0.15s, box-shadow 0.15s;
      width: 100%;
    }
    .form-select:focus {
      border-color: #6366f1;
      box-shadow: 0 0 0 3px rgba(99, 102, 241, 0.15);
    }
    .empty-state {
      padding: 36px;
      text-align: center;
      color: #94a3b8;
      font-size: 14px;
    }
    .footer-bar {
      position: sticky;
      bottom: 0;
      background: rgba(255, 255, 255, 0.95);
      backdrop-filter: blur(8px);
      border: 1px solid #e2e8f0;
      border-radius: 8px;
      padding: 14px 20px;
      display: flex;
      align-items: center;
      justify-content: space-between;
      box-shadow: 0 -2px 10px rgba(0,0,0,0.04);
      margin-top: 24px;
    }
    .footer-info {
      font-size: 13px;
      color: #475569;
    }
    .loading-box {
      padding: 80px 20px;
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      gap: 16px;
      color: #64748b;
    }
    .spinner {
      width: 32px;
      height: 32px;
      border: 3px solid #e2e8f0;
      border-top-color: #4f46e5;
      border-radius: 50%;
      animation: spin 0.8s linear infinite;
    }
    @keyframes spin {
      to { transform: rotate(360deg); }
    }
  `;
}

if (!customElements.get('page-inspector-seo-config-dashboard')) {
  customElements.define('page-inspector-seo-config-dashboard', PageInspectorSeoConfigDashboard);
}

export default PageInspectorSeoConfigDashboard;
