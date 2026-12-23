// Canvas CSS. Colours come from the host's theme variables (VS Code: --vscode-*), with fallbacks for a plain page
// and for WebView2. The contract carries no colours (diagram-contract 7.1); the theme kind only switches the fallbacks.
// Lines are the diagram's content, so they are mixed from the theme's text and background (about 3:1 or more in the default
// themes); a theme's border colour is meant to be faint (B-0003). High contrast uses its own border colour.

export const CANVAS_CSS = `
.csd-root:focus { outline: none; }
.csd-root { position: relative; overflow: hidden; width: 100%; height: 100%; user-select: none;
  --csd-bg: var(--vscode-editor-background, #ffffff);
  --csd-fg: var(--vscode-editor-foreground, #222222);
  --csd-line: color-mix(in srgb, var(--csd-fg) 60%, var(--csd-bg));
  --csd-box: var(--vscode-editorWidget-background, #ffffff);
  --csd-muted: var(--vscode-descriptionForeground, #666666);
  --csd-accent: var(--vscode-focusBorder, #0078d4);
  --csd-note: var(--vscode-editorWarning-background, #fff8c4);
  --csd-note-line: var(--vscode-editorWarning-border, #a89a3c);
  background: var(--csd-bg); color: var(--csd-fg); }
.csd-root.csd-theme-dark { --csd-bg: var(--vscode-editor-background, #1e1e1e); --csd-fg: var(--vscode-editor-foreground, #d4d4d4);
  --csd-box: var(--vscode-editorWidget-background, #252526);
  --csd-note: var(--vscode-editorWarning-background, #4b4520); --csd-note-line: var(--vscode-editorWarning-border, #c8b95a); }
.csd-root.csd-theme-highContrast { --csd-bg: var(--vscode-editor-background, #000000); --csd-fg: var(--vscode-editor-foreground, #ffffff);
  --csd-line: var(--vscode-contrastBorder, #ffffff); --csd-box: var(--vscode-editorWidget-background, #000000);
  --csd-muted: var(--vscode-descriptionForeground, #ffffff); --csd-accent: var(--vscode-contrastActiveBorder, #f38518);
  --csd-note: var(--vscode-editorWarning-background, #000000); --csd-note-line: var(--vscode-editorWarning-border, #ffd700); }
.csd-diagram { display: block; width: 100%; height: 100%; }
.csd-diagram text { fill: var(--csd-fg); white-space: pre; }
.csd-greyed { opacity: 0.45; filter: grayscale(1); }
.csd-box-shape { fill: var(--csd-box); stroke: var(--csd-line); stroke-width: 1; }
.csd-separator { stroke: var(--csd-line); stroke-width: 1; }
.csd-name { font-weight: bold; }
/* User colours are light pastels, so their text and separators stay dark in every theme. */
.csd-filled .csd-separator { stroke: #777777; }
.csd-filled text { fill: #222222; }
.csd-filled .csd-stereotype { fill: #555555 !important; }
.csd-stereotype { fill: var(--csd-muted) !important; }
.csd-italic { font-style: italic; }
.csd-underline { text-decoration: underline; }
.csd-line { fill: none; stroke: var(--csd-line); stroke-width: 1; }
.csd-dashed { stroke-dasharray: 6 4; }
.csd-marker-carrier { stroke: none; }
.csd-hit { fill: none; stroke: transparent; stroke-width: 9; cursor: pointer; }
.csd-marker-hollow { fill: var(--csd-bg); stroke: var(--csd-line); stroke-width: 1; }
.csd-marker-filled { fill: var(--csd-line); stroke: var(--csd-line); stroke-width: 1; }
.csd-marker-open { fill: none; stroke: var(--csd-line); stroke-width: 1; }
.csd-template { fill: var(--csd-box); stroke: var(--csd-line); stroke-dasharray: 4 3; }
.csd-qualifier { fill: var(--csd-box); stroke: var(--csd-line); }
.csd-label { font-size: 0.95em; }
.csd-note-shape { fill: var(--csd-note); stroke: var(--csd-note-line); }
.csd-note-connector { fill: none; stroke: var(--csd-note-line); stroke-dasharray: 3 3; }
.csd-selected > .csd-box-shape, .csd-selected > .csd-note-shape { stroke: var(--csd-accent); stroke-width: 2; }
.csd-edge.csd-selected > .csd-line { stroke: var(--csd-accent); stroke-width: 2; }
.csd-member.csd-selected { fill: var(--csd-accent); }
/* D-91: invisible targets on line ends and their markers, draggable without selecting first. */
.csd-end-hit { fill: transparent; stroke: transparent; stroke-linecap: butt; cursor: move; }
.csd-handle { fill: var(--csd-bg); stroke: var(--csd-accent); stroke-width: 1.5; cursor: move; }
.csd-resize { cursor: nwse-resize; }
.csd-box [data-part="box"], .csd-box [data-part="header"], .csd-box [data-part="template"], .csd-note [data-part="note"] { cursor: move; }
.csd-label[data-part="label"] { cursor: move; }
.csd-status { position: absolute; left: 8px; bottom: 8px; padding: 4px 8px; font: 12px sans-serif;
  background: var(--vscode-inputValidation-errorBackground, #f8d7da); color: var(--vscode-inputValidation-errorForeground, #222222);
  border: 1px solid var(--vscode-inputValidation-errorBorder, #d33); max-width: 80%; white-space: pre-wrap; }
.csd-menu { position: absolute; min-width: 180px; padding: 4px 0; font: 13px sans-serif; z-index: 10;
  background: var(--vscode-menu-background, var(--csd-box)); color: var(--vscode-menu-foreground, var(--csd-fg));
  border: 1px solid var(--vscode-menu-border, var(--csd-line)); box-shadow: 0 2px 8px rgba(0,0,0,0.25); }
.csd-menu-item { padding: 4px 16px; cursor: default; }
.csd-menu-item:hover { background: var(--vscode-menu-selectionBackground, var(--csd-accent)); color: var(--vscode-menu-selectionForeground, #fff); }
.csd-menu-checked::before { content: "\\2713"; position: absolute; left: 4px; }
.csd-menu .csd-menu-item { position: relative; }
.csd-menu-submenu::after { content: "\\25B8"; float: right; margin-left: 16px; }
.csd-swatches { min-width: 0; display: grid; grid-template-columns: repeat(4, 22px); gap: 6px; padding: 8px; }
.csd-swatch { width: 22px; height: 22px; box-sizing: border-box; border: 1px solid var(--csd-line); border-radius: 3px; cursor: pointer; }
.csd-swatch:hover { outline: 2px solid var(--vscode-focusBorder, var(--csd-accent)); outline-offset: 1px; }
.csd-swatch-checked { border: 2px solid var(--vscode-focusBorder, var(--csd-accent)); }
.csd-swatch-none { background: linear-gradient(to top right, transparent 46%, var(--csd-line) 46%, var(--csd-line) 54%, transparent 54%); }
.csd-settings { padding: 8px 12px; width: 320px; box-sizing: border-box; }
.csd-member-popup { width: 220px; }
.csd-member-popup.csd-with-qualifiers { width: 300px; }
.csd-member-popup.csd-with-constraints { width: 340px; }
.csd-with-constraints .csd-qualifier-row { grid-template-columns: minmax(0, 2fr) minmax(0, 3fr) auto; margin-bottom: 4px; }
.csd-with-constraints > small { display: block; margin-top: 4px; }
.csd-qualifier-row { display: grid; grid-template-columns: minmax(0, 1fr) minmax(0, 1fr) auto; gap: 4px; align-items: center; }
.csd-settings .csd-qualifier-row button, .csd-settings .csd-qualifier-add { background: none; color: inherit; padding: 2px 6px; }
.csd-settings .csd-qualifier-add { align-self: flex-start; }
.csd-add-member { cursor: pointer; opacity: 0; transition: opacity 0.1s; }
.csd-box:hover .csd-add-member, .csd-box.csd-selected .csd-add-member { opacity: 1; }
.csd-dragging .csd-add-member, .csd-greyed .csd-add-member, .csd-placing .csd-add-member { display: none; }
.csd-connect circle { fill: var(--csd-accent); stroke: var(--csd-bg); stroke-width: 1.5; cursor: crosshair; opacity: 0; transition: opacity 0.1s; }
.csd-box:hover .csd-connect circle, .csd-box.csd-selected .csd-connect circle { opacity: 1; }
.csd-link { stroke: var(--csd-accent); stroke-width: 1.5; stroke-dasharray: 4 3; pointer-events: none; }
.csd-link-target { fill: none; stroke: var(--csd-accent); stroke-width: 1.5; pointer-events: none; }
.csd-marquee { fill: var(--csd-accent); fill-opacity: 0.08; stroke: var(--csd-accent); stroke-width: 1; stroke-dasharray: 4 3; pointer-events: none; }
.csd-connect-menu { display: flex; gap: 4px; padding: 4px; }
.csd-connect-menu button { display: flex; align-items: center; justify-content: center; width: 56px; height: 28px; padding: 0; background: transparent; color: var(--csd-fg, currentColor); border: 1px solid transparent; border-radius: 3px; cursor: pointer; }
.csd-connect-menu button:hover, .csd-connect-menu button:focus-visible { border-color: var(--csd-accent); outline: none; }
.csd-connect-menu svg { stroke: currentColor; fill: none; stroke-width: 1.3; }
.csd-connect-menu .csd-filled-shape { fill: currentColor; }
.csd-add-member circle { fill: var(--csd-bg); stroke: var(--csd-accent); stroke-width: 1.2; }
.csd-add-member path { stroke: var(--csd-accent); stroke-width: 1.4; fill: none; }
.csd-add-member:hover circle { fill: var(--csd-accent); }
.csd-add-member:hover path { stroke: var(--csd-bg); }
.csd-member-form { width: 320px; }
.csd-member-form > .csd-settings-buttons { position: sticky; bottom: -8px; padding: 6px 0 8px; margin-bottom: -8px; background: inherit; }
.csd-member-form .csd-type-picker { display: flex; flex-direction: column; gap: 4px; }
.csd-member-flags { display: flex; gap: 12px; margin: 4px 0; }
.csd-parameter { display: flex; gap: 4px; align-items: flex-start; margin-bottom: 4px; }
.csd-parameter input { width: 90px; }
.csd-member-preview { display: block; margin: 8px 0 4px; padding: 4px 6px; border-radius: 3px; background: var(--csd-hover, rgba(127,127,127,0.12)); white-space: pre-wrap; word-break: break-all; }
.csd-form-error { color: var(--vscode-errorForeground, #d33); min-height: 1em; margin-bottom: 4px; }
.csd-settings-heading { font-weight: 600; margin-bottom: 8px; }
.csd-settings-row { display: flex; flex-direction: column; gap: 2px; margin-bottom: 8px; }
.csd-settings input:not([type]), .csd-settings select, .csd-settings textarea { font: inherit; box-sizing: border-box; width: 100%;
  background: var(--vscode-input-background, var(--csd-box)); color: var(--vscode-input-foreground, var(--csd-fg));
  border: 1px solid var(--vscode-input-border, var(--csd-line)); }
.csd-settings fieldset { border: 1px solid var(--vscode-input-border, var(--csd-line)); margin: 0 0 8px; padding: 4px 8px; display: flex; flex-direction: column; gap: 2px; }
.csd-settings small { opacity: 0.75; }
.csd-settings-check { display: flex; align-items: center; gap: 4px; }
.csd-settings-buttons { display: flex; gap: 8px; justify-content: flex-end; }
.csd-settings button { font: inherit; padding: 2px 12px; border: 1px solid var(--vscode-button-border, transparent);
  background: var(--vscode-button-secondaryBackground, var(--csd-box)); color: var(--vscode-button-secondaryForeground, var(--csd-fg)); }
.csd-settings button:first-child { background: var(--vscode-button-background, var(--csd-accent)); color: var(--vscode-button-foreground, #fff); }
.csd-palette { position: absolute; left: 8px; top: 8px; z-index: 5; display: flex; gap: 2px; padding: 2px;
  background: var(--vscode-editorWidget-background, var(--csd-box)); border: 1px solid var(--vscode-editorWidget-border, var(--csd-line));
  border-radius: 4px; box-shadow: 0 1px 4px rgba(0,0,0,0.2); }
.csd-palette[hidden] { display: none; }
.csd-palette button { height: 24px; padding: 0 8px; font: 12px sans-serif; white-space: nowrap;
  background: transparent; color: var(--csd-fg); border: 1px solid transparent; border-radius: 3px; cursor: pointer; }
.csd-palette button:hover, .csd-palette button:focus-visible { border-color: var(--csd-accent); outline: none; }
.csd-palette button[aria-pressed="true"] { background: var(--vscode-toolbar-activeBackground, rgba(127,127,127,0.25)); border-color: var(--csd-accent); }
.csd-other-kinds { min-width: 140px; }
.csd-other-kinds .csd-menu-item { display: block; width: 100%; text-align: left; font: inherit; color: inherit; background: transparent; border: none; }
.csd-other-kinds .csd-menu-item:focus-visible { outline: none; background: var(--vscode-menu-selectionBackground, var(--csd-accent)); color: var(--vscode-menu-selectionForeground, #fff); }
.csd-placing, .csd-placing .csd-diagram * { cursor: crosshair !important; }
.csd-menu-separator { height: 1px; margin: 4px 0; background: var(--vscode-menu-separatorBackground, var(--csd-line)); }
`;
