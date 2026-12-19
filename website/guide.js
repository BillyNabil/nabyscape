const search = document.querySelector('#guide-search');
const topics = [...document.querySelectorAll('.guide-topic')];
const statusLine = document.querySelector('#guide-search-status');
const empty = document.querySelector('#no-results');
const normalize = text => text.normalize('NFD').replace(/\p{M}/gu,'').toLowerCase().trim();
const index = topics.map(topic => ({
  topic,
  terms: normalize(topic.textContent + ' ' + topic.dataset.keywords),
  link: document.querySelector('[data-topic-link][href="#' + topic.id + '"]')
}));

let scheduled = false;
function followReading() {
  scheduled = false;
  const visible = index.filter(entry => !entry.topic.hidden);
  let active = visible[0];
  for (const entry of visible) {
    if (entry.topic.getBoundingClientRect().top < Math.min(240, innerHeight * .28)) active = entry;
  }
  if (window.scrollY + innerHeight >= document.documentElement.scrollHeight - 2) active = visible.at(-1);
  for (const entry of index) {
    if (entry === active) entry.link.setAttribute('aria-current','location');
    else entry.link.removeAttribute('aria-current');
  }
}
function filter() {
  const words = normalize(search.value).split(/\s+/).filter(Boolean);
  let count = 0;
  for (const {topic,link,terms} of index) {
    const matches = words.every(word => terms.includes(word));
    topic.hidden = link.hidden = !matches;
    if (matches) count++;
  }
  empty.hidden = count > 0;
  statusLine.textContent = words.length ? count + (count === 1 ? ' topic found' : ' topics found') : 'All topics';
  followReading();
}
function clearSearch() {
  search.value = '';
  filter();
  search.focus();
}
search.addEventListener('input', filter);
empty.querySelector('button').addEventListener('click',clearSearch);
document.addEventListener('keydown', event => {
  if (event.key === 'Escape' && search === document.activeElement) clearSearch();
  if (event.key === '/' && !event.ctrlKey && !event.altKey && !event.metaKey && document.activeElement !== search) {
    event.preventDefault();
    search.focus();
    search.select();
  }
  if (event.key === 'Enter' && event.target === search) index.find(entry=>!entry.topic.hidden)?.link.click();
});
window.addEventListener('hashchange', () => {
  const topic = document.getElementById(location.hash.slice(1));
  if (topic?.hidden) {
    search.value = '';
    filter();
    topic.scrollIntoView();
  }
});
window.addEventListener('scroll',() => {
  if (!scheduled) {
    scheduled = true;
    requestAnimationFrame(followReading);
  }
}, {passive:true});
filter();
