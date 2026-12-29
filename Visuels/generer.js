// Fabrique toutes les images de l'application à partir des dessins de cartes.js.
// Usage : node Visuels/generer.js  (demande le paquet npm « playwright »)
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
const D = require('./cartes.js');
const { p, c, e, r, t, poser, etoile, maison, N, C, O, R, J } = D;
const sortie = path.join(__dirname, '../Assets/LoupGarou/Ecran/Resources/LoupGarou');
fs.mkdirSync(path.join(sortie, 'Cartes'), { recursive: true });

// Bords irréguliers et grain, comme une impression à l'encre.
const filtres = (k) => `<defs><filter id="bord" x="-5%" y="-5%" width="110%" height="110%"><feTurbulence type="fractalNoise" baseFrequency="${0.045 / k}" numOctaves="3" seed="4"/><feDisplacementMap in="SourceGraphic" scale="${5 * k}" xChannelSelector="R" yChannelSelector="G"/></filter>
<filter id="grain" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency="${0.7 / k}" numOctaves="2" seed="9"/><feColorMatrix values="0 0 0 0 .08  0 0 0 0 .06  0 0 0 0 .05  0 0 0 -6 3.1"/></filter>
<filter id="usure" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency="${0.35 / k}" numOctaves="3" seed="21"/><feColorMatrix values="0 0 0 0 .94  0 0 0 0 .9  0 0 0 0 .78  0 0 0 -9 3.3"/></filter></defs>`;
const svg = (l, h, corps, k = 1, grain = 0.3) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${l} ${h}" width="100%" height="100%" style="display:block">${filtres(k)}<g filter="url(#bord)">${corps}</g>
<rect width="${l}" height="${h}" filter="url(#grain)" opacity="${grain}"/><rect width="${l}" height="${h}" filter="url(#usure)" opacity="${grain * 0.5}"/></svg>`;

// Taches orange des coins, comme sur la couverture du recueil.
const tache = (f) => p('M0 0L560 0C590 90 520 130 440 130C380 130 372 210 300 220C220 232 214 310 150 330C90 350 60 420 0 410Z', f);
const coins = (f) => `<g transform="translate(1024 0) scale(-0.5 0.5)">${tache(f)}</g><g transform="translate(0 2048) scale(1 -1)">${tache(f)}</g>`;
const lune = c(300, 420, 170, O) + c(250, 370, 30, '#c9431c') + c(360, 470, 42, '#c9431c') + c(340, 340, 18, '#c9431c') + c(230, 480, 20, '#c9431c');
const village = (f, fen) => p('M0 1690Q260 1600 520 1680T1024 1650L1024 2048L0 2048Z', f)
  + [[60, 1580, 120, 150], [230, 1540, 100, 160], [640, 1560, 130, 150], [830, 1530, 120, 170]].map(([x, y, l, h]) => maison(x, y, l, h, f, f, fen)).join('')
  + r(440, 1400, 110, 320, f) + p('M420 1404L495 1230L570 1404Z', f) + r(478, 1450, 34, 54, fen);
const nuages = [[180, 520, 1], [430, 330, 0.8]].map(([x, y, k]) => poser(p('M-120 0Q-110 -34 -70 -30Q-50 -62 -10 -46Q30 -70 54 -34Q110 -36 120 0Z', '#2a2420'), x, y, k)).join('');

// Une partie du décor sur fond transparent : le grain ne se pose que sur le dessin.
const couche = (x, y, l, h, corps) => [l, h, `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${x} ${y} ${l} ${h}" width="100%" height="100%" style="display:block">${filtres(2.4)}
<mask id="dessin" style="mask-type:alpha"><g filter="url(#bord)">${corps}</g></mask><g filter="url(#bord)">${corps}</g>
<g mask="url(#dessin)"><rect x="${x}" y="${y}" width="${l}" height="${h}" filter="url(#grain)" opacity="0.3"/><rect x="${x}" y="${y}" width="${l}" height="${h}" filter="url(#usure)" opacity="0.15"/></g></svg>`, true];

const images = {
  'fond-jour': [1024, 2048, svg(1024, 2048, r(-20, -20, 1064, 2088, C) + coins(O), 2.4, 0.28)],
  // La nuit est en couches : la lune se lève derrière le village.
  'fond-nuit': [1024, 2048, svg(1024, 2048, r(-20, -20, 1064, 2088, N) + [[760, 240, 20], [640, 560, 13], [880, 640, 16], [120, 880, 13], [560, 900, 11], [820, 1040, 12]].map((a) => etoile(...a, J)).join(''), 2.4, 0.3)],
  'lune': couche(120, 240, 360, 360, lune),
  'nuages': couche(0, 256, 640, 320, nuages),
  'village-nuit': couche(0, 1024, 1024, 1024, village('#2b2320', '#6b3a1c')),
  'fond-accueil': [1024, 2048, svg(1024, 2048, r(-20, -20, 1064, 2088, R) + lune + [[760, 240, 24], [640, 560, 15], [880, 640, 18], [120, 880, 14], [820, 1040, 14]].map((a) => etoile(...a, C)).join('') + village(N, J), 2.4, 0.35)],
  // Le dos et le maire s'affichent toujours : ils sont deux fois plus fins que les autres cartes,
  // qui ne servent que si le dossier CartesPerso n'est pas copié.
  'Cartes/dos': [1024, 1024, svg(400, 400, D.dos())],
};
for (const [id, [fond, dessin]] of Object.entries(D.cartes)) {
  const cote = id === 'maire' ? 1024 : 512;
  images['Cartes/' + id] = [cote, cote, svg(400, 400, r(-20, -20, 440, 440, fond) + dessin())];
}

(async () => {
  const nav = await chromium.launch(), page = await nav.newPage();
  const voulues = process.argv.slice(2);
  for (const [nom, [l, h, s, transparent]] of Object.entries(images)) {
    if (voulues.length && !voulues.includes(nom)) continue;
    await page.setViewportSize({ width: l, height: h });
    await page.setContent(`<body style="margin:0;background:${transparent ? 'transparent' : N}">${s}</body>`);
    await page.screenshot(transparent
      ? { path: path.join(sortie, nom + '.png'), omitBackground: true }
      : { path: path.join(sortie, nom + '.jpg'), type: 'jpeg', quality: 88 });
  }
  await nav.close();
})();
