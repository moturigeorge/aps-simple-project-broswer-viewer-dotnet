console.log('main.js loading...');

// Dropdown Management
function setupDropdowns() {
    // Admin dropdown
    const adminBtn = document.getElementById('adminBtn');
    const adminMenu = document.getElementById('adminMenu');
    if (adminBtn) {
        adminBtn.addEventListener('click', (e) => {
            e.stopPropagation();
            adminMenu.style.display = adminMenu.style.display === 'none' ? 'block' : 'none';
            hubMenu.style.display = 'none';
            projectMenu.style.display = 'none';
        });
    }

    // Hub dropdown
    const hubBtn = document.getElementById('hubBtn');
    const hubMenu = document.getElementById('hubMenu');
    if (hubBtn) {
        hubBtn.addEventListener('click', (e) => {
            e.stopPropagation();
            hubMenu.style.display = hubMenu.style.display === 'none' ? 'block' : 'none';
            adminMenu.style.display = 'none';
            projectMenu.style.display = 'none';
        });
    }

    // Project dropdown
    const projectBtn = document.getElementById('projectBtn');
    const projectMenu = document.getElementById('projectMenu');
    if (projectBtn) {
        projectBtn.addEventListener('click', (e) => {
            e.stopPropagation();
            projectMenu.style.display = projectMenu.style.display === 'none' ? 'block' : 'none';
            adminMenu.style.display = 'none';
            hubMenu.style.display = 'none';
        });
    }

    // Close dropdowns when clicking outside
    document.addEventListener('click', () => {
        adminMenu.style.display = 'none';
        hubMenu.style.display = 'none';
        projectMenu.style.display = 'none';
    });
}

// Navigation
async function showNavSection(sectionId) {
    // Hide all sections
    document.querySelectorAll('.content-section').forEach(el => {
        el.classList.remove('active');
    });
    // Show selected section
    const section = document.getElementById(sectionId);
    if (section) {
        section.classList.add('active');
    }
    // Update active nav item
    document.querySelectorAll('.nav-item').forEach(el => {
        el.classList.remove('active');
    });
    const activeItem = document.querySelector(`[data-action="${sectionId.replace('Section', '')}"]`);
    if (activeItem) {
        activeItem.classList.add('active');
    }

    // Load data for the section if needed
    if (currentProject) {
        if (sectionId === 'issuesSection' && typeof loadIssues === 'function') await loadIssues();
        else if (sectionId === 'formsSection' && typeof loadForms === 'function') await loadForms();
        else if (sectionId === 'reviewsSection' && typeof loadReviews === 'function') await loadReviews();
        else if (sectionId === 'sheetsSection' && typeof loadSheets === 'function') await loadSheets();
        else if (sectionId === 'usersSection' && typeof loadUsers === 'function') await loadUsers();
    } else {
        if (sectionId === 'parametersSection' && typeof loadParameters === 'function') await loadParameters();
        else if (sectionId === 'webhooksSection' && typeof loadWebhookConfig === 'function') await loadWebhookConfig();
        else if (sectionId === 'bucketsSection' && typeof loadBuckets === 'function') await loadBuckets();
    }
}

function setupNavigation() {
    document.querySelectorAll('.nav-item').forEach(item => {
        item.addEventListener('click', (e) => {
            e.preventDefault();
            const action = item.dataset.action;
            showNavSection(action + 'Section');
        });
    });

}

async function populateHubDropdown() {
    try {
        const response = await fetch('/api/datamanagement/hubs', { credentials: 'include' });
        if (!response.ok) throw new Error('Failed to load hubs');
        const hubs = await response.json();

        const hubMenu = document.getElementById('hubMenu');
        hubMenu.innerHTML = '';

        hubs.forEach(hub => {
            const a = document.createElement('a');
            a.textContent = hub.name;
            a.href = '#';
            a.onclick = (e) => {
                e.preventDefault();
                selectHub(hub);
                document.getElementById('hubMenu').style.display = 'none';
            };
            hubMenu.appendChild(a);
        });
    } catch (error) {
        console.error('Error loading hubs:', error);
    }
}

async function selectHub(hub, skipShowProjects) {
    currentHub = hub;
    document.getElementById('hubBtn').textContent = hub.name + ' ▼';

    // Load projects for this hub
    try {
        const response = await fetch(`/api/datamanagement/hubs/${hub.id}/projects`, { credentials: 'include' });
        if (!response.ok) throw new Error('Failed to load projects');
        const data = await response.json();
        const projects = data.items || data;

        const projectsList = document.getElementById('projectsList');
        projectsList.innerHTML = '';

        projects.forEach(project => {
            const li = document.createElement('li');
            li.className = 'items-list-item';
            li.innerHTML = `<strong>${project.name}</strong>`;
            li.addEventListener('click', () => selectProject(project));
            projectsList.appendChild(li);
        });

        // Load hub-level data (parameters, webhooks, buckets)
        try {
            await loadParameters();
        } catch (e) {
            console.error('Failed to load parameters:', e);
        }

        // Show projects section (unless caller says to skip)
        if (!skipShowProjects) {
            showNavSection('projectsSection');
        }
    } catch (error) {
        console.error('Error loading projects:', error);
    }
}

async function selectProject(project) {
    currentProject = project;
    document.getElementById('projectBtn').textContent = project.name + ' ▼';
    document.getElementById('projectDropdownContainer').style.display = 'block';

    // Show project navigation items
    document.getElementById('hubNavItems').style.display = 'none';
    document.getElementById('projectNavItems').style.display = 'block';

    // Load folders
    await loadFolders(currentHub.id, project.id);
    showNavSection('foldersSection');
}

function backToHub() {
    currentProject = null;
    document.getElementById('projectBtn').textContent = 'Select Project ▼';
    document.getElementById('projectDropdownContainer').style.display = 'none';

    // Show hub navigation items
    document.getElementById('hubNavItems').style.display = 'block';
    document.getElementById('projectNavItems').style.display = 'none';

    // Show projects section
    showNavSection('projectsSection');
}

// Viewer functions
async function getAccessToken(callback) {
    try {
        const resp = await fetch('/api/auth/token', { credentials: 'include' });
        if (!resp.ok) throw new Error(await resp.text());
        const { access_token, expires_in } = await resp.json();
        callback(access_token, expires_in);
    } catch (err) {
        alert('Could not obtain access token. See the console for more details.');
        console.error(err);
    }
}

function initViewer(container) {
    return new Promise(function (resolve, reject) {
        Autodesk.Viewing.Initializer({ env: 'AutodeskProduction', getAccessToken }, function () {
            const config = { extensions: ['Autodesk.DocumentBrowser'] };
            const viewer = new Autodesk.Viewing.GuiViewer3D(container, config);
            viewer.start();
            viewer.setTheme('light-theme');
            resolve(viewer);
        });
    });
}

function loadModel(viewer, urn) {
    return new Promise(function (resolve, reject) {
        function onDocumentLoadSuccess(doc) {
            console.log('Document loaded successfully:', doc);
            var root = doc.getRoot();
            var viewable = root.getDefaultGeometry();
            if (!viewable) {
                // Some translations (notably Revit) don't flag a default geometry.
                // Fall back to the first 3D geometry, then any geometry.
                var geoms = root.search({ type: 'geometry', role: '3d' });
                if (!geoms || geoms.length === 0) {
                    geoms = root.search({ type: 'geometry' });
                }
                if (geoms && geoms.length > 0) {
                    viewable = geoms[0];
                    console.log('Using fallback viewable:', viewable.getModelName ? viewable.getModelName() : viewable);
                }
            }
            if (!viewable) {
                reject(new Error('No viewable geometry found. The model may still be translating, or has no 2D/3D views.'));
                return;
            }
            viewer.loadDocumentNode(doc, viewable).then(
                function() {
                    console.log('Model loaded in viewer');
                    resolve();
                },
                function(error) {
                    console.error('Error loading model node:', error);
                    reject(error);
                }
            );
        }
        function onDocumentLoadFailure(code, message, errors) {
            console.error('Document load failed:', code, message, errors);
            reject({ code: code, message: message, errors: errors });
        }

        console.log('Loading model with URN:', urn);
        viewer.setLightPreset(0);

        // Ensure URN starts with 'urn:'
        var docUrn = urn.startsWith('urn:') ? urn : ('urn:' + urn);
        console.log('Full document URN:', docUrn);

        Autodesk.Viewing.Document.load(docUrn, onDocumentLoadSuccess, onDocumentLoadFailure);
    });
}

console.log('main.js viewer functions loaded');

let viewer;
let currentHub = null;
let currentProject = null;
let currentFolder = null;
let issueTypesCache = [];
let pollTimer = null;

// Initialize app on load
document.addEventListener('DOMContentLoaded', async () => {
    try {
        console.log('DOMContentLoaded fired');
        const profile = await getProfile();
        console.log('Auth check - profile result:', profile);
        if (profile) {
            console.log('User is logged in, showing app screen');
            showAppScreen();
            await initializeApp();
        } else {
            console.log('User not logged in, showing login screen');
            showLoginScreen();
        }
    } catch (error) {
        console.error('Error in DOMContentLoaded:', error);
        if (document.cookie.includes('internal_token')) {
            showAppScreen();
            await initializeApp();
        }
    }
});

// UI State Management
function showLoginScreen() {
    document.getElementById('loginScreen').style.display = 'flex';
    document.getElementById('appScreen').style.display = 'none';
}

function showAppScreen() {
    document.getElementById('loginScreen').style.display = 'none';
    document.getElementById('appScreen').style.display = 'flex';
}

function showPanel(name) {
    // Switch to viewer in new layout
    if (name === 'viewer') {
        // Hide all content sections
        document.querySelectorAll('.content-section').forEach(el => el.classList.remove('active'));
        // Show viewer section
        document.getElementById('viewerSection').classList.add('active');
    } else {
        // Legacy function for compatibility
        showNavSection(name + 'Section');
    }
}

// Authentication
async function getProfile() {
    try {
        const response = await fetch('/api/auth/profile', { credentials: 'include' });
        console.log('Profile response status:', response.status);
        if (response.ok) {
            const profile = await response.json();
            console.log('Profile loaded:', profile);
            return profile;
        }
    } catch (error) {
        console.error('Error fetching profile:', error);
    }
    return null;
}

// Initialize Application
async function initializeApp() {
    viewer = await initViewer(document.getElementById('preview'));
    setupDropdowns();
    setupNavigation();
    await populateHubDropdown();
    setupEventListeners();
    document.getElementById('signoutBtn').style.display = 'block';
    // Show projects section on load
    showNavSection('projectsSection');
}

// Switch the main content area between the Files (project) panel and the Viewer.
function showPanel(name) {
    if (name === 'viewer') {
        // Hide all content sections
        document.querySelectorAll('.content-section').forEach(el => el.classList.remove('active'));
        // Show viewer section
        const viewerSection = document.getElementById('viewerSection');
        if (viewerSection) viewerSection.classList.add('active');
        // Resize viewer after section becomes visible
        if (viewer && typeof viewer.resize === 'function') {
            setTimeout(() => viewer.resize(), 0);
        }
    } else {
        // For non-viewer panels, show the corresponding section
        document.querySelectorAll('.content-section').forEach(el => el.classList.remove('active'));
        const section = document.getElementById(name + 'Section');
        if (section) section.classList.add('active');
    }
}

// Null-safe event binding: a single missing element (e.g. from a stale cached
// index.html) must not abort the whole app initialization.
function on(id, event, handler) {
    const el = document.getElementById(id);
    if (el) {
        el.addEventListener(event, handler);
    } else {
        console.warn(`setupEventListeners: #${id} not found (try a hard refresh to clear cached HTML)`);
    }
}

function setupEventListeners() {
    on('signoutBtn', 'click', logout);
    on('backToFilesBtn', 'click', () => showNavSection('foldersSection'));
    on('backToHubBtn', 'click', backToHub);
    on('createBucketBtn', 'click', openCreateBucketModal);
    on('createReviewBtn', 'click', openCreateReviewModal);
    on('cancelBucketBtn', 'click', closeCreateBucketModal);
    on('confirmBucketBtn', 'click', confirmCreateBucket);

    // Issues
    on('newIssueBtn', 'click', () => openIssueModal(null));
    on('cancelIssueBtn', 'click', closeIssueModal);
    on('confirmIssueBtn', 'click', confirmIssue);

    // Webhooks
    on('registerHooksBtn', 'click', registerWebhooks);

    // ACC Modules
    document.querySelectorAll('.acc-tab').forEach(btn => {
        btn.addEventListener('click', () => loadAccModule(btn.dataset.module));
    });
    on('cancelAddUserBtn', 'click', closeAddUserModal);
    on('confirmAddUserBtn', 'click', confirmAddUser);
    on('cancelReviewBtn', 'click', closeCreateReviewModal);
    on('confirmReviewBtn', 'click', confirmCreateReview);
    on('addUserEmail', 'input', syncAddUserPayload);

    // Upload to Folder Modal
    on('cancelUploadBtn', 'click', closeUploadFolderModal);
    on('confirmUploadBtn', 'click', confirmUploadToFolder);

    // Create Subfolder Modal
    on('cancelSubfolderBtn', 'click', closeCreateSubfolderModal);
    on('confirmSubfolderBtn', 'click', confirmCreateSubfolder);

    // AI Assistant Chat
    on('aiChatToggle', 'click', toggleAiChat);
    on('aiChatClose', 'click', closeAiChat);
    on('aiChatSend', 'click', sendAiMessage);
    on('aiChatInput', 'keypress', (e) => {
        if (e.key === 'Enter') sendAiMessage();
    });
}

// ===== Pagination (classic Prev/Next) =================================
// Backend list endpoints return { items: [...], next: "<opaque token>|null" }.
// The token is sent back as ?cursor=; we keep a stack of tokens for Prev.

function pagedUrl(base, cursor, limit) {
    const sep = base.includes('?') ? '&' : '?';
    let u = `${base}${sep}limit=${limit || 50}`;
    if (cursor !== null && cursor !== undefined && cursor !== '') {
        u += `&cursor=${encodeURIComponent(cursor)}`;
    }
    return u;
}

async function fetchPageJson(base, cursor) {
    const resp = await fetch(pagedUrl(base, cursor), { credentials: 'include' });
    const text = await resp.text();
    if (!resp.ok) {
        let msg = text;
        try { msg = JSON.parse(text).error || text; } catch (e) { /* keep raw */ }
        throw new Error(msg);
    }
    const json = text ? JSON.parse(text) : {};
    return { items: json.items || [], next: json.next != null ? String(json.next) : null };
}

// Attaches Prev/Next paging to a <ul>. fetchPage(cursor)->{items,next};
// renderItems(items, ul) appends the item nodes.
function attachPagination(ul, fetchPage, renderItems) {
    const state = { tokens: [null], idx: 0, next: null, loading: false };
    ul._pager = state;

    async function load() {
        if (state.loading) return;
        state.loading = true;
        ul.innerHTML = '<li class="pager-status">Loading…</li>';
        try {
            const { items, next } = await fetchPage(state.tokens[state.idx]);
            state.next = next;
            ul.innerHTML = '';
            if (!items || items.length === 0) {
                const li = document.createElement('li');
                li.className = 'pager-status';
                li.textContent = state.idx === 0 ? 'No items.' : 'No more items.';
                ul.appendChild(li);
            } else {
                renderItems(items, ul);
            }
            appendControls();
        } catch (e) {
            ul.innerHTML = `<li class="pager-status pager-error">${escapeHtml(e.message)}</li>`;
            console.error(e);
        } finally {
            state.loading = false;
        }
    }

    function appendControls() {
        const hasPrev = state.idx > 0;
        const hasNext = state.next != null;
        if (!hasPrev && !hasNext) return;
        const li = document.createElement('li');
        li.className = 'pager';
        li.innerHTML = `
            <button class="pager-btn pager-prev" ${hasPrev ? '' : 'disabled'}>‹ Prev</button>
            <span class="pager-page">Page ${state.idx + 1}</span>
            <button class="pager-btn pager-next" ${hasNext ? '' : 'disabled'}>Next ›</button>`;
        li.querySelector('.pager-prev').addEventListener('click', (e) => {
            e.stopPropagation();
            if (state.idx > 0) { state.idx--; load(); }
        });
        li.querySelector('.pager-next').addEventListener('click', (e) => {
            e.stopPropagation();
            if (state.next != null) {
                if (state.idx + 1 >= state.tokens.length) state.tokens.push(state.next);
                else state.tokens[state.idx + 1] = state.next;
                state.idx++;
                load();
            }
        });
        ul.appendChild(li);
    }

    load();
}

// Project Browser - Tree View
async function loadHubs() {
    try {
        const response = await fetch('/api/datamanagement/hubs', { credentials: 'include' });
        if (!response.ok) throw new Error(await response.text());

        const hubs = await response.json();
        const hubsTree = document.getElementById('hubsTree');
        hubsTree.innerHTML = '';

        hubs.forEach(hub => {
            const hubLi = document.createElement('li');
            const hubItem = document.createElement('div');
            hubItem.className = 'tree-item';
            hubItem.innerHTML = `
                <span class="expand-icon">▶</span>
                <span class="tree-item-name">${hub.name}</span>
            `;

            const projectsUl = document.createElement('ul');
            projectsUl.className = 'tree-children';

            hubItem.addEventListener('click', (e) => {
                e.stopPropagation();
                toggleHubExpand(hubItem, projectsUl, hub.id);
            });

            hubLi.appendChild(hubItem);
            hubLi.appendChild(projectsUl);
            hubsTree.appendChild(hubLi);
        });
    } catch (error) {
        showError('Failed to load hubs: ' + error.message);
        console.error(error);
    }
}

function toggleHubExpand(hubItem, projectsUl, hubId) {
    const expandIcon = hubItem.querySelector('.expand-icon');

    if (projectsUl.classList.contains('visible')) {
        projectsUl.classList.remove('visible');
        expandIcon.classList.remove('expanded');
    } else {
        projectsUl.classList.add('visible');
        expandIcon.classList.add('expanded');
        if (projectsUl.children.length === 0) {
            loadProjects(hubId, projectsUl);
        }
    }
}

function loadProjects(hubId, projectsUl) {
    attachPagination(
        projectsUl,
        (cursor) => fetchPageJson(`/api/datamanagement/hubs/${hubId}/projects`, cursor),
        (projects, ul) => {
            projects.forEach(project => {
                const projectLi = document.createElement('li');
                const projectItem = document.createElement('div');
                projectItem.className = 'tree-item';
                projectItem.innerHTML = `
                    <span class="expand-icon hidden">▶</span>
                    <span class="tree-item-name">${escapeHtml(project.name)}</span>
                `;
                projectItem.addEventListener('click', (e) => {
                    e.stopPropagation();
                    openProjectPanel(project, hubId);
                });
                projectLi.appendChild(projectItem);
                ul.appendChild(projectLi);
            });
        }
    );
}

// Project Panel
async function openProjectPanel(project, hubId) {
    currentHub = { id: hubId };
    currentProject = project;

    // Reveal the project content and hide the "select a project" empty state.
    const emptyState = document.getElementById('projectEmptyState');
    if (emptyState) emptyState.style.display = 'none';
    const projectContent = document.getElementById('projectContent');
    if (projectContent) projectContent.style.display = 'block';
    const projectNameEl = document.getElementById('projectName');
    if (projectNameEl) projectNameEl.textContent = project.name;
    showNavSection('foldersSection');

    issueTypesCache = [];
    // Each loader is independent — one failure (or a missing element from stale
    // cached HTML) must not stop the others from running.
    for (const load of [
        () => loadFolders(hubId, project.id),
        loadBuckets,
        loadIssues,
        loadWebhookConfig,
        loadHooks,
        loadWebhookEvents
    ]) {
        try { await load(); } catch (e) { console.error('Panel loader failed:', e); }
    }
}

function backToViewer() {
    showPanel('viewer');
}

// Folders in Project Panel
async function loadFolders(hubId, projectId) {
    try {
        const response = await fetch(`/api/datamanagement/hubs/${hubId}/projects/${projectId}/folders`, { credentials: 'include' });
        if (!response.ok) throw new Error(await response.text());

        const data = await response.json();
        const folders = data.items || data;
        const foldersList = document.getElementById('foldersList');
        if (!foldersList) return;
        foldersList.innerHTML = '';

        folders.forEach(folder => {
            const folderLi = document.createElement('li');
            const folderItem = document.createElement('div');
            folderItem.className = 'tree-item';
            folderItem.innerHTML = `
                <span class="expand-icon">▶</span>
                <span class="tree-item-name">${folder.name}</span>
                <button class="btn-upload-folder" title="Upload file to folder">↑</button>
                <button class="btn-create-subfolder" title="Create subfolder">+</button>
            `;

            const filesUl = document.createElement('ul');
            filesUl.className = 'tree-children';

            folderItem.addEventListener('click', (e) => {
                e.preventDefault();
                e.stopPropagation();
                // Ignore clicks on buttons
                if (e.target.tagName === 'BUTTON') return;
                toggleFolderExpand(folderItem, filesUl, folder.id);
            });

            folderItem.querySelector('.btn-upload-folder').addEventListener('click', (e) => {
                e.preventDefault();
                e.stopPropagation();
                openUploadFolderModal(folder.id);
            });

            folderItem.querySelector('.btn-create-subfolder').addEventListener('click', (e) => {
                e.preventDefault();
                e.stopPropagation();
                openCreateSubfolderModal(folder.id);
            });

            folderLi.appendChild(folderItem);
            folderLi.appendChild(filesUl);
            foldersList.appendChild(folderLi);
        });
    } catch (error) {
        showError('Failed to load folders: ' + error.message);
        console.error(error);
    }
}

function toggleFolderExpand(folderItem, filesUl, folderId) {
    const expandIcon = folderItem.querySelector('.expand-icon');

    if (filesUl.classList.contains('visible')) {
        filesUl.classList.remove('visible');
        expandIcon.classList.remove('expanded');
    } else {
        filesUl.classList.add('visible');
        expandIcon.classList.add('expanded');
        currentFolder = folderId;
        if (filesUl.children.length === 0) {
            loadFolderContents(folderId, filesUl);
        }
    }
}

function loadFolderContents(folderId, filesUl) {
    attachPagination(
        filesUl,
        (cursor) => fetchPageJson(`/api/datamanagement/projects/${currentProject.id}/folders/${folderId}/contents`, cursor),
        (items, ul) => {
            items.forEach(item => {
                const itemLi = document.createElement('li');
                const itemElement = document.createElement('div');
                itemElement.className = 'tree-item';

                const isFolder = item.type === 'folders';
                const expandIcon = isFolder ? '<span class="expand-icon">▶</span>' : '<span class="expand-icon hidden">▶</span>';
                const folderButtons = isFolder ? `
                    <button class="btn-upload-folder" title="Upload file to folder">↑</button>
                    <button class="btn-create-subfolder" title="Create subfolder">+</button>
                ` : `
                    <button class="btn-view-file" title="View in model">👁</button>
                    <button class="btn-create-issue" title="Create issue">⚠️</button>
                    <button class="btn-create-review-file" title="Create review">✅</button>
                `;
                itemElement.innerHTML = `
                    ${expandIcon}
                    <span class="tree-item-name">${escapeHtml(item.name)}</span>
                    ${folderButtons}
                `;

                if (isFolder) {
                    const subItemsUl = document.createElement('ul');
                    subItemsUl.className = 'tree-children';
                    itemElement.addEventListener('click', (e) => {
                        e.preventDefault();
                        e.stopPropagation();
                        if (e.target.tagName === 'BUTTON') return;
                        toggleFolderExpand(itemElement, subItemsUl, item.id);
                    });
                    itemElement.querySelector('.btn-upload-folder')?.addEventListener('click', (e) => {
                        e.preventDefault();
                        e.stopPropagation();
                        openUploadFolderModal(item.id);
                    });
                    itemElement.querySelector('.btn-create-subfolder')?.addEventListener('click', (e) => {
                        e.preventDefault();
                        e.stopPropagation();
                        openCreateSubfolderModal(item.id);
                    });
                    itemLi.appendChild(itemElement);
                    itemLi.appendChild(subItemsUl);
                } else {
                    itemElement.addEventListener('click', async (e) => {
                        e.preventDefault();
                        e.stopPropagation();
                        await loadItemVersions(item.id);
                    });
                    itemElement.querySelector('.btn-view-file')?.addEventListener('click', async (e) => {
                        e.preventDefault();
                        e.stopPropagation();
                        await loadItemVersions(item.id);
                    });
                    itemElement.querySelector('.btn-create-issue')?.addEventListener('click', (e) => {
                        e.preventDefault();
                        e.stopPropagation();
                        openIssueModal(null);
                    });
                    itemElement.querySelector('.btn-create-review-file')?.addEventListener('click', async (e) => {
                        e.preventDefault();
                        e.stopPropagation();
                        await openCreateReviewFromFile(item);
                    });
                    itemLi.appendChild(itemElement);
                }
                ul.appendChild(itemLi);
            });
        }
    );
}

async function loadItemVersions(itemId) {
    try {
        const response = await fetch(`/api/datamanagement/projects/${currentProject.id}/items/${itemId}/versions`, { credentials: 'include' });
        if (!response.ok) throw new Error(await response.text());

        const jsonResponse = await response.json();
        const versions = Array.isArray(jsonResponse) ? jsonResponse : (jsonResponse.items || jsonResponse.data || []);

        if (versions.length === 0) {
            showNotification('Item has no versions yet');
            setTimeout(clearNotification, 2000);
            return;
        }

        const latestVersion = versions[0];
        console.log('Complete version data:', JSON.stringify(latestVersion, null, 2));
        await loadModelFromVersion(latestVersion);
    } catch (error) {
        showError('Failed to load versions: ' + error.message);
        console.error(error);
    }
}

// URL-safe base64 encode, matching the APS viewer's expected URN format.
// (standard base64 with + -> -, / -> _, and '=' padding stripped)
function base64UrlSafeEncode(str) {
    // Use encodeURIComponent/unescape trick so unicode/high chars in the URN
    // are encoded correctly before btoa.
    return btoa(unescape(encodeURIComponent(str)))
        .replace(/\+/g, '-')
        .replace(/\//g, '_')
        .replace(/=/g, '');
}

// Data Management files (ACC / BIM 360) are automatically translated by the
// platform, so we can view them directly - no OSS upload, no manual translation.
// We simply URL-safe base64 encode the version's `id` (the full version URN,
// including the ?version=N suffix) and load it, exactly like aps-hubs-browser.
// Data Management version → view. version.id is the full version URN.
function loadModelFromVersion(version) {
    const urn = base64UrlSafeEncode(version.id);
    console.log('Loading Data Management version:', version.id, '→', urn);
    window.location.hash = urn;
    ensureAndView(urn);
}

// ===== Unified translate / poll / view =================================
// Given a base64 URN, checks the Model Derivative manifest and decides what to do:
// success → view; inprogress → wait & poll; failed → error (+ retranslate);
// n/a (not translated) → start a translation job, then poll.
async function ensureAndView(urn, opts) {
    opts = opts || {};
    showPanel('viewer');
    try {
        const resp = await fetch(`/api/models/${urn}/status`, { credentials: 'include' });
        if (!resp.ok) throw new Error(await resp.text());
        const status = await resp.json();
        const s = (status.status || '').toLowerCase();

        if (s === 'success' || s === 'complete' || s === 'completed') {
            showLoadingOverlay();
            await loadModel(viewer, urn);
            hideLoadingOverlay();
        } else if (s === 'inprogress' || s === 'pending') {
            showNotification(`Translating model… ${status.progress || ''}<br><small>Checking again in 5s. You can dismiss this.</small>`);
            pollTimer = setTimeout(() => ensureAndView(urn, opts), 5000);
        } else if (s === 'failed') {
            showTranslationFailed(urn, status.messages);
        } else {
            // 'n/a' — no manifest yet.
            if (opts.translationRequested) {
                showNotification('Waiting for translation to start…<br><small>Checking again in 5s.</small>');
                pollTimer = setTimeout(() => ensureAndView(urn, opts), 5000);
            } else {
                showNotification('Model is not translated. Starting translation…');
                await postTranslate(urn);
                pollTimer = setTimeout(() => ensureAndView(urn, { translationRequested: true }), 5000);
            }
        }
    } catch (error) {
        console.error('Model load error:', error);
        showError('Failed to load model: ' + (error.message || JSON.stringify(error)));
    }
}

async function postTranslate(urn) {
    const resp = await fetch(`/api/models/${urn}/translate`, { method: 'POST', credentials: 'include' });
    const text = await resp.text();
    if (!resp.ok) {
        let msg = text;
        try { msg = JSON.parse(text).error || text; } catch (e) { /* keep raw */ }
        throw new Error(msg);
    }
}

function showTranslationFailed(urn, messages) {
    const msgs = (messages || []).map(m =>
        `<li>${escapeHtml(typeof m === 'string' ? m : JSON.stringify(m))}</li>`).join('');
    showNotification(
        `<strong style="color:#d32f2f;">Translation failed</strong>` +
        `<ul>${msgs}</ul>` +
        `<button id="retranslateBtn" class="btn-primary">Translate again</button>`
    );
    const btn = document.getElementById('retranslateBtn');
    if (btn) btn.addEventListener('click', async () => {
        try {
            showNotification('Restarting translation…');
            await postTranslate(urn);
            pollTimer = setTimeout(() => ensureAndView(urn, { translationRequested: true }), 5000);
        } catch (e) {
            showError('Failed to start translation: ' + e.message);
        }
    });
}

// Buckets Management
function loadBuckets() {
    const bucketsList = document.getElementById('bucketsList');
    if (!bucketsList) return;
    attachPagination(
        bucketsList,
        (cursor) => fetchPageJson('/api/buckets', cursor),
        (buckets, ul) => {
            buckets.forEach(bucket => {
                const bucketLi = document.createElement('li');
                bucketLi.className = 'bucket-item';
                bucketLi.innerHTML = `
                    <div class="bucket-row">
                        <span class="expand-icon">▶</span>
                        <span class="bucket-name">${escapeHtml(bucket.bucketKey)}</span>
                        <div class="bucket-actions">
                            <button class="btn-primary btn-upload">Upload</button>
                            <button class="btn-danger btn-delete">Delete</button>
                        </div>
                    </div>
                    <ul class="tree-children bucket-objects"></ul>
                `;
                const expandIcon = bucketLi.querySelector('.expand-icon');
                const objectsUl = bucketLi.querySelector('.bucket-objects');
                const bucketRow = bucketLi.querySelector('.bucket-row');

                bucketRow.addEventListener('click', (e) => {
                    if (e.target.tagName === 'BUTTON') return;
                    toggleBucketExpand(bucket.bucketKey, expandIcon, objectsUl);
                });
                bucketLi.querySelector('.btn-upload').addEventListener('click', (e) => {
                    e.stopPropagation();
                    uploadToBucket(bucket.bucketKey, expandIcon, objectsUl);
                });
                bucketLi.querySelector('.btn-delete').addEventListener('click', (e) => {
                    e.stopPropagation();
                    deleteBucket(bucket.bucketKey);
                });
                ul.appendChild(bucketLi);
            });
        }
    );
}

function toggleBucketExpand(bucketKey, expandIcon, objectsUl) {
    if (objectsUl.classList.contains('visible')) {
        objectsUl.classList.remove('visible');
        expandIcon.classList.remove('expanded');
    } else {
        objectsUl.classList.add('visible');
        expandIcon.classList.add('expanded');
        if (!objectsUl._pager) loadBucketObjects(bucketKey, objectsUl);
    }
}

function loadBucketObjects(bucketKey, objectsUl) {
    attachPagination(
        objectsUl,
        (cursor) => fetchPageJson(`/api/buckets/${encodeURIComponent(bucketKey)}/objects`, cursor),
        (objects, ul) => {
            objects.forEach(obj => {
                const itemLi = document.createElement('li');
                const itemDiv = document.createElement('div');
                itemDiv.className = 'tree-item';
                itemDiv.innerHTML = `
                    <span class="expand-icon hidden">▶</span>
                    <span class="tree-item-name">${escapeHtml(obj.name)}</span>
                `;
                itemDiv.addEventListener('click', (e) => {
                    e.stopPropagation();
                    loadModelFromUrn(obj.urn);
                });
                itemLi.appendChild(itemDiv);
                ul.appendChild(itemLi);
            });
        }
    );
}

function uploadToBucket(bucketKey, expandIcon, objectsUl) {
    const input = document.createElement('input');
    input.type = 'file';
    input.style.display = 'none';
    document.body.appendChild(input);

    input.addEventListener('change', async () => {
        const file = input.files[0];
        document.body.removeChild(input);
        if (!file) return;

        const data = new FormData();
        data.append('model-file', file);

        // Compressed archives need the name of the root design file inside them.
        if (file.name.toLowerCase().endsWith('.zip')) {
            const entrypoint = prompt('Archive detected. Enter the root design filename inside the zip (e.g. house.rvt):');
            if (entrypoint) data.append('model-zip-entrypoint', entrypoint);
        }

        try {
            showNotification(`Uploading ${file.name}…`);
            const resp = await fetch(`/api/buckets/${encodeURIComponent(bucketKey)}/objects`, {
                method: 'POST',
                credentials: 'include',
                body: data
            });
            if (!resp.ok) {
                const err = await resp.json().catch(() => ({ error: resp.statusText }));
                throw new Error(err.error || 'Upload failed');
            }
            const result = await resp.json();

            // Make sure the bucket is expanded and refresh its object list.
            if (!objectsUl.classList.contains('visible')) {
                objectsUl.classList.add('visible');
                expandIcon.classList.add('expanded');
            }
            await loadBucketObjects(bucketKey, objectsUl);

            // Poll translation and load once ready.
            showNotification(`Translating ${file.name}…`);
            await loadModelFromUrn(result.urn);
        } catch (error) {
            showError('Upload failed: ' + error.message);
            console.error(error);
        }
    });

    input.click();
}

// Poll Model Derivative translation status for an OSS object URN, then view it.
// OSS object → view (same unified translate/poll/view flow as DM).
function loadModelFromUrn(urn) {
    ensureAndView(urn);
}

function openCreateBucketModal() {
    document.getElementById('createBucketModal').style.display = 'flex';
    document.getElementById('bucketNameInput').focus();
}

function closeCreateBucketModal() {
    document.getElementById('createBucketModal').style.display = 'none';
    document.getElementById('bucketNameInput').value = '';
}

async function confirmCreateBucket() {
    const bucketName = document.getElementById('bucketNameInput').value.trim().toLowerCase();
    if (!bucketName) {
        showError('Please enter a bucket name');
        return;
    }

    try {
        showNotification('Creating bucket…');
        const resp = await fetch('/api/buckets', {
            method: 'POST',
            credentials: 'include',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ bucketKey: bucketName, policyKey: 'temporary' })
        });
        if (!resp.ok) {
            const err = await resp.json().catch(() => ({ error: resp.statusText }));
            throw new Error(err.error || 'Failed to create bucket');
        }
        closeCreateBucketModal();
        await loadBuckets();
        showNotification('Bucket created successfully!');
        setTimeout(clearNotification, 2000);
    } catch (error) {
        showError('Failed to create bucket: ' + error.message + ' (bucket keys are globally unique, lowercase, 3–128 chars)');
    }
}

async function deleteBucket(bucketKey) {
    if (!confirm(`Delete bucket "${bucketKey}" and all its objects? This cannot be undone.`)) return;

    try {
        showNotification('Deleting bucket…');
        const resp = await fetch(`/api/buckets/${encodeURIComponent(bucketKey)}`, {
            method: 'DELETE',
            credentials: 'include'
        });
        if (!resp.ok) throw new Error(await resp.text());
        await loadBuckets();
        showNotification('Bucket deleted.');
        setTimeout(clearNotification, 2000);
    } catch (error) {
        showError('Failed to delete bucket: ' + error.message);
    }
}

function logout() {
    window.location.href = '/api/auth/logout';
}

// Notifications
function showNotification(message) {
    const overlay = document.getElementById('overlay');
    overlay.innerHTML = `<div class="notification"><button class="notif-close" title="Dismiss">×</button><div class="notif-body">${message}</div></div>`;
    overlay.style.display = 'flex';
    const closeBtn = overlay.querySelector('.notif-close');
    if (closeBtn) closeBtn.addEventListener('click', clearNotification);
    // Click the dark backdrop (outside the card) to dismiss.
    overlay.onclick = (e) => { if (e.target === overlay) clearNotification(); };
}

function showError(message) {
    showNotification(`<strong style="color: #d32f2f;">Error:</strong> ${message}`);
}

function clearNotification() {
    // Dismissing also stops any in-flight translation polling.
    if (pollTimer) { clearTimeout(pollTimer); pollTimer = null; }
    const overlay = document.getElementById('overlay');
    overlay.innerHTML = '<div id="loadingIndicator" class="loading-indicator" style="display: none;"><div class="spinner"></div><p>Loading Model...</p></div>';
    overlay.style.display = 'none';
    overlay.onclick = null;
}

function showLoadingOverlay() {
    const overlay = document.getElementById('overlay');
    const indicator = document.getElementById('loadingIndicator');
    if (indicator) indicator.style.display = 'block';
    overlay.classList.add('active');
}

function hideLoadingOverlay() {
    const overlay = document.getElementById('overlay');
    const indicator = document.getElementById('loadingIndicator');
    if (indicator) indicator.style.display = 'none';
    overlay.classList.remove('active');
}

// ===== Parameters =========================================================
function debounce(func, wait) {
    let timeout;
    return function executedFunction(...args) {
        const later = () => {
            clearTimeout(timeout);
            func(...args);
        };
        clearTimeout(timeout);
        timeout = setTimeout(later, wait);
    };
}

async function searchParametersGlobally(query, resultsContainer) {
    resultsContainer.innerHTML = '<div style="padding:8px;color:#999;">Searching...</div>';

    if (!currentHub) {
        resultsContainer.innerHTML = '<div style="padding:8px;color:#d32f2f;">Select a hub first.</div>';
        return;
    }

    try {
        const accountId = currentHub.id;
        const groupsResp = await fetch(`/api/parameters/accounts/${accountId}/groups`, { credentials: 'include' });
        if (!groupsResp.ok) throw new Error('Failed to load groups');
        const groupsData = await groupsResp.json();
        const groups = groupsData.items || groupsData;

        const MAX_RESULTS = 50;
        let totalResults = 0;
        const results = [];
        let stopped = false;

        // Fetch collections for all groups in parallel
        const collectionsPromises = groups.map(group =>
            fetch(`/api/parameters/accounts/${accountId}/groups/${group.id}/collections`, { credentials: 'include' })
                .then(r => r.ok ? r.json() : null)
                .then(data => ({ group, collections: (data?.items || data) || [] }))
                .catch(() => ({ group, collections: [] }))
        );

        const groupCollections = await Promise.all(collectionsPromises);

        // Search all collections in parallel
        const searchPromises = [];
        for (const { group, collections } of groupCollections) {
            if (stopped) break;
            for (const collection of collections) {
                if (stopped) break;
                searchPromises.push(
                    fetch(`/api/parameters/accounts/${accountId}/groups/${group.id}/collections/${collection.id}/parameters/search`, {
                        method: 'POST',
                        credentials: 'include',
                        headers: { 'Content-Type': 'application/json' },
                        body: JSON.stringify({
                            searchedText: query,
                            dataTypeIds: [],
                            isArchived: false,
                            sort: 'NAME_ASCENDING'
                        })
                    })
                        .then(r => r.ok ? r.json() : null)
                        .then(data => {
                            if (stopped || totalResults >= MAX_RESULTS) {
                                stopped = true;
                                return null;
                            }
                            const parameters = data?.items || data || [];
                            if (parameters.length > 0) {
                                results.push({
                                    group: group.title || group.name,
                                    collection: collection.title || collection.name,
                                    parameters: parameters.slice(0, MAX_RESULTS - totalResults)
                                });
                                totalResults += parameters.length;
                                if (totalResults >= MAX_RESULTS) stopped = true;
                            }
                            return null;
                        })
                        .catch(() => null)
                );

                // Batch requests to avoid overwhelming the server
                if (searchPromises.length >= 10) {
                    await Promise.race(searchPromises);
                    searchPromises.length = 0;
                }
            }
        }

        // Wait for remaining searches
        await Promise.all(searchPromises);

        if (totalResults === 0) {
            resultsContainer.innerHTML = '<div style="padding:8px;color:#999;">No matches found.</div>';
            return;
        }

        let html = `<div style="padding:8px;background:#f0f0f0;border-radius:4px;margin-bottom:10px;"><strong>${totalResults} results found${totalResults >= MAX_RESULTS ? ' (limited to ' + MAX_RESULTS + ')' : ''}</strong></div>`;

        for (const result of results) {
            html += `<div style="margin-bottom:15px;padding:10px;border:1px solid #ddd;border-radius:4px;">`;
            html += `<strong>${escapeHtml(result.group)}</strong> → <em>${escapeHtml(result.collection)}</em>`;
            html += `<ul style="margin:8px 0;padding-left:20px;">`;
            result.parameters.forEach(param => {
                html += `<li>${escapeHtml(param.name)}: <small style="color:#666;">${escapeHtml(param.value || '')}</small></li>`;
            });
            html += `</ul></div>`;
        }

        resultsContainer.innerHTML = html;
    } catch (error) {
        console.error('Search error:', error);
        resultsContainer.innerHTML = `<div style="padding:8px;color:#d32f2f;">Error: ${escapeHtml(error.message)}</div>`;
    }
}

// ===== Parameters =========================================================
async function loadParameters() {
    const list = document.getElementById('parametersList');
    if (!list) return;
    list.innerHTML = '<li style="padding:8px;color:#999;">Loading groups...</li>';

    if (!currentHub) {
        list.innerHTML = '<li style="padding:8px;color:#999;">Select a hub first.</li>';
        return;
    }

    try {
        const accountId = currentHub.id;
        const resp = await fetch(`/api/parameters/accounts/${accountId}/groups`, { credentials: 'include' });
        if (!resp.ok) throw new Error('Failed to load parameter groups');
        const data = await resp.json();
        const groups = data.items || data;

        list.innerHTML = '';

        if (groups.length === 0) {
            list.innerHTML = '<li style="padding:8px;color:#999;">No parameter groups found.</li>';
            return;
        }

        for (const group of groups) {
            const groupLi = document.createElement('li');
            groupLi.className = 'parameter-group';
            groupLi.style.cursor = 'pointer';
            groupLi.style.padding = '8px';
            groupLi.style.borderRadius = '4px';
            groupLi.style.marginBottom = '4px';
            groupLi.innerHTML = `<strong>▶ ${escapeHtml(group.title || group.name)}</strong>`;

            const collectionsUl = document.createElement('ul');
            collectionsUl.style.display = 'none';
            collectionsUl.style.marginLeft = '20px';
            collectionsUl.style.listStyle = 'none';
            collectionsUl.style.padding = '0';

            groupLi.addEventListener('click', async (e) => {
                e.stopPropagation();
                if (collectionsUl.style.display === 'none') {
                    // Expand
                    if (collectionsUl.children.length === 0) {
                        // Load collections
                        collectionsUl.innerHTML = '<li style="padding:8px;color:#999;">Loading...</li>';
                        try {
                            const colResp = await fetch(`/api/parameters/accounts/${accountId}/groups/${group.id}/collections`, { credentials: 'include' });
                            if (!colResp.ok) throw new Error('Failed to load collections');
                            const colData = await colResp.json();
                            const collections = colData.items || colData;

                            collectionsUl.innerHTML = '';
                            if (collections.length === 0) {
                                collectionsUl.innerHTML = '<li style="padding:8px;color:#999;">No collections</li>';
                            } else {
                                for (const collection of collections) {
                                    const colLi = document.createElement('li');
                                    colLi.style.cursor = 'pointer';
                                    colLi.style.padding = '8px';
                                    colLi.style.borderRadius = '4px';
                                    colLi.style.marginBottom = '4px';
                                    colLi.innerHTML = `<em>▶ ${escapeHtml(collection.title || collection.name)}</em>`;

                                    const paramsUl = document.createElement('ul');
                                    paramsUl.style.display = 'none';
                                    paramsUl.style.marginLeft = '20px';
                                    paramsUl.style.listStyle = 'none';
                                    paramsUl.style.padding = '0';

                                    colLi.addEventListener('click', async (e) => {
                                        e.stopPropagation();
                                        if (paramsUl.style.display === 'none') {
                                            // Expand
                                            if (paramsUl.children.length === 0) {
                                                // Load parameters
                                                paramsUl.innerHTML = '<li style="padding:8px;color:#999;">Loading...</li>';
                                                try {
                                                    const paramResp = await fetch(`/api/parameters/accounts/${accountId}/groups/${group.id}/collections/${collection.id}/parameters`, { credentials: 'include' });
                                                    if (!paramResp.ok) throw new Error('Failed to load parameters');
                                                    const paramData = await paramResp.json();
                                                    const parameters = paramData.items || paramData;

                                                    paramsUl.innerHTML = '';
                                                    if (parameters.length === 0) {
                                                        paramsUl.innerHTML = '<li style="padding:8px;color:#999;">No parameters</li>';
                                                    } else {
                                                        parameters.forEach(param => {
                                                            const paramLi = document.createElement('li');
                                                            paramLi.style.padding = '4px 8px';
                                                            paramLi.innerHTML = `${escapeHtml(param.name)}: <small style="color:#666;">${escapeHtml(param.value || '')}</small>`;
                                                            paramsUl.appendChild(paramLi);
                                                        });
                                                    }
                                                } catch (e) {
                                                    paramsUl.innerHTML = `<li style="padding:8px;color:#d32f2f;">Error: ${escapeHtml(e.message)}</li>`;
                                                }
                                            }
                                            paramsUl.style.display = 'block';
                                            colLi.innerHTML = colLi.innerHTML.replace('▶', '▼');
                                        } else {
                                            // Collapse
                                            paramsUl.style.display = 'none';
                                            colLi.innerHTML = colLi.innerHTML.replace('▼', '▶');
                                        }
                                    });

                                    collectionsUl.appendChild(colLi);
                                    collectionsUl.appendChild(paramsUl);
                                }
                            }
                        } catch (e) {
                            collectionsUl.innerHTML = `<li style="padding:8px;color:#d32f2f;">Error: ${escapeHtml(e.message)}</li>`;
                        }
                    }
                    collectionsUl.style.display = 'block';
                    groupLi.innerHTML = groupLi.innerHTML.replace('▶', '▼');
                } else {
                    // Collapse
                    collectionsUl.style.display = 'none';
                    groupLi.innerHTML = groupLi.innerHTML.replace('▼', '▶');
                }
            });

            list.appendChild(groupLi);
            list.appendChild(collectionsUl);
        }
    } catch (error) {
        console.error('Error loading parameters:', error);
        list.innerHTML = `<li style="padding:8px;color:#d32f2f;">Error: ${escapeHtml(error.message)}</li>`;
    }
}

function openCreateReviewModal() {
    document.getElementById('createReviewModal').style.display = 'flex';
    document.getElementById('reviewName').focus();
}

function closeCreateReviewModal() {
    document.getElementById('createReviewModal').style.display = 'none';
    document.getElementById('reviewName').value = '';
    document.getElementById('reviewFileUrn').value = '';
    document.getElementById('reviewWorkflowId').innerHTML = '<option value="">Loading workflows...</option>';
    document.getElementById('reviewNotes').value = '';
    document.getElementById('reviewPayload').value = '';
}

async function openCreateReviewFromFile(file) {
    try {
        showLoadingOverlay();
        const versionsResp = await fetch(`/api/datamanagement/projects/${currentProject.id}/items/${file.id}/versions`, { credentials: 'include' });
        if (!versionsResp.ok) throw new Error(await versionsResp.text());

        const versionsData = await versionsResp.json();
        const versions = Array.isArray(versionsData) ? versionsData : (versionsData.items || versionsData.data || []);
        if (versions.length === 0) {
            showError('File has no versions');
            hideLoadingOverlay();
            return;
        }

        const latestVersion = versions[0];
        const fileUrn = latestVersion.id;
        if (!fileUrn) {
            showError('Unable to extract URN from file version');
            hideLoadingOverlay();
            return;
        }

        const workflowsResp = await fetch(`/api/reviews/projects/${encodeURIComponent(currentProject.id)}/workflows`, { credentials: 'include' });
        if (!workflowsResp.ok) throw new Error(await workflowsResp.text());

        const workflowsData = await workflowsResp.json();
        const workflows = workflowsData.items || workflowsData.data || [];

        hideLoadingOverlay();

        document.getElementById('reviewName').value = file.name || '';
        document.getElementById('reviewFileUrn').value = fileUrn;

        const workflowSelect = document.getElementById('reviewWorkflowId');
        workflowSelect.innerHTML = '';
        if (workflows.length === 0) {
            workflowSelect.innerHTML = '<option value="">No workflows available</option>';
        } else {
            workflows.forEach(workflow => {
                const option = document.createElement('option');
                option.value = workflow.id;
                option.textContent = workflow.name || workflow.id;
                workflowSelect.appendChild(option);
            });
        }

        openCreateReviewModal();
    } catch (error) {
        hideLoadingOverlay();
        showError('Failed to prepare review: ' + error.message);
        console.error(error);
    }
}

async function confirmCreateReview() {
    if (!currentProject) return;

    const name = document.getElementById('reviewName').value.trim();
    const fileUrn = document.getElementById('reviewFileUrn').value.trim();
    const workflowId = document.getElementById('reviewWorkflowId').value.trim();
    const notes = document.getElementById('reviewNotes').value.trim();
    const customPayload = document.getElementById('reviewPayload').value.trim();

    if (!name || !fileUrn || !workflowId) {
        showError('Name, File URN, and Workflow ID are required');
        return;
    }

    try {
        let payload;
        if (customPayload) {
            payload = JSON.parse(customPayload);
        } else {
            payload = {
                name: name,
                fileVersions: [{ urn: fileUrn }],
                workflowId: workflowId,
                notes: notes
            };
        }

        const resp = await fetch(`/api/reviews/projects/${encodeURIComponent(currentProject.id)}`, {
            method: 'POST',
            credentials: 'include',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });

        if (!resp.ok) {
            const error = await resp.text();
            throw new Error(error);
        }

        showNotification('Review created successfully');
        closeCreateReviewModal();
        await loadReviews();
    } catch (error) {
        showError('Failed to create review: ' + error.message);
        console.error(error);
    }
}

// ===== Forms =========================================================
function loadForms() {
    if (!currentProject) return;
    const list = document.getElementById('formsList');
    attachPagination(
        list,
        (cursor) => fetchPageJson(`/api/forms/projects/${encodeURIComponent(currentProject.id)}`, cursor),
        (forms, ul) => {
            forms.forEach(form => {
                const li = document.createElement('li');
                li.className = 'form-item';
                li.innerHTML = `
                    <span>${escapeHtml(form.title || form.name)}</span>
                    <small style="color:#999;">${escapeHtml(form.description || '')}</small>
                `;
                ul.appendChild(li);
            });
        }
    );
}

// ===== Reviews =========================================================
function loadReviews() {
    if (!currentProject) return;
    const list = document.getElementById('reviewsList');
    attachPagination(
        list,
        (cursor) => fetchPageJson(`/api/reviews/projects/${encodeURIComponent(currentProject.id)}`, cursor),
        (reviews, ul) => {
            reviews.forEach(review => {
                const li = document.createElement('li');
                li.className = 'review-item';
                li.innerHTML = `
                    <span>${escapeHtml(review.title || review.name)}</span>
                    <small style="color:#999;">${escapeHtml(review.description || '')}</small>
                `;
                ul.appendChild(li);
            });
        }
    );
}

// ===== Sheets =========================================================
function loadSheets() {
    if (!currentProject) return;
    const list = document.getElementById('sheetsList');
    attachPagination(
        list,
        (cursor) => fetchPageJson(`/api/sheets/projects/${encodeURIComponent(currentProject.id)}`, cursor),
        (sheets, ul) => {
            sheets.forEach(sheet => {
                const li = document.createElement('li');
                li.className = 'sheet-item';
                li.innerHTML = `
                    <span>${escapeHtml(sheet.title || sheet.name)}</span>
                    <small style="color:#999;">${escapeHtml(sheet.description || '')}</small>
                `;
                ul.appendChild(li);
            });
        }
    );
}

// ===== Users =========================================================
function loadUsers() {
    if (!currentProject) return;
    const list = document.getElementById('usersList');
    attachPagination(
        list,
        (cursor) => fetchPageJson(`/api/users/projects/${encodeURIComponent(currentProject.id)}`, cursor),
        (users, ul) => {
            users.forEach(user => {
                const li = document.createElement('li');
                li.className = 'user-item';
                li.innerHTML = `
                    <span>${escapeHtml(user.name)}</span>
                    <small style="color:#999;">${escapeHtml(user.email || user.id)}</small>
                `;
                ul.appendChild(li);
            });
        }
    );
}

function escapeHtml(str) {
    return String(str == null ? '' : str)
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;');
}

// ===== Issues =========================================================

function loadIssues() {
    if (!currentProject) return;
    const issuesList = document.getElementById('issuesList');
    if (!issuesList) return;
    attachPagination(
        issuesList,
        (cursor) => fetchPageJson(`/api/issues/projects/${encodeURIComponent(currentProject.id)}`, cursor),
        (issues, ul) => {
            issues.forEach(issue => {
                const li = document.createElement('li');
                li.className = 'issue-item';
                const displayId = (issue.displayId !== null && issue.displayId !== undefined) ? `#${issue.displayId} ` : '';
                li.innerHTML = `
                    <div class="issue-main">
                        <span class="issue-title">${displayId}${escapeHtml(issue.title)}</span>
                        <span class="issue-status">${escapeHtml(issue.status)}</span>
                    </div>
                    <div class="issue-desc">${escapeHtml(issue.description || '')}</div>
                `;
                li.addEventListener('click', () => openIssueModal(issue));
                ul.appendChild(li);
            });
        }
    );
}

async function ensureIssueTypes() {
    if (issueTypesCache.length > 0) return issueTypesCache;
    try {
        const resp = await fetch(`/api/issues/projects/${encodeURIComponent(currentProject.id)}/issue-types`, { credentials: 'include' });
        if (resp.ok) issueTypesCache = await resp.json();
    } catch (error) {
        console.error('Failed to load issue types:', error);
    }
    return issueTypesCache;
}

async function openIssueModal(issue) {
    const isEdit = !!issue;
    document.getElementById('issueModalTitle').textContent = isEdit ? 'Edit Issue' : 'New Issue';
    document.getElementById('issueId').value = isEdit ? issue.id : '';
    document.getElementById('issueTitle').value = isEdit ? (issue.title || '') : '';
    document.getElementById('issueDescription').value = isEdit ? (issue.description || '') : '';
    document.getElementById('issueStatus').value = isEdit ? (issue.status || 'open') : 'open';

    const select = document.getElementById('issueSubtype');
    select.innerHTML = '';
    const types = await ensureIssueTypes();
    types.forEach(t => {
        (t.subtypes || []).forEach(st => {
            const opt = document.createElement('option');
            opt.value = st.id;
            opt.textContent = `${t.title} / ${st.title}`;
            select.appendChild(opt);
        });
    });
    if (isEdit && issue.issueSubtypeId) select.value = issue.issueSubtypeId;
    // Issue subtype is set at creation and can't be changed here.
    select.disabled = isEdit;
    document.getElementById('issueSubtypeLabel').style.display = isEdit ? 'none' : '';
    select.style.display = isEdit ? 'none' : '';

    document.getElementById('issueModal').style.display = 'flex';
}

function closeIssueModal() {
    document.getElementById('issueModal').style.display = 'none';
}

async function confirmIssue() {
    const id = document.getElementById('issueId').value;
    const title = document.getElementById('issueTitle').value.trim();
    const description = document.getElementById('issueDescription').value.trim();
    const subtypeId = document.getElementById('issueSubtype').value;
    const status = document.getElementById('issueStatus').value;

    if (!title) { showError('Title is required'); return; }

    try {
        showNotification('Saving issue…');
        let resp;
        if (id) {
            const payload = { title, description, status };
            resp = await fetch(`/api/issues/projects/${encodeURIComponent(currentProject.id)}/${encodeURIComponent(id)}`, {
                method: 'PATCH',
                credentials: 'include',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(payload)
            });
        } else {
            if (!subtypeId) {
                clearNotification();
                showError('No issue type available. You need a project with issue types and Issues permission.');
                return;
            }
            const payload = { title, description, status, issueSubtypeId: subtypeId };
            resp = await fetch(`/api/issues/projects/${encodeURIComponent(currentProject.id)}`, {
                method: 'POST',
                credentials: 'include',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(payload)
            });
        }
        if (!resp.ok) {
            const err = await resp.json().catch(() => ({ error: resp.statusText }));
            throw new Error(err.error || 'Failed to save issue');
        }
        closeIssueModal();
        await loadIssues();
        showNotification('Issue saved.');
        setTimeout(clearNotification, 1500);
    } catch (error) {
        showError('Failed to save issue: ' + error.message);
        console.error(error);
    }
}

// ===== Issue Webhooks =================================================

async function loadWebhookConfig() {
    const el = document.getElementById('webhookConfig');
    if (!el) return;
    try {
        const resp = await fetch('/api/webhooks/config', { credentials: 'include' });
        if (!resp.ok) { el.innerHTML = ''; return; }
        const cfg = await resp.json();
        el.innerHTML = `
            <div class="config-line"><strong>Callback:</strong> ${escapeHtml(cfg.callbackUrl)}</div>
            <div class="config-line"><strong>System:</strong> ${escapeHtml(cfg.system)}</div>
            <div class="config-line"><strong>Events logged:</strong> ${cfg.eventsLogged}</div>
        `;
    } catch (error) {
        if (el) el.innerHTML = '';
    }
}

async function registerWebhooks() {
    if (!currentProject) return;
    try {
        showNotification('Registering webhooks…');
        const resp = await fetch('/api/webhooks/hooks', {
            method: 'POST',
            credentials: 'include',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ projectId: currentProject.id })
        });
        const data = await resp.json().catch(() => ({}));
        if (!resp.ok) throw new Error(data.error || 'Failed to register webhooks');
        showNotification('Webhooks registered.');
        setTimeout(clearNotification, 1500);
        await loadHooks();
        await loadWebhookConfig();
    } catch (error) {
        showError('Failed to register webhooks: ' + error.message);
        console.error(error);
    }
}

async function loadHooks() {
    const list = document.getElementById('hooksList');
    if (!list) return;
    list.innerHTML = '';
    try {
        const resp = await fetch('/api/webhooks/hooks', { credentials: 'include' });
        if (!resp.ok) return;
        const hooks = await resp.json();
        if (!hooks || hooks.length === 0) {
            list.innerHTML = '<li style="padding:8px;color:#999;">No hooks registered.</li>';
            return;
        }
        hooks.forEach(h => {
            const li = document.createElement('li');
            li.className = 'hook-item';
            li.innerHTML = `
                <span>${escapeHtml(h.event)} <small>(${escapeHtml(h.status)})</small></span>
                <button class="btn-danger btn-del-hook">Delete</button>
            `;
            li.querySelector('.btn-del-hook').addEventListener('click', () => deleteHook(h.event, h.hookId));
            list.appendChild(li);
        });
    } catch (error) {
        console.error('Failed to load hooks:', error);
    }
}

async function deleteHook(eventName, hookId) {
    if (!confirm(`Delete webhook ${eventName}?`)) return;
    try {
        const resp = await fetch(`/api/webhooks/hooks/${encodeURIComponent(eventName)}/${encodeURIComponent(hookId)}`, {
            method: 'DELETE',
            credentials: 'include'
        });
        if (!resp.ok) throw new Error(await resp.text());
        await loadHooks();
    } catch (error) {
        showError('Failed to delete hook: ' + error.message);
    }
}

async function loadWebhookEvents() {
    const list = document.getElementById('eventsList');
    if (!list) return;
    list.innerHTML = '';
    try {
        const resp = await fetch('/api/webhooks/events?limit=50', { credentials: 'include' });
        if (!resp.ok) return;
        const events = await resp.json();
        if (!events || events.length === 0) {
            list.innerHTML = '<li style="padding:8px;color:#999;">No events received yet.</li>';
            return;
        }
        events.slice().reverse().forEach(ev => {
            const li = document.createElement('li');
            li.className = 'event-item';
            li.innerHTML = `
                <div class="event-head"><strong>${escapeHtml(ev.eventType || 'unknown')}</strong> <small>${escapeHtml(ev.timestamp || '')}</small></div>
                <pre class="event-payload">${escapeHtml((ev.payload || '').slice(0, 600))}</pre>
            `;
            list.appendChild(li);
        });
    } catch (error) {
        console.error('Failed to load events:', error);
    }
}

async function clearWebhookEvents() {
    if (!confirm('Clear all logged webhook events?')) return;
    try {
        const resp = await fetch('/api/webhooks/events', { method: 'DELETE', credentials: 'include' });
        if (!resp.ok) throw new Error(await resp.text());
        await loadWebhookEvents();
        await loadWebhookConfig();
    } catch (error) {
        showError('Failed to clear events: ' + error.message);
    }
}

// ===== ACC Modules (users / reviews / forms / sheets / photos / parameters) =====

let currentAccModule = null;

function accModuleEndpoint(module) {
    const pid = encodeURIComponent(currentProject.id);
    switch (module) {
        case 'users': return `/api/admin/projects/${pid}/users`;
        case 'reviews': return `/api/reviews/projects/${pid}/workflows`;
        case 'forms': return `/api/forms/projects/${pid}/forms`;
        case 'sheets': return `/api/sheets/projects/${pid}/sheets`;
        case 'photos': return `/api/photos/projects/${pid}`;
        case 'parameters': return `/api/parameters/accounts/${encodeURIComponent(currentHub.id)}/groups`;
        default: return null;
    }
}

function loadAccModule(module) {
    if (!currentProject) return;
    currentAccModule = module;

    document.querySelectorAll('.acc-tab').forEach(b => b.classList.toggle('active', b.dataset.module === module));

    const toolbar = document.getElementById('accModuleToolbar');
    toolbar.innerHTML = '';
    if (module === 'users') {
        const btn = document.createElement('button');
        btn.className = 'btn-primary';
        btn.textContent = '+ Add User';
        btn.addEventListener('click', openAddUserModal);
        toolbar.appendChild(btn);
    }

    attachPagination(
        document.getElementById('accModuleList'),
        (cursor) => fetchPageJson(accModuleEndpoint(module), cursor),
        renderAccItems
    );
}

function guessLabel(item) {
    if (item == null || typeof item !== 'object') return String(item);
    return item.name || item.title || item.displayName || item.email || item.number || item.id || '(item)';
}

function renderAccItems(items, ul) {
    items.forEach(item => {
        const li = document.createElement('li');
        li.className = 'acc-item';
        const label = escapeHtml(guessLabel(item));
        const sub = (item && typeof item === 'object') ? (item.status || item.email || item.role || '') : '';
        li.innerHTML = `
            <div class="acc-item-head">
                <span class="acc-item-label">${label}</span>
                <span class="acc-item-sub">${escapeHtml(sub)}</span>
                <span class="acc-item-toggle">raw ▾</span>
            </div>
            <pre class="acc-item-raw" style="display:none;">${escapeHtml(JSON.stringify(item, null, 2))}</pre>
        `;
        const raw = li.querySelector('.acc-item-raw');
        li.querySelector('.acc-item-head').addEventListener('click', () => {
            raw.style.display = raw.style.display === 'none' ? 'block' : 'none';
        });
        ul.appendChild(li);
    });
}

function defaultUserPayload(email) {
    return JSON.stringify({
        email: email || 'user@example.com',
        products: [
            { key: 'projectAdministration', access: 'none' },
            { key: 'docs', access: 'member' }
        ]
    }, null, 2);
}

function openAddUserModal() {
    document.getElementById('addUserEmail').value = '';
    document.getElementById('addUserPayload').value = defaultUserPayload('');
    document.getElementById('addUserModal').style.display = 'flex';
}

function closeAddUserModal() {
    document.getElementById('addUserModal').style.display = 'none';
}

function syncAddUserPayload() {
    const email = document.getElementById('addUserEmail').value.trim();
    const ta = document.getElementById('addUserPayload');
    try {
        const obj = JSON.parse(ta.value);
        obj.email = email || 'user@example.com';
        ta.value = JSON.stringify(obj, null, 2);
    } catch (e) {
        // Leave the body untouched if the user typed invalid JSON.
    }
}

async function confirmAddUser() {
    let payload;
    try {
        payload = JSON.parse(document.getElementById('addUserPayload').value);
    } catch (e) {
        showError('Request body is not valid JSON');
        return;
    }

    try {
        showNotification('Adding user…');
        const resp = await fetch(`/api/admin/projects/${encodeURIComponent(currentProject.id)}/users`, {
            method: 'POST',
            credentials: 'include',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });
        const text = await resp.text();
        if (!resp.ok) {
            let msg = text;
            try { msg = JSON.parse(text).error || text; } catch (e) { /* keep raw text */ }
            throw new Error(msg);
        }
        closeAddUserModal();
        showNotification('User added.');
        setTimeout(clearNotification, 1500);
        await loadAccModule('users');
    } catch (error) {
        showError('Failed to add user: ' + error.message);
    }
}

// ===== Item Versions (paginated) ==========================================
function closeVersionsModal() {
    document.getElementById('versionsModal').style.display = 'none';
}

async function showItemVersionsModal(itemId) {
    const versionsList = document.getElementById('versionsList');
    versionsList.innerHTML = '';
    document.getElementById('versionsModal').style.display = 'flex';

    attachPagination(
        versionsList,
        (cursor) => fetchPageJson(`/api/datamanagement/projects/${encodeURIComponent(currentProject.id)}/items/${encodeURIComponent(itemId)}/versions`, cursor),
        (versions, ul) => {
            versions.forEach(version => {
                const li = document.createElement('li');
                li.className = 'version-item';
                li.innerHTML = `<span>${escapeHtml(version.createdTime)}</span>`;
                li.addEventListener('click', async () => {
                    await loadModelFromVersion(version);
                    closeVersionsModal();
                });
                ul.appendChild(li);
            });
        }
    );
}

// ===== Upload to Folder ==================================================
function openUploadFolderModal(folderId) {
    currentFolder = folderId;
    document.getElementById('uploadItemName').value = '';
    document.getElementById('uploadFileInput').value = '';
    document.getElementById('uploadFolderModal').style.display = 'flex';
}

function closeUploadFolderModal() {
    document.getElementById('uploadFolderModal').style.display = 'none';
}

async function confirmUploadToFolder() {
    const file = document.getElementById('uploadFileInput').files[0];
    const itemName = document.getElementById('uploadItemName').value.trim() || file?.name;

    if (!file) {
        showError('Please select a file');
        return;
    }

    if (!currentFolder) {
        showError('Folder not selected');
        return;
    }

    try {
        showNotification('Uploading and translating…');
        const formData = new FormData();
        formData.append('file', file);
        if (itemName) formData.append('name', itemName);

        const resp = await fetch(
            `/api/datamanagement/projects/${encodeURIComponent(currentProject.id)}/folders/${encodeURIComponent(currentFolder)}/upload`,
            { method: 'POST', credentials: 'include', body: formData }
        );

        if (!resp.ok) {
            const text = await resp.text();
            let msg = text;
            try { msg = JSON.parse(text).error || text; } catch (e) { /* keep raw */ }
            throw new Error(msg);
        }

        const { urn } = await resp.json();
        closeUploadFolderModal();
        showNotification('Upload complete! Loading model…');
        await loadModelFromUrn(urn);
    } catch (error) {
        showError('Upload failed: ' + error.message);
        console.error(error);
    }
}

// ===== Create Subfolder ===================================================
function openCreateSubfolderModal(folderId) {
    currentFolder = folderId;
    document.getElementById('subfolderNameInput').value = '';
    document.getElementById('createSubfolderModal').style.display = 'flex';
    document.getElementById('subfolderNameInput').focus();
}

function closeCreateSubfolderModal() {
    document.getElementById('createSubfolderModal').style.display = 'none';
}

async function confirmCreateSubfolder() {
    const folderName = document.getElementById('subfolderNameInput').value.trim();

    if (!folderName) {
        showError('Please enter a folder name');
        return;
    }

    if (!currentFolder) {
        showError('Parent folder not selected');
        return;
    }

    try {
        showNotification('Creating folder…');
        const resp = await fetch(
            `/api/datamanagement/projects/${encodeURIComponent(currentProject.id)}/folders/${encodeURIComponent(currentFolder)}/subfolder`,
            {
                method: 'POST',
                credentials: 'include',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ name: folderName })
            }
        );

        if (!resp.ok) {
            const text = await resp.text();
            let msg = text;
            try { msg = JSON.parse(text).error || text; } catch (e) { /* keep raw */ }
            throw new Error(msg);
        }

        closeCreateSubfolderModal();
        showNotification('Subfolder created successfully!');
        setTimeout(clearNotification, 1500);

        // Reload all folders to show the new subfolder
        await loadFolders(currentHub.id, currentProject.id);
    } catch (error) {
        showError('Failed to create subfolder: ' + error.message);
        console.error(error);
    }
}

// ===== AI Assistant Chat =====================================================
let aiChatHistory = [];

function toggleAiChat() {
    const chatWindow = document.getElementById('aiChatWindow');
    const isVisible = chatWindow.style.display === 'flex';
    chatWindow.style.display = isVisible ? 'none' : 'flex';
    if (!isVisible) {
        document.getElementById('aiChatInput').focus();
    }
}

function closeAiChat() {
    document.getElementById('aiChatWindow').style.display = 'none';
}

async function sendAiMessage() {
    const input = document.getElementById('aiChatInput');
    const message = input.value.trim();

    if (!message) return;

    input.value = '';
    addAiChatMessage('user', message);
    addAiChatMessage('assistant', '⏳ Processing...');

    try {
        // Fetch current state
        const state = await getAppState();

        const resp = await fetch('/api/ai/chat', {
            method: 'POST',
            credentials: 'include',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                message: message,
                state: state
            })
        });

        if (!resp.ok) {
            const err = await resp.json().catch(() => ({ error: resp.statusText }));
            removeLastMessage();
            addAiChatMessage('assistant', 'Error: ' + (err.error || 'Failed to get response'));
            return;
        }

        const data = await resp.json();
        removeLastMessage();
        addAiChatMessage('assistant', data.response);

        // Execute structured actions if provided
        let actions = data.actions || [];

        // Also look for ACTION: {...} pattern in the response text
        const responseText = data.response || '';
        const actionPrefix = 'ACTION:';
        let searchStart = 0;
        while (true) {
            const idx = responseText.indexOf(actionPrefix, searchStart);
            if (idx === -1) break;

            try {
                // Find the opening brace and extract JSON
                const braceStart = responseText.indexOf('{', idx);
                if (braceStart === -1) break;

                // Try to parse JSON starting from the brace
                let braceCount = 0;
                let jsonEnd = braceStart;
                for (let i = braceStart; i < responseText.length; i++) {
                    if (responseText[i] === '{') braceCount++;
                    if (responseText[i] === '}') {
                        braceCount--;
                        if (braceCount === 0) {
                            jsonEnd = i;
                            break;
                        }
                    }
                }

                if (braceCount === 0) {
                    const jsonStr = responseText.substring(braceStart, jsonEnd + 1);
                    const action = JSON.parse(jsonStr);
                    actions.push(action);
                    searchStart = jsonEnd + 1;
                } else {
                    break;
                }
            } catch (e) {
                console.error('Failed to parse action JSON near position', idx);
                searchStart = idx + 1;
            }
        }

        // Auto-add show action if user requested parameters/webhooks/buckets
        const msgLower = message.toLowerCase();
        if (msgLower.includes('parameter')) {
            const hasExpandHub = actions.some(a => a.type === 'expand_hub');
            if (!actions.some(a => a.type === 'show_parameters')) {
                actions.push({ type: 'show_parameters' });
            }
        } else if (msgLower.includes('webhook')) {
            if (!actions.some(a => a.type === 'show_webhooks')) {
                actions.push({ type: 'show_webhooks' });
            }
        } else if (msgLower.includes('bucket')) {
            if (!actions.some(a => a.type === 'show_buckets')) {
                actions.push({ type: 'show_buckets' });
            }
        }

        if (actions.length > 0) {
            for (const action of actions) {
                await executeAiAction(action);
                await new Promise(resolve => setTimeout(resolve, 300));
            }
        }
    } catch (error) {
        removeLastMessage();
        addAiChatMessage('assistant', 'Error: ' + error.message);
        console.error(error);
    }
}

async function getAppState() {
    const hubs = [];
    const hubsTree = document.getElementById('hubsTree');

    if (hubsTree) {
        hubsTree.querySelectorAll('li').forEach(li => {
            const name = li.querySelector('.tree-item-name');
            if (name) {
                hubs.push({
                    name: name.textContent,
                    expanded: li.querySelector('ul.visible') !== null
                });
            }
        });
    }

    // If no hubs in DOM, fetch from API
    if (hubs.length === 0) {
        try {
            const resp = await fetch('/api/datamanagement/hubs', { credentials: 'include' });
            if (resp.ok) {
                const hubsData = await resp.json();
                hubsData.forEach(hub => {
                    hubs.push({
                        id: hub.id,
                        name: hub.name,
                        region: hub.region
                    });
                });
            }
        } catch (e) {
            console.error('Failed to fetch hubs for AI state:', e);
        }
    }

    // Fetch projects for all hubs
    const hubProjects = {};
    for (const hub of hubs) {
        if (hub.id) {
            try {
                const resp = await fetch(`/api/datamanagement/hubs/${hub.id}/projects`, { credentials: 'include' });
                if (resp.ok) {
                    const projectsData = await resp.json();
                    const projectList = projectsData.items || projectsData;
                    hubProjects[hub.id] = projectList.map(p => ({
                        id: p.id,
                        name: p.name,
                        hubId: p.hubId
                    }));
                }
            } catch (e) {
                console.error(`Failed to fetch projects for hub ${hub.id}:`, e);
            }
        }
    }

    const projects = [];
    if (currentProject) {
        projects.push({
            id: currentProject.id,
            name: currentProject.name
        });
    }

    const folders = [];
    const foldersList = document.getElementById('foldersList');
    if (foldersList) {
        foldersList.querySelectorAll('li > div.tree-item').forEach(folderItem => {
            const name = folderItem.querySelector('.tree-item-name');
            if (name) {
                folders.push({
                    name: name.textContent
                });
            }
        });
    }

    return {
        hubs: hubs,
        hubProjects: hubProjects,
        currentProject: currentProject,
        currentFolder: currentFolder,
        projects: projects,
        folders: folders
    };
}

function addAiChatMessage(role, text) {
    const messagesDiv = document.getElementById('aiChatMessages');
    const messageEl = document.createElement('div');
    messageEl.className = `ai-chat-message ai-chat-${role}`;
    messageEl.textContent = text;
    messagesDiv.appendChild(messageEl);
    messagesDiv.scrollTop = messagesDiv.scrollHeight;
}

function removeLastMessage() {
    const messagesDiv = document.getElementById('aiChatMessages');
    const messages = messagesDiv.querySelectorAll('.ai-chat-message');
    if (messages.length > 0) {
        messages[messages.length - 1].remove();
    }
}

async function executeAiAction(action) {
    try {
        switch (action.type) {
            case 'expand_hub':
                await expandHubByName(action.hubName);
                // Don't show projects section here, let subsequent actions handle it
                break;

            case 'expand_project':
                await expandProjectByName(action.projectName, action.hubName);
                break;

            case 'expand_folder':
                await expandFolderByName(action.folderName);
                break;

            case 'load_model':
                await loadModelByName(action.modelName);
                break;

            case 'show_parameters':
                showNavSection('parametersSection');
                break;

            case 'show_webhooks':
                showNavSection('webhooksSection');
                break;

            case 'show_buckets':
                showNavSection('bucketsSection');
                break;

            case 'create_folder':
                if (action.parentFolderId) {
                    currentFolder = action.parentFolderId;
                    document.getElementById('subfolderNameInput').value = action.folderName || '';
                    await confirmCreateSubfolder();
                }
                break;

            case 'upload_file':
                if (action.folderId) {
                    openUploadFolderModal(action.folderId);
                    addAiChatMessage('assistant', 'Upload dialog opened. Please select your file.');
                }
                break;

            case 'info':
                if (action.message) {
                    addAiChatMessage('assistant', action.message);
                }
                break;
        }
    } catch (error) {
        console.error('Error executing AI action:', error);
    }
}

async function expandHubByName(hubName) {
    const hubsTree = document.getElementById('hubsTree');

    // First, try to find in existing tree
    if (hubsTree) {
        const items = hubsTree.querySelectorAll('.tree-item');
        for (const item of items) {
            const nameEl = item.querySelector('.tree-item-name');
            if (nameEl && nameEl.textContent.toLowerCase().includes(hubName.toLowerCase())) {
                item.click();
                await new Promise(resolve => setTimeout(resolve, 300));
                return;
            }
        }
    }

    // If not in tree, fetch from API and select by matching name
    try {
        const resp = await fetch('/api/datamanagement/hubs', { credentials: 'include' });
        if (resp.ok) {
            const hubs = await resp.json();
            const matchingHub = hubs.find(h => h.name.toLowerCase().includes(hubName.toLowerCase()));
            if (matchingHub) {
                // Load and select this hub (skip showing projects, let AI actions decide what to show)
                await selectHub(matchingHub, true);
                await new Promise(resolve => setTimeout(resolve, 500));
                return;
            }
        }
    } catch (e) {
        console.error('Error expanding hub:', e);
    }
}

async function expandProjectByName(projectName, hubName) {
    // First try to find in DOM
    const hubsTree = document.getElementById('hubsTree');
    if (hubsTree) {
        const items = hubsTree.querySelectorAll('.tree-item');
        for (const item of items) {
            const nameEl = item.querySelector('.tree-item-name');
            if (nameEl && nameEl.textContent.toLowerCase().includes(projectName.toLowerCase())) {
                item.click();
                await new Promise(resolve => setTimeout(resolve, 500));
                return;
            }
        }
    }

    // If not in DOM, fetch hub and project from API
    try {
        const hubResp = await fetch('/api/datamanagement/hubs', { credentials: 'include' });
        if (hubResp.ok) {
            const hubs = await hubResp.json();

            // If hubName is specified, find that specific hub
            let targetHubs = hubs;
            if (hubName) {
                const matchingHub = hubs.find(h => h.name.toLowerCase().includes(hubName.toLowerCase()));
                targetHubs = matchingHub ? [matchingHub] : [];
            }

            // Search for the project in the target hub(s)
            for (const hub of targetHubs) {
                const projResp = await fetch(`/api/datamanagement/hubs/${hub.id}/projects`, { credentials: 'include' });
                if (projResp.ok) {
                    const projectsData = await projResp.json();
                    const projects = projectsData.items || projectsData;
                    const project = projects.find(p => p.name.toLowerCase().includes(projectName.toLowerCase()));

                    if (project) {
                        // Select hub and open project
                        await selectHub(hub);
                        await new Promise(resolve => setTimeout(resolve, 300));
                        await openProjectPanel(project, hub.id);
                        await new Promise(resolve => setTimeout(resolve, 500));
                        return;
                    }
                }
            }
        }
    } catch (e) {
        console.error('Error expanding project:', e);
    }
}

async function expandFolderByName(folderName) {
    const foldersList = document.getElementById('foldersList');
    if (foldersList) {
        const items = foldersList.querySelectorAll('.tree-item');
        for (const item of items) {
            const nameEl = item.querySelector('.tree-item-name');
            if (nameEl && nameEl.textContent.toLowerCase().includes(folderName.toLowerCase())) {
                item.click();
                await new Promise(resolve => setTimeout(resolve, 300));
                return;
            }
        }
    }
}

async function loadModelByName(modelName) {
    const treeItems = document.querySelectorAll('.tree-item-name');

    for (const item of treeItems) {
        if (item.textContent.toLowerCase().includes(modelName.toLowerCase())) {
            const parent = item.closest('.tree-item');
            if (parent && !parent.querySelector('.expand-icon.hidden')) {
                parent.click();
                await new Promise(resolve => setTimeout(resolve, 300));
                return;
            }
        }
    }
}

// CSS for upload button
document.addEventListener('DOMContentLoaded', () => {
    const style = document.createElement('style');
    style.textContent = `
        .btn-upload-folder, .btn-create-subfolder {
            margin-left: 4px;
            padding: 4px 8px;
            font-size: 12px;
            background: #667eea;
            color: white;
            border: none;
            border-radius: 3px;
            cursor: pointer;
            opacity: 0;
            transition: opacity 0.2s;
        }
        .tree-item:hover .btn-upload-folder,
        .tree-item:hover .btn-create-subfolder {
            opacity: 1;
        }
        .btn-upload-folder:hover,
        .btn-create-subfolder:hover {
            background: #5568d3;
        }
        .version-item {
            padding: 8px 12px;
            border-bottom: 1px solid #eee;
            cursor: pointer;
            transition: background 0.2s;
        }
        .version-item:hover {
            background: #f0f0f0;
        }
        .ai-chat-widget {
            position: fixed;
            bottom: 20px;
            right: 20px;
            font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
            z-index: 1000;
        }
        .ai-chat-toggle {
            width: 56px;
            height: 56px;
            border-radius: 50%;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            border: none;
            cursor: pointer;
            font-size: 24px;
            display: flex;
            align-items: center;
            justify-content: center;
            box-shadow: 0 4px 12px rgba(0, 0, 0, 0.15);
            transition: all 0.3s ease;
        }
        .ai-chat-toggle:hover {
            transform: scale(1.1);
            box-shadow: 0 6px 16px rgba(0, 0, 0, 0.2);
        }
        .ai-chat-window {
            position: absolute;
            bottom: 80px;
            right: 0;
            width: 380px;
            height: 500px;
            background: white;
            border-radius: 12px;
            box-shadow: 0 5px 40px rgba(0, 0, 0, 0.16);
            display: flex;
            flex-direction: column;
            animation: slideUp 0.3s ease;
        }
        @media (max-width: 600px) {
            .ai-chat-window {
                width: calc(100vw - 40px);
                height: 400px;
            }
        }
        @keyframes slideUp {
            from {
                opacity: 0;
                transform: translateY(20px);
            }
            to {
                opacity: 1;
                transform: translateY(0);
            }
        }
        .ai-chat-header {
            padding: 16px;
            border-bottom: 1px solid #e0e0e0;
            display: flex;
            justify-content: space-between;
            align-items: center;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            border-radius: 12px 12px 0 0;
        }
        .ai-chat-header h3 {
            margin: 0;
            font-size: 18px;
            font-weight: 600;
        }
        .ai-chat-close {
            background: none;
            border: none;
            color: white;
            font-size: 28px;
            cursor: pointer;
            padding: 0;
            width: 28px;
            height: 28px;
            display: flex;
            align-items: center;
            justify-content: center;
            transition: transform 0.2s;
        }
        .ai-chat-close:hover {
            transform: rotate(90deg);
        }
        .ai-chat-messages {
            flex: 1;
            overflow-y: auto;
            padding: 16px;
            display: flex;
            flex-direction: column;
            gap: 12px;
        }
        .ai-chat-message {
            padding: 10px 14px;
            border-radius: 8px;
            word-wrap: break-word;
            font-size: 14px;
            line-height: 1.4;
            max-width: 85%;
        }
        .ai-chat-user {
            background: #667eea;
            color: white;
            align-self: flex-end;
            border-radius: 8px 0 8px 8px;
        }
        .ai-chat-assistant {
            background: #f0f0f0;
            color: #333;
            align-self: flex-start;
            border-radius: 0 8px 8px 8px;
        }
        .ai-chat-input-area {
            display: flex;
            gap: 8px;
            padding: 12px;
            border-top: 1px solid #e0e0e0;
            background: #fafafa;
            border-radius: 0 0 12px 12px;
        }
        .ai-chat-input {
            flex: 1;
            border: 1px solid #d0d0d0;
            border-radius: 6px;
            padding: 10px 12px;
            font-size: 14px;
            font-family: inherit;
            outline: none;
            transition: border-color 0.2s;
        }
        .ai-chat-input:focus {
            border-color: #667eea;
        }
        .ai-chat-send {
            background: #667eea;
            color: white;
            border: none;
            border-radius: 6px;
            padding: 10px 16px;
            cursor: pointer;
            font-weight: 500;
            transition: background 0.2s;
        }
        .ai-chat-send:hover {
            background: #5568d3;
        }
    `;
    document.head.appendChild(style);
}, { once: true });
