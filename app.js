const scenes = {
  'tea-hills': ['Tea hills', 'Dusk over tea hills. A small train crosses a stone viaduct, and fireflies come out below.'],
  'night-harbour': ['Night harbour', 'Moonlit water and bobbing boats. A lighthouse turns at the end of the quay.'],
  'city-rooftop': ['City rooftop', 'Evening above the city. Windows blink on and off, and the washing moves in the wind.'],
  'monsoon-street': ['Monsoon street', 'Rain on a street of small shops. An auto-rickshaw drives through the reflections.'],
  'temple-tank': ['Temple tank', 'Dawn at a temple tank, with ripples, lotus flowers and oil lamps on the steps.'],
  'palm-backwaters': ['Palm backwaters', 'A clear afternoon on the backwaters. A thatched houseboat drifts past.'],
  'desert-camp': ['Desert camp', 'A campfire under the Milky Way, while a camel caravan follows the ridge.'],
  'snowy-hut': ['Snowy hut', 'Blue hour in the mountains, with falling snow, chimney smoke and a passing fox.'],
  'coral-reef': ['Coral reef', 'Light rays, fish and swaying weed. A whale glides by.'],
  'space-station': ['Space station', 'A slowly turning planet, with an astronaut watching at the rail.'],
  'night-train': ['Night train', 'Inside a sleeper train, while village lights slide past the window.'],
  'developer-desk': ['Developer desk', 'Code scrolls, tea steams, and the cat sleeps next to the keyboard.'],
  'maple-hill': ['Maple hill', 'A swordsman on a hill at sunset. Maple leaves fall, and now and then the wind rises.']
};
const $ = id => document.getElementById(id);
const film = $('film'), strip = $('strip'), desk = $('desk'), motion = $('motion');
const calm = matchMedia('(prefers-reduced-motion: reduce)').matches;
let paused = calm;

for (const [key, [name]] of Object.entries(scenes)) {
  const b = document.createElement('button');
  b.dataset.key = key;
  const pic = document.createElement('span');
  pic.style.backgroundImage = `url(img/${key}.png)`;
  b.append(pic, name);
  b.onclick = () => choose(key);
  strip.append(b);
}

function play() { if (paused) film.pause(); else film.play().catch(() => {}); motion.textContent = paused ? 'Play the scene' : 'Pause the scene'; motion.setAttribute('aria-pressed', paused); $('start').hidden = !paused; labels(); }

function choose(key) {
  document.body.dataset.scene = key;
  for (const b of strip.children) b.setAttribute('aria-pressed', b.dataset.key === key);
  $('about').textContent = scenes[key][1];
  $('stage').style.backgroundImage = `url(img/${key}.png)`;
  if (!film.src.endsWith(`/${key}.mp4`)) { film.poster = `img/${key}.png`; film.src = `film/${key}.mp4`; }
  held.left = held.right = false;
  play();
}
motion.onclick = $('start').onclick = () => { paused = !paused; play(); };

// The two screens show the halves of the same film. A half that "stops" simply is not redrawn.
const pens = { left: $('left').getContext('2d'), right: $('right').getContext('2d') }, held = { left: false, right: false };
const states = {
  empty: [false, false, 'Moving', 'Moving', 'Both screens move as one picture, and the bar is open.'],
  work: [false, false, 'Moving', 'Still moving', 'You can still see the scene, so it keeps going. The bar has tucked itself away.'],
  max: [false, true, 'Moving', 'Stopped', 'The covered screen stops, because nobody can see it. The other one keeps going.'],
  game: [true, true, 'Stopped', 'Stopped', 'Your PC is busy, so everything stops, and the bar is off. After the game it waits for ten quiet seconds.']
};
let seen = false;
function draw() {
  if (seen && film.readyState > 1) for (const [side, x] of [['left', 0], ['right', film.videoWidth / 2]]) {
    if (held[side] && states[desk.dataset.state][side === 'left' ? 0 : 1]) continue;
    pens[side].imageSmoothingEnabled = false;
    pens[side].drawImage(film, x, 0, film.videoWidth / 2, film.videoHeight, 0, 0, 960, 540);
    held[side] = true;
  }
  if (seen) requestAnimationFrame(draw);
}
new IntersectionObserver(([e]) => { const was = seen; seen = e.isIntersecting; if (seen && !was) draw(); }).observe(desk);

function state(name) {
  desk.dataset.state = name;
  for (const b of document.querySelectorAll('.states button')) b.setAttribute('aria-pressed', b.dataset.state === name);
  labels();
}
function labels() {
  const [, , left, right, says] = states[desk.dataset.state], tell = text => paused && text !== 'Stopped' ? 'Paused on this page' : text;
  $('leftsays').textContent = tell(left); $('rightsays').textContent = tell(right); $('says').textContent = says;
}
for (const b of document.querySelectorAll('.states button')) b.onclick = () => state(b.dataset.state);

function bar(open) { $('bar').hidden = !open; document.querySelector('.top').classList.toggle('open', open); $('dots').hidden = open; $('dots').setAttribute('aria-expanded', open); (open ? $('close') : $('dots')).focus({ preventScroll: true }); }
$('dots').onclick = () => bar(true);
$('close').onclick = () => bar(false);
$('barpic').onclick = () => bar(false);
addEventListener('keydown', e => { if (e.key === 'Escape' && !$('bar').hidden) bar(false); });

for (const b of document.querySelectorAll('[data-copy]')) b.onclick = async () => {
  try { await navigator.clipboard.writeText(b.previousElementSibling.textContent); b.textContent = 'Copied'; } catch { b.textContent = 'Select it'; }
  setTimeout(() => b.textContent = 'Copy', 1600);
};
document.querySelector('a[href="#build"]').onclick = () => { $('build').open = true; };

state('empty');
choose('tea-hills');
