// Shared navigation. Keep native links usable with or without the scene.
const header = document.querySelector('.mast');
const toggle = header.querySelector('.menu-toggle');
function setMenu(open) {
  header.classList.toggle('open', open);
  toggle.setAttribute('aria-expanded', String(open));
  toggle.querySelector('use').setAttribute('href', open ? '#i-close' : '#i-menu');
}
toggle.addEventListener('click', event => {
  const opening = !header.classList.contains('open');
  setMenu(opening);
  if (opening && event.detail === 0) header.querySelector('nav a').focus();
});
document.addEventListener('click', event => {
  if (!header.contains(event.target) || event.target.closest('a')) setMenu(false);
});
document.addEventListener('focusin', event => {
  if (!header.contains(event.target)) setMenu(false);
});
document.addEventListener('keydown', event => {
  if (event.key === 'Escape' && header.classList.contains('open')) {
    setMenu(false);
    toggle.focus();
  }
});
matchMedia('(max-width:820px)').addEventListener('change', () => setMenu(false));
