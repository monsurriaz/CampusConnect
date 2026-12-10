(() => {
  const root = document.documentElement;
  const shell = document.getElementById("app-shell");
  if (!shell) return;

  const readPreference = (key, fallback) => {
    try { return localStorage.getItem(key) ?? fallback; } catch { return fallback; }
  };
  const writePreference = (key, value) => {
    try { localStorage.setItem(key, value); } catch { }
  };

  const themeButtons = document.querySelectorAll("[data-theme-toggle]");
  const themeLabels = document.querySelectorAll("[data-theme-label]");
  const applyTheme = (theme) => {
    root.dataset.theme = theme;
    const dark = theme === "dark";
    const label = dark ? "Switch to light mode" : "Switch to dark mode";
    themeButtons.forEach((button) => {
      button.setAttribute("aria-label", label);
      button.setAttribute("title", label);
      button.setAttribute("aria-pressed", String(dark));
    });
    themeLabels.forEach((themeLabel) => themeLabel.textContent = dark ? "Light appearance" : "Dark appearance");
  };
  applyTheme(readPreference("campusconnect.theme", root.dataset.theme || "light"));
  themeButtons.forEach((themeButton) => themeButton.addEventListener("click", () => {
    const next = root.dataset.theme === "dark" ? "light" : "dark";
    applyTheme(next);
    writePreference("campusconnect.theme", next);
  }));

  const applyCollapsed = (collapsed) => {
    shell.dataset.sidebarCollapsed = String(collapsed);
    if (collapsed) {
      document.querySelectorAll("[data-sidebar-group]").forEach((group) => {
        group.open = false;
        writePreference(`campusconnect.sidebar-group.${group.dataset.sidebarGroup}`, "false");
      });
    }
    document.querySelectorAll("[data-sidebar-collapse]").forEach((button) => {
      const label = collapsed ? "Expand sidebar" : "Collapse sidebar";
      button.setAttribute("aria-label", label);
      button.setAttribute("title", label);
      button.setAttribute("aria-expanded", String(!collapsed));
      const visibleLabel = button.querySelector(".app-sidebar__label");
      if (visibleLabel) visibleLabel.textContent = label;
    });
    writePreference("campusconnect.sidebar-collapsed", String(collapsed));
  };
  applyCollapsed(readPreference("campusconnect.sidebar-collapsed", "false") === "true");
  requestAnimationFrame(() => requestAnimationFrame(() => shell.classList.add("is-ready")));
  document.querySelectorAll("[data-sidebar-collapse]").forEach((button) => {
    button.addEventListener("click", () => applyCollapsed(shell.dataset.sidebarCollapsed !== "true"));
  });

  document.querySelectorAll("[data-sidebar-group]").forEach((group) => {
    const key = `campusconnect.sidebar-group.${group.dataset.sidebarGroup}`;
    const saved = readPreference(key, null);
    group.open = saved === null ? group.dataset.active === "true" : saved === "true";
    group.addEventListener("toggle", () => writePreference(key, String(group.open)));
  });

  const mobileToggle = document.querySelector("[data-sidebar-mobile]");
  const backdrop = document.querySelector("[data-sidebar-backdrop]");
  const setMobileOpen = (open) => {
    shell.dataset.sidebarOpen = String(open);
    mobileToggle?.setAttribute("aria-expanded", String(open));
    mobileToggle?.setAttribute("aria-label", open ? "Close navigation" : "Open navigation");
  };
  mobileToggle?.addEventListener("click", () => setMobileOpen(shell.dataset.sidebarOpen !== "true"));
  backdrop?.addEventListener("click", () => setMobileOpen(false));
  document.addEventListener("keydown", (event) => {
    if (event.key === "Escape") {
      setMobileOpen(false);
      document.querySelectorAll(".app-topbar__profile[open],.site-profile-menu[open]").forEach((menu) => menu.open = false);
    }
  });
  document.addEventListener("click", (event) => {
    document.querySelectorAll(".app-topbar__profile[open],.site-profile-menu[open]").forEach((menu) => {
      if (!menu.contains(event.target)) menu.open = false;
    });
  });
  window.matchMedia("(min-width: 861px)").addEventListener("change", () => setMobileOpen(false));
})();
