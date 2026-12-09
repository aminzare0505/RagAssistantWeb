// RagAssistant landing page behaviour.
// Loaded only while the landing page is mounted, and fully cleaned up on navigation.

let teardown = null;

const MOBILE_BREAKPOINT = 767;
const HEADER_OFFSET = 80;

export function init() {
  // Guard against a previous instance that was not disposed.
  if (teardown) {
    teardown();
    teardown = null;
  }

  const root = document.querySelector(".landing-page");
  if (!root) {
    return;
  }

  const cleanups = [];
  const register = (target, type, handler, options) => {
    target.addEventListener(type, handler, options);
    cleanups.push(() => target.removeEventListener(type, handler, options));
  };
  const query = (selector) => root.querySelector(selector);
  const queryAll = (selector) => Array.from(root.querySelectorAll(selector));

  const reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

  // Reveal-on-scroll for the theme's "wow" animations.
  root.classList.add("landing-js-ready");
  const revealTargets = queryAll(".wow");
  if (reduceMotion || !("IntersectionObserver" in window)) {
    revealTargets.forEach((element) => element.classList.add("animated"));
  } else {
    const observer = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (!entry.isIntersecting) {
            return;
          }

          const element = entry.target;
          if (element.dataset.wowDuration) {
            element.style.animationDuration = element.dataset.wowDuration;
          }
          if (element.dataset.wowDelay) {
            element.style.animationDelay = element.dataset.wowDelay;
          }
          element.classList.add("animated");
          observer.unobserve(element);
        });
      },
      { threshold: 0.12 }
    );
    revealTargets.forEach((element) => observer.observe(element));
    cleanups.push(() => observer.disconnect());
  }

  // Preloader: hide as soon as the page is interactive.
  const preloader = query("#js-preloader");
  if (preloader) {
    const frame = window.requestAnimationFrame(() => preloader.classList.add("loaded"));
    cleanups.push(() => window.cancelAnimationFrame(frame));
  }

  // Mobile menu.
  const trigger = query(".menu-trigger");
  const nav = query(".main-nav .nav");
  let navOpen = false;

  const closeNav = () => {
    if (!navOpen) {
      return;
    }
    navOpen = false;
    trigger?.classList.remove("active");
    trigger?.setAttribute("aria-expanded", "false");
    nav?.classList.remove("landing-nav-open");
  };

  const toggleNav = () => {
    navOpen = !navOpen;
    trigger?.classList.toggle("active", navOpen);
    trigger?.setAttribute("aria-expanded", String(navOpen));
    nav?.classList.toggle("landing-nav-open", navOpen);
  };

  if (trigger && nav) {
    register(trigger, "click", (event) => {
      event.preventDefault();
      toggleNav();
    });
    register(trigger, "keydown", (event) => {
      if (event.key === "Enter" || event.key === " ") {
        event.preventDefault();
        toggleNav();
      }
    });
  }

  // Sections and nav highlighting.
  const navLinks = queryAll(".main-nav .nav a[href^='#']");
  const sections = navLinks
    .map((link) => ({ link, section: root.querySelector(link.getAttribute("href")) }))
    .filter((item) => item.section);

  const header = query(".header-area");

  const onScroll = () => {
    header?.classList.toggle("background-header", window.scrollY > 60);

    const marker = window.scrollY + HEADER_OFFSET + 40;
    let current = sections[0];
    sections.forEach((item) => {
      if (item.section.offsetTop <= marker) {
        current = item;
      }
    });
    navLinks.forEach((link) => link.classList.toggle("active", link === current?.link));
  };

  onScroll();
  register(window, "scroll", onScroll, { passive: true });

  // In-page smooth scrolling with the sticky header accounted for.
  const scrollLinks = queryAll("a[href^='#']");
  const scrollToTarget = (link) => {
    const href = link.getAttribute("href");
    if (!href || href === "#") {
      return false;
    }

    const target = root.querySelector(href);
    if (!target) {
      return false;
    }

    closeNav();
    const top = target.getBoundingClientRect().top + window.scrollY - (HEADER_OFFSET - 10);
    window.scrollTo({ top, behavior: reduceMotion ? "auto" : "smooth" });
    window.history.replaceState(null, "", href);
    return true;
  };

  scrollLinks.forEach((link) => {
    register(link, "click", (event) => {
      if (scrollToTarget(link)) {
        event.preventDefault();
      }
    });
  });

  // Prevent placeholder links from jumping to the top.
  queryAll("a[href='#']").forEach((link) => {
    register(link, "click", (event) => event.preventDefault());
  });

  // Testimonial tabs.
  const tabs = queryAll(".naccs .menu > div");
  const panels = queryAll(".naccs ul.nacc > li");
  const panelList = query(".naccs ul.nacc");

  const activateTab = (index) => {
    tabs.forEach((tab, tabIndex) => tab.classList.toggle("active", tabIndex === index));
    panels.forEach((panel, panelIndex) => panel.classList.toggle("active", panelIndex === index));
    if (panelList && panels[index]) {
      panelList.style.height = `${panels[index].offsetHeight}px`;
    }
  };

  if (tabs.length && panels.length) {
    tabs.forEach((tab, index) => {
      register(tab, "click", () => activateTab(index));
      register(tab, "keydown", (event) => {
        if (event.key === "Enter" || event.key === " ") {
          event.preventDefault();
          activateTab(index);
        }
      });
    });

    const initialFrame = window.requestAnimationFrame(() => activateTab(0));
    cleanups.push(() => window.cancelAnimationFrame(initialFrame));

    let resizeFrame = 0;
    const onResize = () => {
      window.cancelAnimationFrame(resizeFrame);
      resizeFrame = window.requestAnimationFrame(() => {
        const activeIndex = panels.findIndex((panel) => panel.classList.contains("active"));
        activateTab(activeIndex < 0 ? 0 : activeIndex);
        if (window.innerWidth > MOBILE_BREAKPOINT) {
          closeNav();
        }
      });
    };

    register(window, "resize", onResize, { passive: true });
    cleanups.push(() => window.cancelAnimationFrame(resizeFrame));
  }

  teardown = () => {
    cleanups.splice(0).forEach((cleanup) => cleanup());
    root.classList.remove("landing-js-ready");
  };
}

export function dispose() {
  if (teardown) {
    teardown();
    teardown = null;
  }
}
