// Dashboard figures count up once per browser session. The server already rendered the real values.
(() => {
  const figures = document.querySelectorAll('.figures dd');
  if (!figures.length || matchMedia('(prefers-reduced-motion: reduce)').matches || sessionStorage.getItem('counted')) return;
  sessionStorage.setItem('counted', '1');
  const start = performance.now(), length = 800;
  for (const el of figures) {
    const final = el.textContent, target = Number(final.replace(/\D/g, ''));
    if (!target) continue;
    const suffix = final.trim().endsWith('%') ? '%' : '';
    const step = now => {
      const t = Math.min(1, (now - start) / length);
      el.textContent = t === 1 ? final : Math.round(target * (1 - (1 - t) ** 3)).toLocaleString('en-US') + suffix;
      if (t < 1) requestAnimationFrame(step);
    };
    requestAnimationFrame(step);
  }
})();
