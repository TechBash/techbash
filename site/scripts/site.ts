function initMobileNav(): void {
  const toggle = document.querySelector<HTMLButtonElement>(".nav-toggle");
  const nav = document.getElementById("navLinks");
  if (!toggle || !nav) return;

  const setOpen = (open: boolean) => {
    toggle.setAttribute("aria-expanded", String(open));
    nav.classList.toggle("is-open", open);
  };

  toggle.addEventListener("click", () => {
    const isOpen = toggle.getAttribute("aria-expanded") === "true";
    setOpen(!isOpen);
  });

  nav.querySelectorAll("a").forEach((link) => {
    link.addEventListener("click", () => setOpen(false));
  });

  document.addEventListener("keydown", (event) => {
    if (event.key === "Escape" && toggle.getAttribute("aria-expanded") === "true") {
      setOpen(false);
      toggle.focus();
    }
  });
}

function initCountdown(): void {
  const container = document.querySelector<HTMLElement>("[data-countdown]");
  if (!container) return;

  const targetIso = container.getAttribute("data-countdown");
  if (!targetIso) return;

  const targetTime = Date.parse(targetIso);
  if (Number.isNaN(targetTime)) return;

  const daysEl = container.querySelector<HTMLElement>("[data-countdown-days]");
  const hoursEl = container.querySelector<HTMLElement>("[data-countdown-hours]");
  const minsEl = container.querySelector<HTMLElement>("[data-countdown-minutes]");
  const secsEl = container.querySelector<HTMLElement>("[data-countdown-seconds]");

  const update = () => {
    const diff = Math.max(0, targetTime - Date.now());
    const days = Math.floor(diff / (1000 * 60 * 60 * 24));
    const hours = Math.floor((diff / (1000 * 60 * 60)) % 24);
    const minutes = Math.floor((diff / (1000 * 60)) % 60);
    const seconds = Math.floor((diff / 1000) % 60);

    if (daysEl) daysEl.textContent = String(days);
    if (hoursEl) hoursEl.textContent = String(hours).padStart(2, "0");
    if (minsEl) minsEl.textContent = String(minutes).padStart(2, "0");
    if (secsEl) secsEl.textContent = String(seconds).padStart(2, "0");
  };

  update();
  window.setInterval(update, 1000);
}

function initSpeakerWallControls(): void {
  const leftBtn = document.getElementById("speakers-left-button");
  const rightBtn = document.getElementById("speakers-right-button");
  if (!leftBtn || !rightBtn) return;

  const scrollWall = (direction: number) => {
    const wall = document.querySelector<HTMLElement>(".sz-speakers--wall");
    if (!wall) return;
    wall.scrollBy({
      left: direction * wall.clientWidth * 0.6,
      behavior: "smooth"
    });
  };

  leftBtn.addEventListener("click", (e) => {
    e.preventDefault();
    scrollWall(-1);
  });

  rightBtn.addEventListener("click", (e) => {
    e.preventDefault();
    scrollWall(1);
  });
}

function initCurrentYear(): void {
  const year = String(new Date().getFullYear());
  document.querySelectorAll<HTMLElement>("[data-current-year]").forEach((el) => {
    el.textContent = year;
  });
}

document.addEventListener("DOMContentLoaded", () => {
  initMobileNav();
  initCountdown();
  initSpeakerWallControls();
  initCurrentYear();
});
