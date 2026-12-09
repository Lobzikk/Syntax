const page = document.body.dataset.page || "documents";
const app = document.querySelector("#app");
const selectedFileKey = "syntax-selected-file";
const currentPathKey = "syntax-current-path";
let currentPath = sessionStorage.getItem(currentPathKey) || "/";
let files = [];
let directories = [];
let tags = [];
let selectedFile = null;
let graph = { nodes: [], edges: [] };
let graphSelection = null;
let graphScale = 1;
const graphPositions = new Map();

const navigation = [
  ["Документы", "index.html", "documents"],
  ["Поиск", "search.html", "search"],
  ["Граф", "graph.html", "graph"],
  ["Администрирование", "admin.html", "admin"],
  ["Настройки", "settings.html", "settings"],
];

function escapeHtml(value = "") {
  return String(value).replace(/[&<>"']/g, (char) => ({
    "&": "&amp;",
    "<": "&lt;",
    ">": "&gt;",
    '"': "&quot;",
    "'": "&#39;",
  })[char]);
}

async function api(method, payload = {}) {
  const bridge = window.parent?.syntaxApi;
  if (!bridge) throw new Error("Связь с MAUI ещё не готова. Перезапустите приложение.");
  return bridge.call(method, payload);
}

function notice(message, isError = false) {
  let element = document.querySelector(".toast");
  if (!element) {
    element = document.createElement("div");
    element.className = "toast";
    element.setAttribute("role", "status");
    document.body.append(element);
  }
  element.textContent = message;
  element.classList.toggle("error", isError);
  element.classList.add("show");
  window.setTimeout(() => element.classList.remove("show"), 3500);
}

function reportError(error) {
  console.error(error);
  notice(error?.message || "Не удалось выполнить запрос к серверу.", true);
}

function fileTitle(file) {
  return (file?.name || "").replace(/\.[^.]+$/, "") || "Без названия";
}

function fileExtension(file) {
  return file?.name?.match(/\.[^.]+$/)?.[0] || ".html";
}

function pathParent(path) {
  const trimmed = path.replace(/\/+$/, "");
  const lastSlash = trimmed.lastIndexOf("/");
  return lastSlash <= 0 ? "/" : `${trimmed.slice(0, lastSlash)}/`;
}

function directoryPaths(graphData) {
  const paths = new Set(["/"]);
  for (const node of graphData.nodes) {
    let path = pathParent(node.fullPath);
    while (!paths.has(path)) {
      paths.add(path);
      path = pathParent(path);
    }
  }
  return [...paths].sort((a, b) => a.localeCompare(b, "ru"));
}

function pathJoin(parent, child) {
  return `${parent.endsWith("/") ? parent : `${parent}/`}${child}/`;
}

function header() {
  const links = navigation.map(([label, href, key]) => `
    <a class="${page === key ? "active" : ""}" href="${href}">${label}</a>
  `).join("");
  return `
    <header class="topbar">
      <a class="brand" href="index.html"><img src="../../pictures/Logo.png" alt=""><span>Syntax</span></a>
      <nav class="nav" aria-label="Основная навигация">${links}</nav>
      <span class="api-indicator" id="api-indicator">Сервер</span>
    </header>`;
}

function loadingPage(title) {
  app.innerHTML = `<div class="frame">${header()}<main class="admin-main"><h1 class="page-title">${title}</h1><p class="muted">Загрузка данных с сервера…</p></main></div>`;
}

async function refreshApiStatus() {
  const indicator = document.querySelector("#api-indicator");
  if (!indicator) return;
  try {
    const info = await api("api.info");
    await api("tags.list");
    indicator.textContent = "Сервер подключён";
    indicator.classList.add("online");
    indicator.title = info.baseAddress || "";
  } catch {
    indicator.textContent = "Нет связи";
    indicator.classList.add("offline");
  }
}

async function loadCurrentDirectory() {
  const result = await api("files.cd", { path: currentPath });
  currentPath = result.path || currentPath;
  sessionStorage.setItem(currentPathKey, currentPath);
  const path = currentPath;
  const [listedFiles, listedTags, graphData] = await Promise.all([
    api("files.list", { path }),
    api("tags.list"),
    api("graph.get"),
  ]);
  const taggedFiles = await Promise.all((listedFiles.length ? listedTags : []).map(async (tag) => {
    const matches = await api("files.search", { path, tags: [tag.name] });
    return [tag.name, new Set(matches.map((file) => file.id))];
  }));
  const tagIds = new Map(taggedFiles);
  if (currentPath !== path) return;
  files = listedFiles;
  graph = graphData;
  directories = directoryPaths(graph).filter((directory) => directory !== path && pathParent(directory) === path);
  files.forEach((file) => {
    file.tags = listedTags.filter((tag) => tagIds.get(tag.name)?.has(file.id)).map((tag) => tag.name);
  });
}

function directoryNavigation() {
  const pathParts = currentPath.split("/").filter(Boolean);
  const crumbs = [`<button class="breadcrumb" data-path="/">Документы</button>`];
  let partial = "/";
  pathParts.forEach((part) => {
    partial = pathJoin(partial, part);
    crumbs.push(`<span class="breadcrumb-separator">/</span><button class="breadcrumb" data-path="${escapeHtml(partial)}">${escapeHtml(part)}</button>`);
  });
  return `<div class="breadcrumbs">${crumbs.join("")}</div>`;
}

function renderDirectoryList() {
  const parent = currentPath === "/" ? null : pathParent(currentPath);
  return `
    ${parent ? `<button class="tree-item" data-path="${escapeHtml(parent)}">↑ На уровень выше</button>` : ""}
    ${directories.map((path) => `
      <button class="tree-item directory-open" data-path="${escapeHtml(path)}">
        <span aria-hidden="true">▸</span>${escapeHtml(path.split("/").at(-2))}
      </button>
    `).join("")}
    ${files.map((file) => `
      <button class="tree-item file-item ${selectedFile?.id === file.id ? "selected" : ""}" data-open-file="${file.id}">
        <span aria-hidden="true">▤</span>${escapeHtml(fileTitle(file))}
      </button>
    `).join("")}
    ${!files.length && !directories.length ? `<p class="empty-state">В этой папке пока нет файлов.</p>` : ""}`;
}

function safeDocumentHtml(html) {
  const template = document.createElement("template");
  template.innerHTML = html || "";
  const allowed = new Set(["DIV", "P", "BR", "H1", "H2", "H3", "UL", "OL", "LI", "B", "STRONG", "I", "EM", "A", "BLOCKQUOTE"]);
  const cleanNode = (node) => {
    [...node.childNodes].forEach((child) => {
      if (child.nodeType !== Node.ELEMENT_NODE) return;
      if (child.namespaceURI !== "http://www.w3.org/1999/xhtml" || ["SCRIPT", "STYLE", "IFRAME", "TEMPLATE"].includes(child.tagName)) {
        child.remove();
        return;
      }
      cleanNode(child);
      if (!allowed.has(child.tagName)) {
        child.replaceWith(...child.childNodes);
        return;
      }
      [...child.attributes].forEach((attribute) => {
        if (child.tagName !== "A" || attribute.name !== "href" || !/^https?:|^mailto:/i.test(attribute.value)) {
          child.removeAttribute(attribute.name);
        }
      });
    });
  };
  cleanNode(template.content);
  return template.innerHTML;
}

function encodeText(text) {
  return encodeBytes(new TextEncoder().encode(text || "\n"));
}

function encodeBytes(bytes) {
  let binary = "";
  for (let offset = 0; offset < bytes.length; offset += 0x8000) {
    binary += String.fromCharCode(...bytes.subarray(offset, offset + 0x8000));
  }
  return btoa(binary);
}

function decodeText(base64) {
  const binary = atob(base64);
  const bytes = Uint8Array.from(binary, (char) => char.charCodeAt(0));
  return new TextDecoder().decode(bytes);
}

async function selectFile(fileId) {
  const file = files.find((item) => item.id === Number(fileId));
  if (!file) return;
  const content = /\.html?$/i.test(file.name)
    ? safeDocumentHtml(decodeText(await api("files.download", { id: file.id })))
    : null;
  selectedFile = { ...file, content };
  sessionStorage.setItem(selectedFileKey, String(file.id));
  await renderDocuments();
}

async function renderDocuments() {
  const linkedIds = new Set((graph.edges || []).filter((edge) => edge.from === selectedFile?.id || edge.to === selectedFile?.id)
    .map((edge) => edge.from === selectedFile?.id ? edge.to : edge.from));
  app.innerHTML = `
    <div class="frame">
      ${header()}
      <div class="document-layout">
        <aside class="side file-sidebar">
          <div class="sidebar-heading"><p class="eyebrow">Файлы сервера</p><button class="icon-button" data-action="new-directory" title="Открыть папку">＋</button></div>
          <div class="file-tree">${renderDirectoryList()}</div>
          <button class="btn primary wide" data-action="new-doc">+ Новый документ</button>
          <button class="btn wide" data-action="pick-file">Загрузить файл</button>
          <input type="file" id="file-upload" hidden>
        </aside>
        <main class="center editor-center">
          ${directoryNavigation()}
          <article class="doc-card">
            ${selectedFile?.content != null ? `
              <div class="doc-heading">
                <label class="title-label" for="document-title">Название документа</label>
                <input id="document-title" class="title-input" aria-label="Название документа" value="${escapeHtml(fileTitle(selectedFile))}">
                <span class="saved" aria-live="polite"></span>
                <button class="btn primary" data-action="save-document">Сохранить</button>
              </div>
              <div class="document-location">
                <span>Папка: ${escapeHtml(currentPath)}</span>
                <button class="btn" data-action="delete-document">Удалить файл</button>
              </div>
              <div class="toolbar" aria-label="Форматирование">
                <button type="button" data-format="bold" title="Жирный"><b>Ж</b></button>
                <button type="button" data-format="italic" title="Курсив"><i>К</i></button>
                <button type="button" data-format="formatBlock" data-value="h2">Заголовок</button>
                <button type="button" data-format="insertUnorderedList">Список</button>
              </div>
              <div class="doc-copy" contenteditable="true" data-field="content" aria-label="Текст документа">${selectedFile.content}</div>
            ` : selectedFile ? `
              <div class="empty-document">
                <h1>${escapeHtml(selectedFile.name)}</h1>
                <button class="btn primary" data-action="download-file">Скачать файл</button>
                <button class="btn" data-action="delete-document">Удалить файл</button>
              </div>
            ` : `<div class="empty-document"><h1>Документы</h1><p>Выберите файл слева или создайте документ.</p></div>`}
          </article>
        </main>
        <aside class="side right file-details">
          <section><p class="eyebrow">Теги</p><div class="tag-list">${(selectedFile?.tags || []).map((tag) =>
            `<button class="tag removable-tag" data-remove-tag="${escapeHtml(tag)}">${escapeHtml(tag)} ×</button>`
          ).join("")}</div>${selectedFile ? `<button class="btn" data-action="add-tag">+ Добавить тег</button>` : ""}</section>
          <section><p class="eyebrow">Связанные файлы</p><div class="connection-list" id="file-connections"></div>${selectedFile ? `<div class="connection-controls"><select class="input" id="link-file-select" aria-label="Выбрать файл для связи"><option value="">Выберите файл…</option>${graph.nodes.filter((node) => node.id !== selectedFile.id && !linkedIds.has(node.id)).map((node) => `<option value="${node.id}">${escapeHtml(node.fullPath)}</option>`).join("")}</select><button class="btn" data-action="link-file">Связать файлы</button></div>` : ""}</section>
          <section><p class="eyebrow">О файле</p>${selectedFile ? `<p class="muted">${escapeHtml(selectedFile.name)}</p><p class="muted">${formatSize(selectedFile.size)}</p>` : ""}</section>
        </aside>
      </div>
    </div>`;

  if (!selectedFile) return;
  try {
    const allNodes = new Map((graph.nodes || []).map((node) => [node.id, node.fullPath.split("/").filter(Boolean).at(-1) || ""]));
    const linkedMarkup = [...linkedIds].map((id) => `
      <div class="connection-row"><button class="text-link" data-linked-file="${id}">${escapeHtml((allNodes.get(id) || "").replace(/\.[^.]+$/, ""))}</button><button class="icon-button" data-unlink-file="${id}" aria-label="Убрать связь" title="Убрать связь">×</button></div>
    `).join("");
    app.querySelector("#file-connections").innerHTML = linkedMarkup || `<p class="muted">Связей пока нет.</p>`;
  } catch (error) {
    reportError(error);
  }
}

function formatSize(bytes = 0) {
  if (bytes < 1024) return `${bytes} Б`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} КБ`;
  return `${(bytes / 1024 / 1024).toFixed(1)} МБ`;
}

async function saveDocument() {
  if (!selectedFile) return;
  const title = app.querySelector("#document-title").value.trim();
  validateTitle(title);

  const newName = `${title}${fileExtension(selectedFile)}`;
  const content = safeDocumentHtml(app.querySelector(".doc-copy").innerHTML);
  if (newName !== selectedFile.name) {
    await requireAvailableName(newName);
    const graphData = await api("graph.get");
    const hasLinks = (graphData.edges || []).some((edge) => edge.from === selectedFile.id || edge.to === selectedFile.id);
    if (hasLinks) {
      throw new Error("Переименование недоступно для документов со связями.");
    }
  }
  const uploaded = await api("files.upload", {
    name: newName,
    path: currentPath,
    tags: selectedFile.tags || [],
    contentBase64: encodeText(content),
  });

  if (uploaded.id !== selectedFile.id) {
    await api("files.delete", { id: selectedFile.id });
  }

  selectedFile = { ...uploaded, tags: selectedFile.tags || [], content };
  sessionStorage.setItem(selectedFileKey, String(uploaded.id));
  await loadCurrentDirectory();
  selectedFile = { ...files.find((item) => item.id === uploaded.id), content };
  await renderDocuments();
  notice("Документ сохранён на сервере.");
}

function validateTitle(title) {
  if (!title || /[\\/]/.test(title)) {
    throw new Error("Введите название документа без косых черт.");
  }
}

async function requireAvailableName(name) {
  const currentFiles = await api("files.list", { path: currentPath });
  if (currentFiles.some((file) => file.name === name)) {
    throw new Error("В этой папке уже есть файл с таким названием.");
  }
}

async function createDocument() {
  const title = window.prompt("Название документа:")?.trim();
  if (!title) return;
  validateTitle(title);
  const name = `${title}.html`;
  await requireAvailableName(name);
  const created = await api("files.upload", {
    name,
    path: currentPath,
    tags: [],
    contentBase64: encodeText("<p></p>"),
  });
  await loadCurrentDirectory();
  await selectFile(created.id);
  notice("Документ создан на сервере.");
}

async function uploadLocalFile(file) {
  const path = currentPath;
  validateTitle(file.name);
  if (!file.size) throw new Error("Выберите непустой файл.");
  if (file.size >= 100 * 1024 * 1024) throw new Error("Файл должен быть меньше 100 МБ.");
  await requireAvailableName(file.name);
  const bytes = new Uint8Array(await file.arrayBuffer());
  const created = await api("files.upload", {
    name: file.name,
    path,
    tags: [],
    contentBase64: encodeBytes(bytes),
  });
  if (currentPath === path) {
    await loadCurrentDirectory();
    await selectFile(created.id);
  }
  notice("Файл загружен.");
}

async function createDirectory() {
  const name = window.prompt("Название папки:")?.trim();
  if (!name) return;
  if (/[\\/]/.test(name) || name === "." || name === "..") {
    throw new Error("Название папки не должно содержать слеши.");
  }
  const nextPath = pathJoin(currentPath, name);
  currentPath = nextPath;
  sessionStorage.setItem(currentPathKey, currentPath);
  sessionStorage.removeItem(selectedFileKey);
  await loadCurrentDirectory();
  selectedFile = null;
  await renderDocuments();
  notice("Папка выбрана. Она появится в списке после сохранения первого файла.");
}

async function deleteCurrentFile() {
  if (!selectedFile || !window.confirm(`Удалить «${fileTitle(selectedFile)}» с сервера?`)) return;
  await api("files.delete", { id: selectedFile.id });
  sessionStorage.removeItem(selectedFileKey);
  selectedFile = null;
  await loadCurrentDirectory();
  await renderDocuments();
  notice("Файл удалён.");
}

async function downloadFile(file) {
  const base64 = await api("files.download", { id: file.id });
  const bytes = Uint8Array.from(atob(base64), (char) => char.charCodeAt(0));
  const url = URL.createObjectURL(new Blob([bytes]));
  const link = document.createElement("a");
  link.href = url;
  link.download = file.name;
  link.click();
  window.setTimeout(() => URL.revokeObjectURL(url), 1000);
}

async function linkSelectedFile() {
  if (!selectedFile) return;
  const linkedId = Number(app.querySelector("#link-file-select").value);
  if (!linkedId) throw new Error("Выберите файл для связи.");
  await api("files.link.add", { id: selectedFile.id, linkedId });
  await loadCurrentDirectory();
  selectedFile = { ...files.find((file) => file.id === selectedFile.id), content: selectedFile.content };
  await renderDocuments();
  notice("Связь между файлами создана.");
}

async function unlinkSelectedFile(linkedId) {
  if (!selectedFile) return;
  await api("files.link.remove", { id: selectedFile.id, linkedId: Number(linkedId) });
  await loadCurrentDirectory();
  selectedFile = { ...files.find((file) => file.id === selectedFile.id), content: selectedFile.content };
  await renderDocuments();
  notice("Связь между файлами удалена.");
}

async function updateFileTags(nextTags) {
  if (!selectedFile) return;
  const fileId = selectedFile.id;
  const content = selectedFile.content;
  await api("files.tags", { id: fileId, tags: nextTags });
  await loadCurrentDirectory();
  selectedFile = { ...files.find((file) => file.id === fileId), content };
  await renderDocuments();
  notice("Теги файла сохранены.");
}

async function addTagToFile() {
  const name = window.prompt("Название тега:")?.trim();
  if (!name) return;
  await api("tags.create", { name, color: "#a4511e" });
  await updateFileTags([...new Set([...(selectedFile.tags || []), name])]);
}

async function renderSearch() {
  loadingPage("Поиск");
  const [allTags, graphData] = await Promise.all([api("tags.list"), api("graph.get")]);
  const paths = directoryPaths(graphData);
  const pathOptions = [
    `<option value="">Все папки</option>`,
    ...paths.map((path) => `<option value="${escapeHtml(path)}">${escapeHtml(path)}</option>`),
  ].join("");
  app.innerHTML = `
    <div class="frame">
      ${header()}
      <div class="workspace">
        <aside class="side">
          <section><p class="eyebrow">Теги</p><div class="search-tags">${allTags.map((tag) => `
            <button class="tag search-tag" data-search-tag="${escapeHtml(tag.name)}">${escapeHtml(tag.name)}</button>
          `).join("")}</div></section>
          <section><label class="eyebrow" for="directory-filter">Папка</label><select class="input" id="directory-filter">${pathOptions}</select></section>
        </aside>
        <main class="center">
          <label class="eyebrow" for="query">Поиск по названию</label>
          <input id="query" class="input search-input" autocomplete="off">
          <p class="muted" id="result-count" aria-live="polite"></p>
          <div id="results"></div>
        </main>
      </div>
    </div>`;

  let selectedTags = [];
  let searchVersion = 0;
  const runSearch = async () => {
    const version = ++searchVersion;
    const folder = app.querySelector("#directory-filter").value;
    const query = app.querySelector("#query").value.trim();
    const results = (await Promise.all((folder ? [folder] : paths).map((path) =>
      api("files.search", { path, query, tags: selectedTags })
    ))).flat();
    if (version !== searchVersion) return;
    app.querySelector("#result-count").textContent = `${results.length} файлов`;
    app.querySelector("#results").innerHTML = results.length ? results.map((file) => `
      <article class="card result-card">
        <button class="text-link result-title" data-open-search-result="${file.id}" data-file-path="${escapeHtml(file.path)}">${escapeHtml(fileTitle(file))}</button>
        <p class="muted">${escapeHtml(file.path)}${escapeHtml(file.name)}</p>
        <p>${formatSize(file.size)}</p>
      </article>
    `).join("") : `<p class="empty-state">Совпадений нет.</p>`;
  };
  const debounceSearch = debounce(() => runSearch().catch(reportError), 250);
  app.querySelector("#query").addEventListener("input", debounceSearch);
  app.querySelector("#directory-filter").addEventListener("change", () => runSearch().catch(reportError));
  app.querySelectorAll("[data-search-tag]").forEach((button) => {
    button.addEventListener("click", () => {
      const { searchTag } = button.dataset;
      selectedTags = selectedTags.includes(searchTag)
        ? selectedTags.filter((tag) => tag !== searchTag)
        : [...selectedTags, searchTag];
      button.classList.toggle("selected", selectedTags.includes(searchTag));
      runSearch().catch(reportError);
    });
  });
  await runSearch();
}

function debounce(callback, delay) {
  let timer;
  return (...args) => {
    clearTimeout(timer);
    timer = setTimeout(() => callback(...args), delay);
  };
}

async function openSearchResult(fileId, path) {
  currentPath = path || "/";
  sessionStorage.setItem(currentPathKey, currentPath);
  sessionStorage.setItem(selectedFileKey, String(fileId));
  location.href = "index.html";
}

async function renderGraph() {
  loadingPage("Граф документов");
  graph = await api("graph.get");
  if (!graphSelection || !graph.nodes.some((node) => node.id === graphSelection)) graphSelection = null;
  app.innerHTML = `
    <div class="frame">
      ${header()}
      <div class="workspace">
        <main class="center graph-main">
          <div class="graphbar">
            <select class="input" id="graph-center" aria-label="Выбрать документ">
              <option value="">Все документы</option>
              ${graph.nodes.map((node) => `<option value="${node.id}" ${node.id === graphSelection ? "selected" : ""}>${escapeHtml(fileTitle({ name: node.fullPath.split("/").at(-1) }))}</option>`).join("")}
            </select>
            <button class="btn" data-action="zoom-in" aria-label="Увеличить">+</button>
            <button class="btn" data-action="zoom-out" aria-label="Уменьшить">−</button>
            <button class="btn" data-action="zoom-reset">Сбросить</button>
            <span class="spacer"></span>
          </div>
          <div class="graph-area card">
            ${graph.nodes.length ? `<svg class="graph-svg" aria-label="Граф документов"></svg>` : `<p class="empty-state">На сервере пока нет документов.</p>`}
          </div>
        </main>
        <aside class="side right graph-details">
          <p class="eyebrow">Выбранный документ</p>
          <div id="graph-selection"></div>
          <div class="connection-list" id="graph-links-list"></div>
          <button class="btn primary wide" data-action="open-graph-file" ${graphSelection === null ? "disabled" : ""}>Открыть документ</button>
          <p class="eyebrow legend-title">Легенда</p><div class="legend"><span class="legend-dot"></span> Документ <span class="legend-line"></span> Связь</div>
        </aside>
      </div>
    </div>`;

  app.querySelector("#graph-center").addEventListener("change", (event) => {
    selectGraphNode(event.target.value ? Number(event.target.value) : null);
  });
  drawGraph();
}

function selectGraphNode(id) {
  graphSelection = id;
  app.querySelector("#graph-center").value = id ?? "";
  app.querySelector('[data-action="open-graph-file"]').disabled = id === null;
  drawGraph();
}

function drawGraph() {
  const svg = app.querySelector(".graph-svg");
  if (!svg) return;
  const bounds = svg.parentElement.getBoundingClientRect();
  const width = Math.max(bounds.width, 500);
  const height = Math.max(bounds.height, 400);
  const centerX = width / 2;
  const centerY = height / 2;
  const visible = graphSelection === null
    ? graph.nodes
    : graph.nodes.filter((node) => node.id === graphSelection || graph.edges.some((edge) =>
        (edge.from === graphSelection && edge.to === node.id) || (edge.to === graphSelection && edge.from === node.id)));
  const radius = Math.max(100, Math.min(width, height) * 0.34);
  const points = new Map(visible.map((node, index) => {
    const angle = Math.PI * 2 * index / Math.max(visible.length, 1) - Math.PI / 2;
    const saved = graphPositions.get(node.id);
    return [node.id, saved || { x: visible.length === 1 ? centerX : centerX + Math.cos(angle) * radius, y: visible.length === 1 ? centerY : centerY + Math.sin(angle) * radius }];
  }));
  svg.setAttribute("viewBox", `0 0 ${width} ${height}`);
  svg.innerHTML = `<g class="graph-content" transform="translate(${centerX} ${centerY}) scale(${graphScale}) translate(${-centerX} ${-centerY})">
    ${graph.edges.filter((edge) => points.has(edge.from) && points.has(edge.to)).map((edge) => {
      const from = points.get(edge.from); const to = points.get(edge.to);
      return `<line class="graph-edge" data-from="${edge.from}" data-to="${edge.to}" x1="${from.x}" y1="${from.y}" x2="${to.x}" y2="${to.y}"></line>`;
    }).join("")}
    ${visible.map((node) => {
      const point = points.get(node.id);
      const title = node.fullPath.split("/").filter(Boolean).at(-1) || "";
      return `<g class="graph-node ${node.id === graphSelection ? "active" : ""}" data-node="${node.id}" transform="translate(${point.x} ${point.y})" tabindex="0" role="button"><circle r="${node.id === graphSelection ? 34 : 26}"></circle><text y="52" text-anchor="middle">${escapeHtml(title.replace(/\.[^.]+$/, ""))}</text></g>`;
    }).join("")}
  </g>`;

  svg.querySelectorAll(".graph-node").forEach((node) => {
    node.addEventListener("click", () => {
      if (node.dataset.dragged !== "true") selectGraphNode(Number(node.dataset.node));
    });
    node.addEventListener("keydown", (event) => {
      if (event.key === "Enter" || event.key === " ") {
        event.preventDefault();
        selectGraphNode(Number(node.dataset.node));
      }
    });
    node.addEventListener("pointerdown", (event) => dragGraphNode(event, node, svg));
  });

  const selectedNode = graph.nodes.find((node) => node.id === graphSelection);
  app.querySelector("#graph-selection").innerHTML = selectedNode
    ? `<h3>${escapeHtml(selectedNode.fullPath.split("/").filter(Boolean).at(-1))}</h3><p class="muted">${escapeHtml(selectedNode.fullPath)}</p>`
    : `<p class="muted">Выберите узел на графе.</p>`;
  const links = selectedNode
    ? graph.edges.filter((edge) => edge.from === selectedNode.id || edge.to === selectedNode.id).map((edge) => {
        const linkedId = edge.from === selectedNode.id ? edge.to : edge.from;
        const linkedNode = graph.nodes.find((node) => node.id === linkedId);
        return `<div class="connection-row"><span>${escapeHtml(linkedNode?.fullPath.split("/").filter(Boolean).at(-1) || "")}</span></div>`;
      }).join("")
    : "";
  app.querySelector("#graph-links-list").innerHTML = links;
}

function dragGraphNode(event, node, svg) {
  if (event.button !== 0) return;
  node.dataset.dragged = "false";
  node.setPointerCapture(event.pointerId);
  const startX = event.clientX;
  const startY = event.clientY;
  const initial = node.transform.baseVal.consolidate().matrix;
  const startNodeX = initial.e;
  const startNodeY = initial.f;
  const matrix = node.parentElement.getScreenCTM().inverse();
  const start = new DOMPoint(startX, startY).matrixTransform(matrix);
  const nodeId = node.dataset.node;
  const edges = svg.querySelectorAll(`[data-from="${nodeId}"], [data-to="${nodeId}"]`);
  const move = (moveEvent) => {
    if (node.dataset.dragged === "false" && Math.hypot(moveEvent.clientX - startX, moveEvent.clientY - startY) < 4) return;
    node.dataset.dragged = "true";
    const position = new DOMPoint(moveEvent.clientX, moveEvent.clientY).matrixTransform(matrix);
    const x = startNodeX + position.x - start.x;
    const y = startNodeY + position.y - start.y;
    node.setAttribute("transform", `translate(${x} ${y})`);
    graphPositions.set(Number(nodeId), { x, y });
    for (const edge of edges) {
      const end = edge.dataset.from === nodeId ? 1 : 2;
      edge.setAttribute(`x${end}`, x);
      edge.setAttribute(`y${end}`, y);
    }
  };
  const finish = () => {
    svg.removeEventListener("pointermove", move);
    svg.removeEventListener("pointerup", finish);
    svg.removeEventListener("pointercancel", finish);
  };
  svg.addEventListener("pointermove", move);
  svg.addEventListener("pointerup", finish);
  svg.addEventListener("pointercancel", finish);
}

async function renderAdmin() {
  loadingPage("Администрирование");
  tags = await api("tags.list");
  app.innerHTML = `
    <div class="frame">
      ${header()}
      <main class="admin-main">
        <div class="admin-head"><h1 class="page-title">Теги сервера</h1><button class="btn primary" data-action="new-tag">+ Создать тег</button></div>
        <details class="settings-card card">
          <summary>Изменить список тегов</summary>
          <p>Один тег на строку. Удалённые из списка теги снимаются со всех файлов.</p>
          <textarea class="input" id="tag-names" rows="6" aria-label="Список тегов">${escapeHtml(tags.map((tag) => tag.name).join("\n"))}</textarea>
          <button class="btn" data-action="replace-tags">Сохранить список</button>
        </details>
        <div class="tag-admin-list">${tags.map((tag) => `
          <div class="tag-admin-row"><span class="tag" style="background:${escapeHtml(tag.color || "#f7e8dc")}">${escapeHtml(tag.name)}</span><button class="btn" data-delete-tag="${escapeHtml(tag.name)}">Удалить</button></div>
        `).join("")}</div>
        ${tags.length ? "" : `<p class="empty-state">На сервере пока нет тегов.</p>`}
        <p class="muted admin-api-note">Управление пользователями, входом и резервными копиями пока отсутствует в API сервера.</p>
      </main>
    </div>`;
}

async function replaceTags() {
  const names = [...new Set(app.querySelector("#tag-names").value.split(/\r?\n/).map((name) => name.trim()).filter(Boolean))];
  const latest = await api("tags.list");
  if (JSON.stringify(latest) !== JSON.stringify(tags)) {
    await renderAdmin();
    throw new Error("Список тегов изменился. Проверьте обновлённый список.");
  }
  const removed = latest.filter((tag) => !names.includes(tag.name));
  if (removed.length && !window.confirm(`Удалить теги со всех файлов?\n${removed.map((tag) => tag.name).join(", ")}`)) return;
  await api("tags.replace", { names });
  await renderAdmin();
  notice("Список тегов сохранён.");
}

async function renderSettings() {
  loadingPage("Настройки");
  const info = await api("api.info");
  app.innerHTML = `
    <div class="frame">
      ${header()}
      <main class="admin-main">
        <h1 class="page-title">Настройки</h1>
        <section class="card settings-card">
          <p class="eyebrow">Подключение</p>
          <p>Адрес API задаётся в MAUI через переменную среды <code>SYNTAX_API_BASE_URL</code>.</p>
          <p class="muted">Текущий адрес: ${escapeHtml(info.baseAddress)}</p>
          <button class="btn primary" data-action="check-api">Проверить подключение</button>
        </section>
      </main>
    </div>`;
}

function renderLogin() {
  app.innerHTML = `
    <div class="frame">
      ${header()}
      <main class="login-screen">
        <section class="login-brand"><img src="../../pictures/Logo.png" alt="Логотип Syntax"><h1>Syntax</h1></section>
        <section class="login-form-area"><div class="login-card"><h2>Вход</h2><p>В API сервера пока нет метода авторизации.</p><a class="btn primary wide" href="index.html">Перейти к документам</a></div></section>
      </main>
    </div>`;
}

async function openGraphFile() {
  if (graphSelection === null) return;
  const node = graph.nodes.find((item) => item.id === graphSelection);
  if (!node) return;
  currentPath = pathParent(node.fullPath);
  sessionStorage.setItem(currentPathKey, currentPath);
  sessionStorage.setItem(selectedFileKey, String(node.id));
  location.href = "index.html";
}

async function handleClick(event) {
  const pathButton = event.target.closest("[data-path]");
  if (pathButton) {
    currentPath = pathButton.dataset.path;
    sessionStorage.setItem(currentPathKey, currentPath);
    sessionStorage.removeItem(selectedFileKey);
    selectedFile = null;
    await loadCurrentDirectory();
    return renderDocuments();
  }

  const openButton = event.target.closest("[data-open-file]");
  if (openButton) return selectFile(openButton.dataset.openFile);

  const searchResult = event.target.closest("[data-open-search-result]");
  if (searchResult) return openSearchResult(searchResult.dataset.openSearchResult, searchResult.dataset.filePath);

  const linkedButton = event.target.closest("[data-linked-file]");
  if (linkedButton) {
    const node = (await api("graph.get")).nodes.find((item) => item.id === Number(linkedButton.dataset.linkedFile));
    if (node) {
      currentPath = pathParent(node.fullPath);
      sessionStorage.setItem(currentPathKey, currentPath);
      sessionStorage.setItem(selectedFileKey, String(node.id));
      location.href = "index.html";
    }
    return;
  }

  const unlinkButton = event.target.closest("[data-unlink-file]");
  if (unlinkButton) return unlinkSelectedFile(unlinkButton.dataset.unlinkFile);

  const deleteTag = event.target.closest("[data-delete-tag]");
  if (deleteTag) {
    if (!window.confirm(`Удалить тег «${deleteTag.dataset.deleteTag}» на сервере?`)) return;
    await api("tags.delete", { name: deleteTag.dataset.deleteTag });
    return renderAdmin();
  }

  const removeTag = event.target.closest("[data-remove-tag]");
  if (removeTag && selectedFile) {
    return updateFileTags(selectedFile.tags.filter((tag) => tag !== removeTag.dataset.removeTag));
  }

  const searchTag = event.target.closest("[data-search-tag]");
  if (searchTag) return;

  const format = event.target.closest("[data-format]");
  if (format && app.querySelector(".doc-copy")) {
    app.querySelector(".doc-copy").focus();
    document.execCommand(format.dataset.format, false, format.dataset.value || null);
    return;
  }

  const action = event.target.closest("[data-action]")?.dataset.action;
  switch (action) {
    case "new-doc": return createDocument();
    case "pick-file": return app.querySelector("#file-upload").click();
    case "new-directory": return createDirectory();
    case "save-document": return saveDocument();
    case "delete-document": return deleteCurrentFile();
    case "add-tag": return addTagToFile();
    case "download-file": return selectedFile && downloadFile(selectedFile);
    case "retry": return loadPage();
    case "link-file": return linkSelectedFile();
    case "zoom-in": graphScale = Math.min(2.5, graphScale + 0.15); return drawGraph();
    case "zoom-out": graphScale = Math.max(0.5, graphScale - 0.15); return drawGraph();
    case "zoom-reset": graphScale = 1; return drawGraph();
    case "open-graph-file": return openGraphFile();
    case "new-tag": {
      const name = window.prompt("Название тега:")?.trim();
      if (!name) return;
      await api("tags.create", { name, color: "#a4511e" });
      return renderAdmin();
    }
    case "replace-tags": return replaceTags();
    case "check-api": {
      await api("tags.list");
      return notice("Подключение к API работает.");
    }
  }
}

function attachEvents() {
  app.addEventListener("click", (event) => {
    handleClick(event).catch(reportError);
  });
  app.addEventListener("change", (event) => {
    if (event.target.id !== "file-upload") return;
    const [file] = event.target.files;
    event.target.value = "";
    if (file) uploadLocalFile(file).catch(reportError);
  });
  app.addEventListener("input", (event) => {
    if (event.target.matches(".doc-copy")) {
      const saved = app.querySelector(".saved");
      if (saved) saved.textContent = "Есть несохранённые изменения";
    }
  });
}

async function loadPage() {
  try {
    if (page === "documents") {
      await loadCurrentDirectory();
      const selectedId = Number(sessionStorage.getItem(selectedFileKey));
      if (files.some((file) => file.id === selectedId)) {
        await selectFile(selectedId);
      } else {
        selectedFile = null;
        await renderDocuments();
      }
    } else if (page === "search") {
      await renderSearch();
    } else if (page === "graph") {
      await renderGraph();
    } else if (page === "admin") {
      await renderAdmin();
    } else if (page === "settings") {
      await renderSettings();
    } else {
      renderLogin();
    }
  } catch (error) {
    app.innerHTML = `<div class="frame">${header()}<main class="admin-main"><h1 class="page-title">Не удалось загрузить данные</h1><p>${escapeHtml(error.message)}</p><p class="muted">Проверьте, что Server запущен и адрес в настройках MAUI указан правильно.</p><button class="btn primary" data-action="retry">Повторить</button></main></div>`;
  }
  void refreshApiStatus();
}

attachEvents();
void loadPage();
