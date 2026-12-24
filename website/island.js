// The preview models the Windows interactions locally. It never opens a media session.
const one = selector => document.querySelector(selector);
const all = selector => [...document.querySelectorAll(selector)];
const hero = one('.hero');
const stage = one('.stage');
const reduced = matchMedia('(prefers-reduced-motion: reduce)');
const motion = one('.motion');
const film = one('#film');
const video = film.querySelector('video');
const clockText = seconds => Math.floor(seconds / 60) + ':' + String(seconds % 60).padStart(2, '0');

function choose(buttons, button) {
  buttons.forEach(item => item.setAttribute('aria-pressed', String(item === button)));
}

let scene;
let paused = reduced.matches;
function syncMotion() {
  document.body.classList.toggle('paused', paused);
  const label = paused ? 'Enable animations' : 'Pause animations';
  motion.setAttribute('aria-label', label);
  motion.title = label;
  motion.querySelector('use').setAttribute('href', paused ? '#i-play' : '#i-pause');
  scene?.pause(paused || film.open);
}
motion.addEventListener('click', () => {
  paused = !paused;
  syncMotion();
});
reduced.addEventListener('change', () => {
  paused = reduced.matches;
  syncMotion();
  if (paused) setPlaying(false);
});
syncMotion();
const swatches = all('[data-swatch]');
swatches.forEach(button => button.addEventListener('click', () => {
  choose(swatches, button);
  hero.dataset.sky = button.dataset.swatch;
  scene?.tint(hero.dataset.sky);
}));

// Keep art, playback and navigation available when WebGL or the optional bundle fails.
async function mountScene() {
  const host = one('.cosmos');
  const canvas = host.querySelector('canvas');
  const touch = host.querySelector('button');
  const context = canvas.getContext('webgl2', { alpha: true, antialias: true, powerPreference: 'low-power' });
  if (!context) return;
  try {
    const { createScene } = await import('/assets/naby-scene.js');
    scene = createScene(host, context, touch, paused || film.open, hero.dataset.sky);
  } catch {
    host.classList.remove('loaded');
    touch.hidden = true;
  }
}
mountScene();

const playerButtons = all('[data-play]');
const seek = one('.seek');
const elapsed = one('#elapsed');
const duration = one('#duration');
const tracks = [
  { title: 'Afterglow', artist: 'OpenScape', seconds: 240, cover: 'afterglow.webp' },
  { title: 'Blue Hour', artist: 'OpenScape', seconds: 186, cover: 'twilight.webp' },
  { title: 'Orbit', artist: 'OpenScape', seconds: 214, cover: 'naby.webp' }
];
let track = 0;
let playing = !paused;
let updated = performance.now();
let position = Number(seek.value);
for (const wave of all('.wave')) {
  const count = wave.closest('.panel') ? 74 : 16;
  for (let n = 0; n < count; ++n) {
    const bar = document.createElement('b');
    const level = Math.sin(n * 1.71 + .3) * Math.sin(n * .51 + .2);
    bar.style.setProperty('--h', (24 + 80 * Math.abs(level)) + '%');
    bar.style.setProperty('--t', -(n * .23).toFixed(2) + 's');
    wave.append(bar);
  }
}
function setPlaying(value) {
  playing = value;
  document.body.dataset.playing = String(value);
  playerButtons.forEach(button => {
    button.setAttribute('aria-label', value ? 'Pause demo track' : 'Play demo track');
    button.querySelector('use').setAttribute('href', value ? '#i-pause' : '#i-play');
  });
  updated = performance.now();
}
function showTime() {
  const seconds = Math.floor(position);
  elapsed.textContent = clockText(seconds);
  seek.value = seconds;
  seek.style.setProperty('--position', seconds / Number(seek.max) * 100 + '%');
  seek.setAttribute('aria-valuetext', elapsed.textContent + ' of ' + duration.textContent);
}
function changeTrack(step) {
  track = (track + step + tracks.length) % tracks.length;
  const next = tracks[track];
  all('[data-title]').forEach(node => node.textContent = next.title);
  all('[data-artist]').forEach(node => node.textContent = next.artist);
  all('.cover').forEach(node => node.src = '/assets/' + next.cover);
  seek.max = next.seconds;
  duration.textContent = clockText(next.seconds);
  position = 0;
  updated = performance.now();
  showTime();
}
setPlaying(playing);
showTime();
playerButtons.forEach(button => button.addEventListener('click', () => setPlaying(!playing)));
all('[data-track]').forEach(b => b.addEventListener('click', () => changeTrack(Number(b.dataset.track))));
seek.addEventListener('input', () => {
  position = Number(seek.value);
  updated = performance.now();
  showTime();
});

const widgets = all('[data-widget]');
const sizes = all('button[data-size]');
const moods = all('button[data-mood]');
const tips = { closed: 'Select the dock to preview your music.', hover: 'Use the expand button to open your widgets.', open: 'Switch between Music, Focus, and Notes.' };
function resizeDock(size) {
  const moveFocus = one('.desk').contains(document.activeElement);
  stage.dataset.size = size;
  one('.glance').hidden = size !== 'closed';
  one('.peek').hidden = size !== 'hover';
  one('.panel').hidden = size !== 'open';
  one('.tip').textContent = tips[size];
  const selected = sizes.find(b => b.dataset.size === size);
  choose(sizes, selected);
  if (moveFocus) selected.focus({ preventScroll: true });
}
sizes.forEach(button => button.addEventListener('click', () => resizeDock(button.dataset.size)));
all('[data-cycle]').forEach(button => button.addEventListener('click', () => resizeDock(button.dataset.cycle)));
stage.addEventListener('keydown', event => {
  if (event.key === 'Escape') resizeDock('closed');
});
widgets.forEach(button => button.addEventListener('click', () => {
  choose(widgets, button);
  all('.widget').forEach(item => item.hidden = item.id !== button.dataset.widget + '-widget');
}));
moods.forEach(button => button.addEventListener('click', () => {
  stage.dataset.mood = button.dataset.mood;
  choose(moods, button);
}));
one('#note').addEventListener('input', e => one('#count').textContent = e.target.value.length + ' / 500');

// Use a deadline so hiding or sleeping the tab can't stretch a focus session.
let remaining = 25 * 60;
let deadline = 0;
const start = one('#timer-start');
function updateTimer() {
  if (deadline) {
    remaining = Math.max(0, Math.ceil((deadline - Date.now()) / 1000));
    if (!remaining) deadline = 0;
  }
  const text = clockText(remaining);
  if (one('#clock').textContent !== text) one('#clock').textContent = text;
  const label = deadline ? 'Pause' : remaining ? 'Start focus' : 'Start again';
  if (start.textContent !== label) start.textContent = label;
  all('[data-minutes]').forEach(b => b.disabled = !!deadline || (Number(b.dataset.minutes) < 0 ? remaining <= 60 : remaining >= 7200));
}
start.addEventListener('click', () => {
  updateTimer();
  if (!remaining) remaining = 1500;
  deadline = deadline ? 0 : Date.now() + remaining * 1000;
  updateTimer();
});
one('#reset').addEventListener('click', () => {
  deadline = 0;
  remaining = 1500;
  updateTimer();
});
all('[data-minutes]').forEach(b => b.addEventListener('click', () => {
  remaining = Math.max(60, Math.min(7200, remaining + 60 * Number(b.dataset.minutes)));
  updateTimer();
}));

let interval;
function refreshClocks() {
  clearInterval(interval);
  const hidden = document.hidden || film.open;
  document.body.classList.toggle('tab-idle', hidden);
  if (hidden || (hero.classList.contains('offscreen') && stage.classList.contains('offscreen'))) return;
  updated = performance.now();
  if (deadline) updateTimer();
  interval = setInterval(() => {
    const now = performance.now();
    if (playing) {
      position += (now - updated) / 1000;
      if (position >= tracks[track].seconds) changeTrack(1);
      else if (Math.floor(position) !== Number(seek.value)) showTime();
    }
    if (deadline) updateTimer();
    updated = now;
  }, 400);
}
const observer = new IntersectionObserver(entries => {
  entries.forEach(e => e.target.classList.toggle('offscreen', !e.isIntersecting));
  refreshClocks();
});
[hero, stage].forEach(section => observer.observe(section));
document.addEventListener('visibilitychange', refreshClocks);

const shots = [
  ['settings-music-current.png', 'Audio preferences in OpenScape Settings', 'Audio settings · v2.21.1'],
  ['focus-raw.png', 'Timer and Focus controls', 'Focus · v2.10'],
  ['settings-voice-current.png', 'Voice options for Naby', 'Voice settings · v2.21.1'],
  ['settings-home-current.png', 'Start here and the widget setup checklist', 'Start here · v2.26']
];
const features = all('[data-feature]');
features.forEach(button => button.addEventListener('click', () => {
  features.forEach(item => {
    item.setAttribute('aria-expanded', String(item === button));
    one('#' + item.getAttribute('aria-controls')).hidden = item !== button;
  });
  const [src, alt, caption] = shots[Number(button.dataset.feature)];
  const shot = one('.screen img');
  shot.src = '/assets/' + src;
  shot.alt = alt;
  one('.screen figcaption').textContent = caption;
  one('.screen').dataset.shot = button.dataset.feature;
}));

function showFilm() {
  if (film.open) return;
  film.showModal();
  syncMotion();
  refreshClocks();
  video.play().catch(() => {}); // Browser playback policies can require pressing Play.
}
one('.watch').addEventListener('click', event => {
  event.preventDefault();
  showFilm();
});
film.querySelector('button').addEventListener('click', () => film.close());
film.addEventListener('click', event => {
  if (event.target !== film) return;
  const box = film.getBoundingClientRect();
  if (event.clientX < box.left || event.clientX > box.right || event.clientY < box.top || event.clientY > box.bottom) film.close();
});
film.addEventListener('close', () => {
  video.pause();
  if (location.hash === '#film') history.replaceState(null, '', location.pathname + location.search);
  syncMotion();
  refreshClocks();
});
function handleHash() {
  if (location.hash === '#film') showFilm();
  else if (film.open) film.close();
}
handleHash();
window.addEventListener('hashchange', handleHash);
